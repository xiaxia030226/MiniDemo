# 01 时间回溯与回声分身 · 开发计划

> 配套策划案：[01-time-rewind-echo.md](01-time-rewind-echo.md)
> 约定：**代码全部手写**，本文只给实现逻辑与顺序，不给成品代码。

## 0. 前提

- Unity 2022.3.10f1 / 内置管线 / 旧版 Input Manager（项目已是此配置）
- 1 tick = 1/60 s；1 unit = 16 px（PPU 16）
- 地形图块 1 格，角色 2 格高
- 所有玩法逻辑跑在 tick 里，**渲染/动画/相机跑在 Update/LateUpdate**

## 1. 执行模型

只有一个驱动者，所有玩法对象不自带 Update，由它按固定顺序调用：

```
SimulationRoot.FixedUpdate()
  1. tick++
  2. MovingPlatform 按 tick 更新位置
  3. 采样输入 → InputFrame
  4. Player.Step(frame)          // 移动 + 碰撞
  5. 判定触发器（Hazard/Checkpoint/Goal）
  6. History.Record(tick, frame, playerPose)
  7. Echoes.StepAll()            // 各自前进一帧
  8. 帧末 SyncTransforms()

LateUpdate()
  9. 相机跟随；Update 里播动画、更新 HUD
```

**顺序不能换**：第 4 步先于第 6 步，保证记录的是"本 tick 结算后的姿势"；第 7 步在第 6 步之后，回声永远读到的是上一 tick 已写入的完整数据。

## 2. 数据结构

```
InputFrame（2 字节）
  sbyte MoveX        // -1 / 0 / 1
  byte  Flags        // bit0 JumpDown, bit1 JumpHeld

Pose（约 17 字节）
  Vector2 Position
  Vector2 Velocity   // 回声出生必须继承，否则首帧重力表现不一致
  sbyte   Facing     // 渲染用
```

`History` 是两条并行定长数组（`InputFrame[300]`、`Pose[300]`）：

- 绝对 tick 索引 `i` → 槽位 `i % 300`
- 写：`Write(tick, frame, pose)`，覆盖最旧
- 读：`TryGet(tick, out frame, out pose)`，`tick` 不在 `[tick-299, tick]` 返回 false
- `OldestValidTick` 供生成回声时 clamp

约 5KB，恒定。**不存世界状态**，世界是单向前进的。

## 3. 运动学（玩家与回声共用同一个实现）

```
KinematicBody
  halfExtents, position, velocity, grounded, layerMask

Step(frame, dt, cfg):
  velocity.x = frame.MoveX * cfg.runSpeed          // 直接赋值，不做加速曲线
  if frame.JumpDown && grounded:
      velocity.y = cfg.jumpSpeed
      grounded = false
  velocity.y = max(velocity.y - cfg.gravity * dt, -cfg.maxFall)

  dx = velocity.x * dt
  if dx != 0:
      hit = Cast(position, halfExtents, sign(dx) on X, |dx|)
      if hit: position.x += sign(dx) * (hit.distance - skin); velocity.x = 0
      else:   position.x += dx

  dy = velocity.y * dt
  grounded = false
  if dy != 0:
      hit = Cast(position, halfExtents, sign(dy) on Y, |dy|)
      if hit:
          position.y += sign(dy) * (hit.distance - skin); velocity.y = 0
          grounded = (dy < 0)
      else:
          position.y += dy
```

`Cast` 的确定性要点：

```
results = Physics2D.BoxCastAll(origin, halfExtents*2, 0, dir, dist, mask)
过滤掉 distance <= 0（起点已重叠）与自身
按 (hit.distance, collider.GetInstanceID()) 排序
取第一个 → 返回其 distance
```

- 分轴（先 X 后 Y）避免斜向卡角
- `skin = 0.01`，防止浮点贴合抖动
- 查询前若本 tick 移动过平台，先 `Physics2D.SyncTransforms()`

## 4. 输入采样（有坑）

`Input.GetKeyDown` 在 FixedUpdate 里会漏：两次 tick 之间按下又松开就丢。做法：

