/// <summary>按时间顺序为唯一回声提供输入。游标只随固定步前进，碰墙或跳跃失败也会消耗该步请求。</summary>
public sealed class EchoPlayback
{
    private readonly InputFrame[] frames = new InputFrame[InputHistory.Capacity]; // 独立的输入副本，后续录制不会覆盖它。

    public int Length { get; private set; } // 本轮复制的有效输入条数，超出这一长度的旧数据不会播放。
    public int Cursor { get; private set; } // 下一条输入的下标，也表示已播放的条数。每次生成时归零。
    public bool IsPlaying => Cursor < Length; // 还有输入未执行时为 true。播完后回声留在场上，持续接收空输入。

    /// <summary>开始新一轮回放，替换原有输入并从头读取。</summary>
    /// <param name="history">本体刚刚录完的窗口。只复制操作，后续位置交给当前世界求解。</param>
    public void Begin(InputHistory history)
    {
        // CopyFrames 把环形数组按时间顺序展开。只重置游标即可，旧数组尾部不会被读到。
        Length = history.CopyFrames(frames);
        Cursor = 0;
    }

    /// <summary>每个固定步读取一次。后缀自增会先读取当前槽位，再将游标前移。</summary>
    /// <returns>当前操作。播完后持续返回空输入，相当于松开所有按键。</returns>
    public InputFrame Next() => IsPlaying ? frames[Cursor++] : default;
}
