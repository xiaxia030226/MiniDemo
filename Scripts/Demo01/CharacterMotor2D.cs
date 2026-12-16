using UnityEngine;

/// <summary>本体与回声共用的运动组件。每个固定步先调整速度，等 SimulationRoot 推进物理后再读取接触结果。</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class CharacterMotor2D : MonoBehaviour
{
    public MovementConfig config; // 本体与回声共用的运动参数，包括跑速、跳跃初速度和重力。
    private Rigidbody2D body; // 刚体保存真实位置和速度。碰撞或外力会改变它们，每步都要从刚体读取最新值。
    private readonly ContactPoint2D[] contacts = new ContactPoint2D[8]; // 缓存模拟后的接触点，用来判断接地和侧面碰撞。
    private readonly RaycastHit2D[] feet = new RaycastHit2D[8]; // 缓存脚下扫描结果，回声换位后用来复查接地。

    private float supportSpeed; // 脚下支撑点的水平速度（单位/秒），让角色能跟随平台或另一个角色移动。
    private bool touchingCharacter; // 上次结算时是否从侧面碰到另一名角色。为真时松开方向键会减弱制动。

    public BoxCollider2D Box { get; private set; } // 实体碰撞盒，用于压板检测和检查回声起点的空间。
    public bool Grounded { get; private set; } // 脚下有可站立的支撑时为 true，下一步据此判断能否起跳。
    public sbyte Facing { get; private set; } = 1; // 最后一次水平输入的方向。-1 向左，1 向右，被推走时保持原朝向。
    public Vector2 Velocity => body.velocity; // 刚体当前的世界速度（单位/秒），包含重力和碰撞的影响。
    public Vector2 Position => body.position; // 刚体的二维世界坐标。当前碰撞盒居中，脚底比该位置低半个盒高。

    /// <summary>首次激活时缓存组件，按项目的全局重力换算该角色的重力倍率。</summary>
    private void Awake()
    {
        // 两个组件都在角色根节点上，Visual 子节点只负责显示。
        body = GetComponent<Rigidbody2D>();
        Box = GetComponent<BoxCollider2D>();

        // 静止的角色也可能被推走或成为支撑，保持刚体唤醒以持续参与求解。
        body.sleepMode = RigidbodySleepMode2D.NeverSleep;
        // 配置用正数表示向下的重力大小。全局 Y 为 -9.81 时，目标 40 对应倍率约 4.08。
        body.gravityScale = config.gravity / -Physics2D.gravity.y;
    }

    /// <summary>物理模拟前，根据输入和上一步的支撑状态设置本步速度。双方都准备好后才统一模拟。</summary>
    /// <param name="frame">本体的实时输入或回声的一条历史输入。</param>
    /// <param name="dt">本次固定步的时长（秒），当前约为 1/60。</param>
    public void BeforePhysics(InputFrame frame, float dt)
    {
        // 只有方向键能改变朝向。即使被推向右边，角色仍可以面朝左。
        if (frame.moveX != 0) Facing = frame.moveX;

        // 保留上次碰撞后的实际速度，以它为起点逐渐加速或减速。
        Vector2 velocity = body.velocity;

        // 侧面碰到另一个角色且松开方向键时，制动力降到平时的 35%，让对方推得动自己。
        // 有方向输入时仍用正常加速度，双方松手后也能逐渐停下。
        float brake = touchingCharacter ? config.deceleration * 0.35f : config.deceleration;
        float rate = frame.moveX == 0 ? brake : config.acceleration;

        // 目标水平速度以脚下支撑物为基准。例如平台向右 3，角色向右跑 6，世界目标速度就是 9。
        float target = supportSpeed + frame.moveX * config.runSpeed;
        // 每次最多改变 rate × dt。加速度为 60、每秒 60 步时，每步速度最多改变约 1。
        velocity.x = Mathf.MoveTowards(velocity.x, target, rate * dt);

        // 只有本步刚按下跳跃键且脚下有支撑时才给起跳初速度，持续按住不会反复起跳。
        if (frame.JumpDown && Grounded) velocity.y = config.jumpSpeed;

        // 本步稍后还要由 Unity 施加重力。这里先算出预计减少的垂直速度，给限速留出余量。
        // 例如限速 25、重力 40、步长 1/60 秒，先限制到约 -24.33，重力作用后约为 -25。
        float gravityDelta = -Physics2D.gravity.y * body.gravityScale * dt;
        velocity.y = Mathf.Max(velocity.y, -config.maxFallSpeed + gravityDelta);

        // velocity 是局部副本。一次性写回刚体，位置和碰撞结果由随后执行的物理模拟决定。
        body.velocity = velocity;
    }

    /// <summary>物理模拟后，从实际接触点重建接地、支撑速度和侧面接触状态，供下一步使用。</summary>
    public void AfterPhysics()
    {
        // 先丢弃旧接触。走出平台后即使这次没有任何接触点，Grounded 也会变为 false。
        ClearContacts();
        // GetContacts 将实体接触点写进缓存，触发器不提供支撑。count 之外可能仍是旧数据。
        int count = body.GetContacts(contacts);
        for (int i = 0; i < count; i++)
        {
            ContactPoint2D contact = contacts[i];
            Rigidbody2D other = contact.rigidbody;

            // 法线的水平分量越接近 ±1，接触越接近左右侧面。还要求对方是角色，贴墙不会减小制动。
            if (Mathf.Abs(contact.normal.x) >= 0.7f && other && other.TryGetComponent<CharacterMotor2D>(out _))
                touchingCharacter = true;

            // 同一步可能既贴着另一个角色又踩着地面，所有接触点都要参与支撑判断。
            CheckSupport(other, contact.point, contact.normal);
        }
    }

    /// <summary>判断单个接触点能否支撑角色。无效点直接跳过，保留本轮已找到的有效支撑。</summary>
    /// <param name="support">接触面的刚体。静态碰撞体可以没有刚体。</param>
    /// <param name="point">接触点的世界坐标，用来计算该处随支撑物运动的速度。</param>
    /// <param name="normal">接触面朝向角色的单位法线，分量表示表面朝向。</param>
    private void CheckSupport(Rigidbody2D support, Vector2 point, Vector2 normal)
    {
        // 平地朝上，法线 Y 为 1。墙面接近 0，天花板朝下。阈值 0.7 对应约 45.6° 的最大坡度。
        if (normal.y < config.minGroundNormalY) return;

        // 旋转平台上不同点的速度可能不同，因此取脚下接触点的速度。无刚体时按静止处理。
        Vector2 speed = support ? support.GetPointVelocity(point) : Vector2.zero;

        // 把双方的相对速度投影到法线上。正值表示正在分离，0.01 单位/秒用于容忍微小误差。
        // 这样能忽略起跳瞬间残留的接触点，同时允许角色随上升平台一起向上移动。
        if (Vector2.Dot(body.velocity - speed, normal) > 0.01f) return;

        // 只把支撑点的水平速度带入下一步。若有多个有效支撑，最后一个决定跟随速度。
        Grounded = true;
        supportSpeed = speed.x;
    }

    /// <summary>清空从接触点推导出的临时状态，保留刚体速度和朝向，让角色离开支撑后仍有惯性。</summary>
    private void ClearContacts()
    {
        // 接地、侧面碰撞和跟随速度都来自同一轮接触。三者一起清空，再从新接触点重建。
        Grounded = false;
        touchingCharacter = false;
        supportSpeed = 0f;
    }

    /// <summary>生成或替换回声后，在下一次物理模拟前主动复查脚下，避免使用旧位置的接地结果。</summary>
    public void RefreshSupport()
    {
        // 旧回声可能刚从本体脚下移走。此时上一次模拟的接触点已经不能代表当前位置。
        ClearContacts();

        // 忽略压板等触发器。按位或合并当前层的碰撞掩码和碰撞盒额外允许的层，例如移动平台。
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer) | Box.includeLayers);

        // 碰撞盒居中且保持直立。薄盒中心从脚底上方 0.05 个世界单位处开始向下扫。
        Vector2 origin = body.position + Vector2.down * (Box.size.y * 0.5f - 0.05f);
        // 薄盒左右各缩进 0.01，高 0.02，旋转角为 0。下扫 0.075 后，底边到达脚底下方 0.035。
        int count = Physics2D.BoxCast(origin, new Vector2(Box.size.x - 0.02f, 0.02f),
            0, Vector2.down, filter, feet, 0.075f);

        // 只处理本次命中。跳过自身和扫描起点已重叠的物体，再沿用正常接触的支撑判定。
        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = feet[i];
            if (hit.rigidbody != body && hit.distance > 0)
                CheckSupport(hit.rigidbody, hit.point, hit.normal);
        }
    }

    /// <summary>读取此刻的位置、速度、接地和朝向，用于保存出生姿势和录制本体的运动。</summary>
    /// <returns>独立的姿势值副本。接触点和支撑物速度需要在所在世界重新计算。</returns>
    public Pose CapturePose() => new Pose
    {
        position = body.position, velocity = body.velocity, grounded = Grounded, facing = Facing
    };

    /// <summary>本体复位或生成回声时恢复起始运动状态。正常行走由刚体模拟推进。</summary>
    /// <param name="pose">要恢复的只读快照，包含世界位置、速度、接地标记和朝向。</param>
    public void RestorePose(in Pose pose)
    {
        // 先清理旧位置的接触信息，避免继续跟随原来的平台。
        ClearContacts();

        // 换位可能发生在本步模拟结束后。立即同步画面并保留显示层的 Z 坐标，避免第一帧闪回旧位置。
        transform.position = new Vector3(pose.position.x, pose.position.y, transform.position.z);
        // 更新物理位置和速度。恢复空中姿势时，垂直速度决定接下来继续上升还是下落。
        body.position = pose.position;
        body.velocity = pose.velocity;

        // 先恢复记录值。生成回声时，调用方随后用 RefreshSupport 按当前地形重新确认接地。
        Grounded = pose.grounded;
        Facing = pose.facing;
    }
}
