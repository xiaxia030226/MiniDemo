using UnityEngine;

/// <summary>每个固定步统一推进本体和回声的物理运动，再录制本体、处理 R 请求并调度关卡机关。</summary>
public sealed class SimulationRoot : MonoBehaviour
{
    public InputSnapshot inputSnapshot; // 缓存渲染帧采集的操作，每个固定步从这里取一次输入。
    public CharacterMotor2D playerController; // 本体的运动组件，提供出生姿势、每步运动结果和回声的克隆模板。
    public MechanismSystem mechanisms; // 关卡的机关入口，负责收集和调度其层级下的所有机关。

    public InputHistory History { get; } = new InputHistory(); // 保存本体最近的输入和姿势，用于生成或替换回声。
    public EchoManager Echo { get; private set; } // 管理场上唯一的回声，负责生成、替换和移除。
    public EchoRequest Request { get; private set; } // 当前按 R 能否生成回声，界面据此提示录制不足或起点受阻。

    private SimulationMode2D previousMode; // 接管物理模拟前的全局模式，组件禁用时恢复。
    private Pose spawn; // 开始游戏时保存的本体姿势，跌出地图后用它复位。

    /// <summary>启用时切换到手动模拟，让两个角色都设置好速度后再一起处理碰撞。</summary>
    private void OnEnable()
    {
        previousMode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
    }

    /// <summary>在第一步开始前保存出生姿势，创建可复用的回声并开始录制。</summary>
    private void Start()
    {
        // 本体还没执行任何输入，出生姿势就是第一段录制的起点。
        spawn = playerController.CapturePose();
        History.Begin(spawn);

        // 回声先隐藏，录够最短时长后才允许按 R 生成。
        Echo = new EchoManager(playerController);
        Request = EchoRequest.TooShort;
    }

    /// <summary>禁用时恢复之前的物理模拟模式，避免影响其他场景。</summary>
    private void OnDisable() => Physics2D.simulationMode = previousMode;

    /// <summary>关卡控制器销毁时，一并移除运行时克隆的回声。回声是独立的根对象。</summary>
    private void OnDestroy()
    {
        if (Echo != null && Echo.Motor) Destroy(Echo.Motor.gameObject);
    }

    /// <summary>推进关卡一步。R 在物理结算和录制后生效，新回声从下一步开始执行输入。</summary>
    private void FixedUpdate()
    {
        // 1. 单独取出 R 请求，让回声只收到移动和跳跃输入，无法再次生成回声。
        InputFrame input = inputSnapshot.ConsumeFrame();
        bool rewind = inputSnapshot.ConsumeRewindLatched();

        // 2. 双方先设置速度，再一起模拟一次。播完的回声接收空输入，仍能被推动或支撑本体。
        float dt = Time.fixedDeltaTime;
        var echo = Echo.Motor;
        playerController.BeforePhysics(input, dt);
        if (Echo.Active) echo.BeforePhysics(Echo.Playback.Next(), dt);

        Physics2D.Simulate(dt);

        // 模拟结束后接触点才反映本步的碰撞，接地结果会影响下一步能否跳跃。
        playerController.AfterPhysics();
        if (Echo.Active) echo.AfterPhysics();

        // 3. 本体跌出地图时优先复位，丢弃本步的录制和 R 请求。
        if (playerController.Position.y < -6f)
        {
            Echo.Remove();
            playerController.RestorePose(spawn);
            History.Begin(spawn);
            inputSnapshot.Reset();
            Request = EchoRequest.TooShort;
        }
        else
        {
            // 先写入再复制，按 R 同一步的跳跃也会成为回声的最后一条输入。
            History.Write(input, playerController.CapturePose());

            // 每步更新起点的可用状态，只有实际按下 R 才替换回声。
            Request = Echo.Check(History);
            if (rewind && Request == EchoRequest.Ready) Echo.Replace(History);
        }

        // 4. 按复位或替换后的最终位置结算机关，移走的回声不会继续占用原来的压板。
        mechanisms.Evaluate(playerController, echo);
    }
}
