using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>汇总同一谜题下的压板。组的开关状态发生变化时，通知关联的门或其他机关。</summary>
public sealed class PressurePlateGroup : Mechanism
{
    /// <summary>决定组内多少块压板同时被占用才能触发联动。</summary>
    public enum TriggerMode
    {
        All, // 所有启用的压板都被占用，空组不触发。
        Any, // 任意一块压板被占用。
        Count // 至少有 requiredCount 块压板被占用。
    }

    public TriggerMode mode = TriggerMode.All; // 默认需要同时踩住组内所有启用的压板。
    [Min(1)] public int requiredCount = 2; // Count 模式的最低占用块数，超过可用压板总数时无法触发。
    public UnityEvent<bool> onChanged = new UnityEvent<bool>(); // 条件满足时发送 true，解除时发送 false，持续占用不重复通知。

    private readonly List<PressurePlate> plates = new List<PressurePlate>(); // 启动时收集归本组管理的压板。
    public IReadOnlyList<PressurePlate> Plates => plates; // 界面按层级顺序读取各块压板的位置和灯色。
    public bool IsTriggered { get; private set; } // 本步是否达到联动条件，供界面和其他机关读取。

    /// <summary>自动收集子孙节点上的压板。嵌套的谜题只统计自己负责的压板。</summary>
    private void Awake()
    {
        // 保留初始隐藏的压板。若中途遇到另一层压板组，则这块板属于最近的父组。
        GetComponentsInChildren(true, plates);
        plates.RemoveAll(plate => plate.GetComponentInParent<PressurePlateGroup>(true) != this);
    }

    /// <summary>等所有压板完成检测后，按选定的条件计算本组是否触发。</summary>
    public override void ResolveLinks()
    {
        // 按板计数，即使本体和回声同时站在一块板上，也只算一块。
        int available = 0;
        int pressed = 0;
        foreach (var plate in plates)
        {
            if (!plate.isActiveAndEnabled) continue;
            available++;
            if (plate.Pressed) pressed++;
        }

        // All 模式下，所有压板都被停用时不能因为 0 等于 0 就把门打开。
        int threshold = mode switch
        {
            TriggerMode.All => available,
            TriggerMode.Any => 1,
            _ => requiredCount
        };
        SetTriggered(available > 0 && pressed >= threshold);
    }

    /// <summary>停用整组时解除联动，重新启用后由下一次结算决定是否触发。</summary>
    private void OnDisable() => SetTriggered(false);

    /// <summary>只在开关状态变化时通知监听者，避免每步重复执行开门或关门动作。</summary>
    /// <param name="triggered">本次结算得到的目标开关状态。</param>
    private void SetTriggered(bool triggered)
    {
        if (IsTriggered == triggered) return;

        // 先保存再通知，监听者在回调里读取 IsTriggered 时就能拿到新值。
        IsTriggered = triggered;
        onChanged.Invoke(triggered);
    }
}
