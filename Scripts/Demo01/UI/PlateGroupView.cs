using UnityEngine;
using UnityEngine.UI;

/// <summary>显示一个谜题下的压板和联动提示。UGUI 的网格布局负责排列和换行。</summary>
public sealed class PlateGroupView : MonoBehaviour
{
    [SerializeField] private PlateIndicator plateTemplate; // 隐藏的单板模板，包含顶部标记、灯条和场景标签。
    [SerializeField] private Text linked; // 当前组满足触发条件时显示 LINKED，具体规则由机关组决定。

    private PressurePlateGroup group; // 此视图对应的谜题，提供压板列表和本步联动结果。
    private RectTransform markerLayer; // 场景标签的父节点，独立于顶部网格布局。
    private PlateIndicator[] indicators; // 与组内压板按下标一一对应，整组隐藏后再次启用时复用。

    /// <summary>创建组视图时保存数据来源。初始隐藏的机关组要等到首次启用后才会收集压板。</summary>
    /// <param name="source">本组对应的关卡机关。</param>
    /// <param name="markers">Canvas 中用于跟随世界位置的标记层。</param>
    public void Bind(PressurePlateGroup source, RectTransform markers)
    {
        group = source;
        markerLayer = markers;
    }

    /// <summary>每帧跟随机关组的启用状态，刷新各块压板和本组联动提示。</summary>
    /// <param name="worldCamera">负责显示关卡的主相机。</param>
    public void Refresh(Camera worldCamera)
    {
        // 停用或空组不占用纵向布局空间。重新显示时使用已创建的指示器。
        bool visible = group.isActiveAndEnabled && group.Plates.Count > 0;
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        if (!visible) return;

        // 只在组第一次可见时生成指示器，此时机关组的 Awake 已完成。
        if (indicators == null)
        {
            indicators = new PlateIndicator[group.Plates.Count];
            for (int i = 0; i < indicators.Length; i++)
            {
                var indicator = Instantiate(plateTemplate, plateTemplate.transform.parent);
                indicator.Bind(group.Plates[i], markerLayer);
                indicators[i] = indicator;
            }
        }

        // 直接使用联动结果，All、Any 和 Count 三种规则都由机关组统一处理。
        linked.enabled = group.IsTriggered;
        foreach (var indicator in indicators) indicator.Refresh(worldCamera);
    }
}
