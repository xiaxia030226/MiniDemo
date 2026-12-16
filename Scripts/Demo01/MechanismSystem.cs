using UnityEngine;

/// <summary>按关卡层级收集机关。SimulationRoot 每个固定步只需调用一次这个组件。</summary>
public sealed class MechanismSystem : MonoBehaviour
{
    private Mechanism[] mechanisms; // 启动时缓存所有子机关，包含关卡开始时隐藏、后续才会启用的机关。

    /// <summary>在关卡加载时收集一次，避免每个固定步都遍历场景层级。</summary>
    private void Awake() => mechanisms = GetComponentsInChildren<Mechanism>(true);

    /// <summary>本体复位和回声替换处理完毕后，先检测所有机关，再统一结算联动。</summary>
    /// <param name="player">本步结算后的本体。</param>
    /// <param name="echo">本步结算后的回声，未生成或已移除时处于停用状态。</param>
    public void Evaluate(CharacterMotor2D player, CharacterMotor2D echo)
    {
        // 这个方法由关卡主动调用，整个机关区停用时也要暂停调度。
        if (!isActiveAndEnabled) return;

        // 第一遍只读取角色的最终位置。组件或所在物体被停用时，暂停该机关。
        foreach (var mechanism in mechanisms)
            if (mechanism.isActiveAndEnabled) mechanism.Evaluate(player, echo);

        // 父节点通常先于子节点被收集。单独遍历第二次，保证父组读到每块子压板本步的结果。
        foreach (var mechanism in mechanisms)
            if (mechanism.isActiveAndEnabled) mechanism.ResolveLinks();
    }
}