- 在 `Update()` 里捕获 `JumpDown`、`RewindPressed` 两个**锁存位**
- tick 里消费一次后清零
- `MoveX` 用 `Input.GetAxisRaw("Horizontal")` 取符号（-1/0/1）

这样与帧率无关，且重放时直接用录好的 InputFrame，不碰真实输入。

## 5. 回声：生成与重放

### 生成时机

```
按下 R（tick 内消费锁存）时：
  endTick   = 当前 tick
  startTick = max(OldestValidTick, endTick - 299)
  if endTick - startTick < 30: 直接忽略（不足 0.5s，没意义）
  从 History 取 startTick 的 Pose
  生成 Echo 实体，把自己 Teleport 到该 Pose.Position，velocity = Pose.Velocity
```

`endTick` 在生成瞬间锁定——玩家之后怎么动都不影响这个回声的内容。

### 回声状态机

```
Echo:
  Replaying → Idle → Fading(可选)

  StepAll 中每个回声：
    if state == Replaying:
        frame = History.Get(cursorTick)
        body.Step(frame, dt, cfg)
        cursorTick++
        if cursorTick > endTick: state = Idle
```

- 回声用**同一个 `KinematicBody` 实现**，所以轨迹与录制时逐位一致
- 到达 `endTick` 后原地待机（不淡出），形成"留下一个人"
- 上限 3：第 4 个生成时，最旧的进入 `Fading`，0.3s 后销毁

### 碰撞的非对称设计（关键）

| 关系 | 是否碰撞 | 原因 |
|---|---|---|
| 玩家 → 回声 | **是** | 玩家能踩在回声头上、被回声挡路 |
| 回声 → 玩家 | **否** | 双向实心会互相卡死；回声穿人而过，视觉可接受 |
| 回声 → 静态世界 | 是 | 重放需要和录制时一致的地形 |
| 回声 → 移动平台 | **否** | 平台随时间动，回声踩上去必然偏离原轨迹 |
| 回声 → 回声 | 否 | 性能与可读性 |

即：回声的 `layerMask` 只含 `StaticWorld`；玩家的 `layerMask` 含 `StaticWorld + Echo`。

## 6. 层级与物理矩阵（手动设置）

| Layer | 用途 |
|---|---|
| 6 StaticWorld | Tilemap / 静态碰撞 |
| 7 Player | 玩家 |
| 8 Echo | 回声 |
| 9 MovingPlatform | 移动平台 |

Physics2D 矩阵只保留：
`Player×StaticWorld`、`Player×Echo`、`Player×MovingPlatform`、`Echo×StaticWorld`。
`Echo×Echo`、`Echo×MovingPlatform`、`Echo×Player` 全部关掉。

> 本项目碰撞由自写 AABB 查询完成，矩阵主要用来限定 `layerMask` 与触发器语义，保持一致即可。

## 7. 关卡元素

- **MovingPlatform**：`position = origin + amplitude * sin(phase + tick * speed)`，纯 tick 函数。玩家被载：若 `grounded` 且脚下是某平台，把该平台本 tick 的位移加到玩家位置上。
- **Hazard**：每 tick `OverlapBoxAll` 判断与玩家重叠 → 死亡。
- **Checkpoint**：重叠即记录重生点。
- **Goal**：重叠 → 通关。
- 重叠查询同样按 `InstanceID` 排序取首个，保证确定性。
- **死亡流程**：玩家传送回存档点、速度清零、清空 History、销毁所有回声、调 `LevelElement.Reset()` 把有状态的陷阱复位。

## 8. 表现（不参与模拟）

- 玩家用 Mask Dude 全套动画；回声用 Ninja Frog，alpha 0.6
- 动画状态只看速度：`|vx|>0.1 → Run`、`vy>0.1 → Jump`、`vy<-0.1 → Fall`、否则 Idle
- 20fps 帧率
- 相机：正交 + **Pixel Perfect Camera**（参数见 8.1）；跟随代码只做位移，不做像素吸附
- HUD：300 tick 的横条，显示历史填充量与当前回声标记、R 键提示；画布用 **Screen Space - Overlay**（不经相机，避免被放大像素化）

