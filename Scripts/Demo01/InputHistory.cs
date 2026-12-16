/// <summary>循环保存本体最近的输入和姿势。按 R 时，回声从最早一条输入之前的姿势开始行动。</summary>
public class InputHistory
{
    public const int Capacity = 300; // 最多保留的固定步数。每秒 60 步时，300 步就是 5 秒。

    private readonly InputFrame[] frames = new InputFrame[Capacity]; // 按时间顺序循环写入本体的操作。
    private readonly Pose[] poses = new Pose[Capacity]; // 与输入一一对应的步末姿势，覆盖时用来更新回声起点。
    private int nextIndex; // 下一次写入的下标。数组写满后，这里恰好存着最早的一条输入。

    public int Count { get; private set; } // 当前有效输入数。写满后保持为 Capacity，复位时归零。
    public Pose InitialPose { get; private set; } // 最早一条输入执行前的本体姿势，决定回声从哪里开始行动。

    /// <summary>本体出生或复位时开始一段新的录制。</summary>
    /// <param name="initialPose">本体执行第一条输入之前的姿势。</param>
    public void Begin(in Pose initialPose)
    {
        // 从数组开头重新写入。只复制 Count 条有效输入，旧数据不会进入新回声。
        nextIndex = 0;
        Count = 0;
        InitialPose = initialPose;
    }

    /// <summary>每个固定步结束时，保存本体的输入和执行结果。</summary>
    /// <param name="frame">本步交给本体的操作。</param>
    /// <param name="pose">物理结算后、处理 R 请求前的本体姿势。</param>
    public void Write(in InputFrame frame, in Pose pose)
    {
        // 写入第 301 步时会覆盖第 1 步。先取出第 1 步的结束姿势，它就是第 2 步的起点。
        if (Count == Capacity) InitialPose = poses[nextIndex];
        else Count++;

        // 两个数组共用一个下标，写到末尾后回到 0。
        frames[nextIndex] = frame;
        poses[nextIndex] = pose;
        nextIndex = (nextIndex + 1) % Capacity;
    }

    /// <summary>按 R 生成回声时，按时间顺序复制输入。本体继续录制不会改动这份副本。</summary>
    /// <param name="destination">回声复用的输入数组，长度为 Capacity。</param>
    /// <returns>本次复制的有效输入条数，也是回声要播放的步数。</returns>
    public int CopyFrames(InputFrame[] destination)
    {
        // 未写满时从 0 开始读。写满后从最早一条开始，读到数组末尾就绕回开头。
        int start = Count == Capacity ? nextIndex : 0;
        for (int i = 0; i < Count; i++)
            destination[i] = frames[(start + i) % Capacity];

        return Count;
    }
}
