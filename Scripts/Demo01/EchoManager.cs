using UnityEngine;

/// <summary>按 R 生成回声前的检查结果，供关卡逻辑和界面共用。</summary>
public enum EchoRequest
{
    Ready, // 已录够输入且起点有空间，可以生成或替换回声。
    TooShort, // 录制步数还未达到 MinimumFrames，需要继续录制。
    Blocked // 起点与本体或其他阻挡物重叠，这次不会替换旧回声。
}

/// <summary>关卡中只创建一个回声。先检查历史起点，允许生成后才更换输入副本和角色姿势。</summary>
public sealed class EchoManager
{
    private const int MinimumFrames = 30; // 生成回声前至少要录制的固定步数。每秒 60 步时，30 步是 0.5 秒。
    private readonly Collider2D[] overlaps = new Collider2D[8]; // 缓存每次检查回声起点时找到的碰撞体。
    private readonly CharacterMotor2D player; // 本体既是克隆回声的模板，也可能踩在旧回声上，替换后要复查接地。
    private readonly ContactFilter2D solids; // 按回声的碰撞层筛选会阻挡生成的实体，忽略压板等触发器。

    public CharacterMotor2D Motor { get; } // 唯一回声的运动组件。回声离场后仍保留对象，供下次生成时复用。
    public EchoPlayback Playback { get; } = new EchoPlayback(); // 保留本轮输入副本，跟踪下一条要执行的操作。
    public bool Active => Motor.gameObject.activeSelf; // 回声是否在场。播完仍能挡路、被推动或压住机关。

    /// <summary>从本体克隆一次角色，沿用相同的刚体、碰撞盒和移动参数。</summary>
    /// <param name="player">已完成初始化的本体运动组件，作为克隆模板并用于换位后的支撑复查。</param>
    public EchoManager(CharacterMotor2D player)
    {
        // 保留对本体的引用，再创建一个拥有独立刚体和运行状态的回声。
        this.player = player;
        Motor = Object.Instantiate(player);
        Motor.name = "Echo";

        // 根节点和显示节点都切到 Echo 层。青色用于区分回声和金色本体。
        Motor.gameObject.layer = LayerMask.NameToLayer("Echo");
        var visual = Motor.GetComponentInChildren<SpriteRenderer>();
        visual.gameObject.layer = Motor.gameObject.layer;
        visual.color = new Color(0.35f, 0.94f, 1f);
        // 首次成功按 R 前隐藏对象，同时让其碰撞盒退出物理世界。
        Motor.gameObject.SetActive(false);

        // 只检查实体。压板的触发区允许生成，额外包含的移动平台仍然需要参与阻挡判断。
        solids = new ContactFilter2D { useTriggers = false };
        solids.SetLayerMask(Physics2D.GetLayerCollisionMask(Motor.gameObject.layer) | Motor.Box.includeLayers);
    }

    /// <summary>检查当前历史能否用于生成。检查本身不会打断正在播放的旧回声。</summary>
    /// <param name="history">已写入本步输入和姿势的本体历史。</param>
    /// <returns>录制不足、起点受阻或允许生成三种结果之一。</returns>
    public EchoRequest Check(InputHistory history)
    {
        // 数量不足时没有可用的回放片段，无需进行物理查询。
        if (history.Count < MinimumFrames) return EchoRequest.TooShort;

        // 在窗口第一条输入之前的位置检测净空。每侧缩进一个接触偏移，避免把贴地误判成嵌入地形。
        int count = Physics2D.OverlapBox(
            history.InitialPose.position, Motor.Box.size - Vector2.one * (2f * Physics2D.defaultContactOffset), 0, solids, overlaps);
        // 待复用的旧回声可以占着起点。本体、地形或其他实体一旦重叠，保留旧回声并拒绝本次请求。
        for (int i = 0; i < count; i++)
            if (overlaps[i] != Motor.Box) return EchoRequest.Blocked;

        return EchoRequest.Ready;
    }

    /// <summary>检查通过后生成或替换回声。本体的位置与连续录制的历史保持不变。</summary>
    /// <param name="history">本次通过 Check 的录制窗口，提供起始姿势和要复制的输入。</param>
    public void Replace(InputHistory history)
    {
        // 复制最近的输入，重置播放进度。回声从下一步开始读取第 0 条输入。
        Playback.Begin(history);

        // 先解除旧位置的碰撞，再让同一个回声从录制起点开始行动。
        Motor.gameObject.SetActive(false);
        Motor.gameObject.SetActive(true);
        Motor.RestorePose(history.InitialPose);

        // 历史中的平台可能已移走，本体也可能正踩在旧回声上。换位后双方都要重新判断接地。
        Motor.RefreshSupport();
        player.RefreshSupport();
    }

    /// <summary>跌落复位时停用回声并保留对象。下一次生成会覆盖旧输入并重置游标。</summary>
    public void Remove() => Motor.gameObject.SetActive(false);
}