### 8.1 像素完美相机（已接入）

组件挂在 Main Camera 上，参数：

| 字段 | 值 |
|---|---|
| Assets Pixels Per Unit | 16 |
| Reference Resolution | 480 × 270 |
| Crop Frame | None |
| Pixel Snapping | 开 |
| Upscale Render Texture | 开 |

- Game 视图锁 **1920×1080**，480×270 正好 4 倍整数放大，无黑边无拉伸
- 正交 Size 由组件接管（≈ 8.44），Inspector 里该字段变灰，**不要手填**
- 视野约 30 格宽 × 16.9 格高，角色 2 格高
- **相机代码只跟随、不 snap**；手动 `Round(pos*16)/16` 与 PPC 二选一，已选 PPC
- 若改参考分辨率 320×180：1080p 下 6 倍，视野 20 × 11.25 格，更接近原版观感但更窄
- 限制：非 16:9 窗口会出黑边；PPC 只量化**渲染**，不改变手算物理坐标

## 9. 建议实现顺序与自测点

| 步骤 | 做 | 自测 |
|---|---|---|
| 1 | 改 Fixed Timestep=0.0166667；加 4 个 Layer 与矩阵 | 播放无报错 |
| 2 | 空场景 + Grid + Tilemap + CompositeCollider + **Pixel Perfect Camera** | 瓦片碰撞轮廓无缝、移动相机时像素不闪（角色验证在第 4 步） |
| 3 | InputFrame/History/InputSnapshot + 锁存 | Console 打印连续 300 tick 的帧 |
| 4 | KinematicBody + Player | 跑、跳、落地、贴墙不抖 |
| 5 | History 录制 + 调试重放（同一 body 从起点回放） | **同输入重放 10 次终点逐位相等** |
| 6 | Echo 实体 + 生成键 + 非对称碰撞 | 回声轨迹与玩家录制的逐 tick 相等；能踩 |
| 7 | 上限 3、淡出、死亡清场 | 第 4 个挤出最旧；死亡后场上干净 |
| 8 | 移动平台 + 载人 | 站台上不滑脱 |
| 9 | Hazard/Checkpoint/Goal + 三段谜题 | 单关可通，每段用得上回声 |
| 10 | HUD + 粒子 + 相机跟随 | 整体无明显跳变 |

第 5 步是分水岭：**这一步不通过，后面全部不要写**。

## 10. 调参初值

| 参数 | 值 | 说明 |
|---|---|---|
| runSpeed | 6 unit/s | |
| gravity | 40 unit/s² | |
| jumpSpeed | 12 unit/s | 跳高 1.8 格，略小于 2 格 |
| maxFall | 25 unit/s | |
| skin | 0.01 | |
| 碰撞体 | 0.6 × 1.6 | 精灵 2×2，留边 |
| 窗口 | 300 tick | |
| 最短回声 | 30 tick | |
| 回声上限 | 3 | |
| 淡出 | 0.3 s | |

## 11. 测试用例清单

1. 录制 5s → 重放 10 次：终点 `Vector2` 精确相等，逐 tick 轨迹哈希相同
2. 回声 vs 录制轨迹：逐 tick 位置完全相等
3. 玩家站上回声头顶，能起跳
4. 站桩 5s 后按 R：回声原地不动、不报错
5. tick < 300 时按 R：起点被 clamp 到历史开头，不越界
6. 连按 4 次 R：场上保持 3 个，最旧淡出
7. 死亡：回存档点、History 清空、回声清空、陷阱复位
8. Profiler：3 回声 + 玩家 60fps，无每帧 GC
9. 回声背对玩家走来：穿身而过，不卡死
10. 长按方向键撞墙：不抖动、不穿墙

## 12. 明确不做（v1 范围外）

- 按住 R 选择窗口长度
- 回声生成回声
- 回声与移动平台的交互
- 多存档点回溯、存档
- 联网/回放文件导出
