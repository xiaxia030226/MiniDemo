

public struct InputFrame
{
    public sbyte moveX;// -1 left, 0 none, 1 right
    public byte flags;// 0:未按下;1:按下且按住;2:只按住

    public bool JumpDown => flags == 1;

    public bool JumpHeld => flags == 2;

}
