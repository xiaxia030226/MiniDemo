/// <summary>一个固定步的操作请求。实时控制和回声播放都用这两个字段，实际运动结果另存到 Pose。</summary>
public struct InputFrame
{
    public const byte JumpDownMask = 1 << 0; // 用第 0 位记录两次读取之间是否按下过跳跃键，快速点按也能保留。
    public const byte JumpHeldMask = 1 << 1; // 用第 1 位记录最近一次采样时跳跃键是否仍按住。

    public sbyte moveX; // 水平输入方向。-1 向左，0 无方向，1 向右。
    public byte flags; // 用一个字节保存多个按键状态，写入时按位或，读取时按位与。

    public bool JumpDown => (flags & JumpDownMask) != 0; // 本步是否请求起跳。起跳还需要脚下有支撑。
    public bool JumpHeld => (flags & JumpHeldMask) != 0; // 跳跃键是否仍按住。普通跳跃只看 JumpDown。
}
