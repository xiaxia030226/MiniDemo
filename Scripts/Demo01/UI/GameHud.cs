using UnityEngine;
using UnityEngine.UI;

/// <summary>关卡 Canvas 的入口。每帧读取最新模拟结果，更新录制、回声和机关显示。</summary>
public sealed class GameHud : MonoBehaviour
{
    [SerializeField] private SimulationRoot simulation; // 当前关卡的数据来源。界面只读取状态，不推进物理或消耗输入。
    [SerializeField] private Camera worldCamera; // 主相机，用于把关卡中的压板位置投影到屏幕上。

    [SerializeField] private Text historyStatus; // R 键当前可执行的操作，或暂时无法生成回声的原因。
    [SerializeField] private RectTransform historyFill; // 金色填充条，满格代表最近 300 步都已录满。
    [SerializeField] private Text echoStatus; // 回声未生成、播放中或播完留场时的提示。
    [SerializeField] private RectTransform echoFill; // 蓝色填充条，满格代表本轮回声已播完自己的输入副本。

    [SerializeField] private PlateGroupView groupTemplate; // 默认隐藏的组模板，每个压板组复制一份。
    [SerializeField] private RectTransform markerLayer; // 铺满屏幕的标记层，压板上方的界面布局不会改变场景标记的位置。
    private PlateGroupView[] groupViews; // 按层级顺序缓存组视图，刷新时无需重新搜索场景。

    /// <summary>界面首次启用时收集关卡中的压板组，包括开局时尚未启用的组。</summary>
    private void Start()
    {
        // 只创建显示对象。每组的压板数量和触发条件仍由关卡中的 PressurePlateGroup 决定。
        var groups = simulation.mechanisms.GetComponentsInChildren<PressurePlateGroup>(true);
        groupViews = new PlateGroupView[groups.Length];
        for (int i = 0; i < groups.Length; i++)
        {
            var view = Instantiate(groupTemplate, groupTemplate.transform.parent);
            view.name = groups[i].name;
            view.Bind(groups[i], markerLayer);
            groupViews[i] = view;
        }
    }

    /// <summary>在本帧的固定步结算完毕后，统一刷新 HUD。隐藏整个 Canvas 不会中断游戏。</summary>
    private void LateUpdate()
    {
        // 录制条按窗口容量计算。录满后继续覆盖最早的输入，进度保持满格。
        var echo = simulation.Echo;
        historyStatus.text = simulation.Request switch
        {
            EchoRequest.TooShort => "RECORDING",
            EchoRequest.Blocked => "BLOCKED",
            _ => echo.Active ? "REPLACE" : "READY"
        };
        SetProgress(historyFill, (float)simulation.History.Count / InputHistory.Capacity);

        // 回声可能只复制了不足五秒的操作，因此用自己的播放长度计算。离场时不再显示上次进度。
        var playback = echo.Playback;
        echoStatus.text = !echo.Active ? "OFF" : playback.IsPlaying ? "PLAY" : "IDLE";
        SetProgress(echoFill, echo.Active ? (float)playback.Cursor / playback.Length : 0f);

        // 每个组分别显示板灯和联动结果，场景标记跟随主相机。
        foreach (var view in groupViews) view.Refresh(worldCamera);
    }

    /// <summary>保持填充条左边缘不动，用右侧锚点控制它占据底轨的比例。</summary>
    /// <param name="fill">底轨下的填充图像，左下锚点固定在原点。</param>
    /// <param name="progress">0 表示空条，1 表示填满整个底轨。</param>
    private static void SetProgress(RectTransform fill, float progress)
    {
        // 播完或录满后比例保持不变，跳过重复的布局更新。
        if (fill.anchorMax.x != progress) fill.anchorMax = new Vector2(progress, 1f);
    }
}
