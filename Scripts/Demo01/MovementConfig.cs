using UnityEngine;

/// <summary>可在 Inspector 中调节的运动参数。使用世界单位和秒，数值由本体与回声共享。</summary>
[CreateAssetMenu(menuName = "Demo01/Movement Config", fileName = "CharacterMovement")]
public sealed class MovementConfig : ScriptableObject
{
    [Min(0)] public float runSpeed = 6f; // 相对脚下支撑物的水平跑速（单位/秒）。平台速度会叠加到目标速度上。
    [Min(0)] public float acceleration = 60f; // 按方向键时的水平加速度（单位/秒²），越大越快达到目标速度。
    [Min(0)] public float deceleration = 60f; // 松开方向键时的制动加速度（单位/秒²）。侧面碰到另一名角色时会减弱。

    [Min(0)] public float jumpSpeed = 12f; // 起跳时的向上初速度（单位/秒），与重力共同决定跳跃高度。
    [Min(0)] public float gravity = 40f; // 向下的重力加速度大小（单位/秒²），Awake 时会换算成刚体的重力倍率。
    [Min(0)] public float maxFallSpeed = 25f; // 下落速度上限（单位/秒）。这里填正数，向下的 Y 速度为负。

    [Range(0.01f, 1f)] public float minGroundNormalY = 0.7f; // 地面法线的 Y 分量下限。值越大，能站立的坡度越小。
}
