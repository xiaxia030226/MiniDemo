using UnityEngine;

/// <summary>角色在一个时刻的运动快照。历史中每条输入与执行该输入后的姿势放在同一槽位。</summary>
public struct Pose
{
    public Vector2 position; // 记录时刚体的二维世界坐标。
    public Vector2 velocity; // 记录时的世界速度（单位/秒），恢复后能从原速度继续上升或下落。
    public bool grounded; // 记录时脚下是否有支撑。生成回声后还要按当前地形重新检查。
    public sbyte facing; // 记录时的朝向。-1 向左，1 向右。
}
