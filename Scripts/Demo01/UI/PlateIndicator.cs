using UnityEngine;
using UnityEngine.UI;

/// <summary>一块压板对应一个顶部指示器和一个跟随场景位置的标签，两处共用同一标记。</summary>
public sealed class PlateIndicator : MonoBehaviour
{
    [SerializeField] private Text caption; // 顶部网格内的短标记，例如 A。
    [SerializeField] private Image lamp; // 顶部标记下方的灯条，颜色跟随压板占用状态。
    [SerializeField] private Text marker; // 显示在关卡压板下方的标签。
    [SerializeField] private Color pressedColor; // 有角色踩住压板时的灯色，空闲颜色取自模板。
    [SerializeField] private float markerOffset = 1.2f; // 标签相对压板中心向下偏移的世界单位数。

    private PressurePlate plate; // 提供标记文字、占用状态和世界坐标的压板。
    private RectTransform markerLayer; // 屏幕中心为原点的全屏节点，负责承载场景标签。
    private Color idleColor; // 初次绑定时记录模板的灯色，角色离开时恢复。

    /// <summary>首次显示时绑定一块压板，并把跟随场景的标签移出顶部布局。</summary>
    /// <param name="source">本指示器负责显示的压板。</param>
    /// <param name="markers">Canvas 下的全屏标记层。</param>
    public void Bind(PressurePlate source, RectTransform markers)
    {
        plate = source;
        idleColor = lamp.color;
        name = plate.name;

        // 保留标签以父节点中心为基准的锚点，避免它随网格换行或联动提示移动。
        markerLayer = markers;
        marker.rectTransform.SetParent(markerLayer, false);
        marker.name = plate.name;
        gameObject.SetActive(true);
    }

    /// <summary>读取本步占用状态，并将压板的世界位置转换成 Canvas 内的标签位置。</summary>
    /// <param name="worldCamera">投影场景坐标使用的主相机。</param>
    public void Refresh(Camera worldCamera)
    {
        // 单块压板停用时保留网格中的槽位，其他板的标记不会来回移动。
        bool visible = plate.isActiveAndEnabled;
        caption.enabled = lamp.enabled = visible;
        if (!visible)
        {
            marker.enabled = false;
            return;
        }

        // 顶部与场景使用相同的文字，灯条只反映单块压板的状态。
        caption.text = marker.text = plate.label;
        lamp.color = plate.Pressed ? pressedColor : idleColor;

        // 先用主相机投影到屏幕，再换算到标记层。Overlay 画布换算时使用 null 相机。
        Vector3 screen = worldCamera.WorldToScreenPoint(plate.transform.position + Vector3.down * markerOffset);
        marker.enabled = screen.z > 0 && worldCamera.pixelRect.Contains(screen);
        if (!marker.enabled) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(markerLayer, screen, null, out Vector2 position);
        marker.rectTransform.anchoredPosition = position;
    }

    /// <summary>组隐藏时标签已经移到独立标记层，需要同步隐藏，避免画面残留。</summary>
    private void OnDisable()
    {
        if (marker) marker.enabled = false;
    }
}
