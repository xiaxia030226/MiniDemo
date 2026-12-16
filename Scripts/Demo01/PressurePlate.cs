using UnityEngine;

/// <summary>按角色结算后的实际位置判定一块压板是否被占用，并同步更新指示灯。</summary>
[RequireComponent(typeof(BoxCollider2D))]
public sealed class PressurePlate : Mechanism
{
    public string label; // 压板在场景和界面中的短标记，例如 A。修改标记不影响机关分组。
    public SpriteRenderer lamp; // 可选指示灯。占用时亮绿色，空闲时亮橙色，留空时仅参与检测和联动。
    private BoxCollider2D sensor; // 只检测角色是否重叠的触发盒，不会挡住或支撑角色。
    public bool Pressed { get; private set; } // 本步结算后，本体或在场回声与触发盒重叠时为 true。

    /// <summary>缓存压板的检测区域，供每个固定步重复使用。</summary>
    private void Awake() => sensor = GetComponent<BoxCollider2D>();

    /// <summary>在回声替换和跌落复位之后检查占用。新旧回声都在同一块板上时，指示灯会保持连续。</summary>
    /// <param name="player">本体，始终参与检测。</param>
    /// <param name="echo">回声，只有激活时才参与检测。</param>
    public override void Evaluate(CharacterMotor2D player, CharacterMotor2D echo)
    {
        // 本体已压住时可直接判定为真。否则再检查回声，避免停用的碰撞盒参与检测。
        Pressed = sensor.Distance(player.Box).isOverlapped ||
                  (echo.gameObject.activeSelf && sensor.Distance(echo.Box).isOverlapped);
        // 板灯和界面都读取本步的占用结果，确保两处显示一致。
        Display(Pressed);
    }

    /// <summary>单独停用压板时清除占用，避免指示灯继续显示上次踩下的状态。</summary>
    private void OnDisable()
    {
        Pressed = false;
        Display(false);
    }

    /// <summary>只刷新指示灯的颜色，编辑器配置场景时也可以单独调用。</summary>
    /// <param name="pressed">占用时显示绿色，空闲时显示橙色。</param>
    public void Display(bool pressed)
    {
        if (lamp) lamp.color = pressed ? new Color(0.28f, 1f, 0.68f) : new Color(0.95f, 0.55f, 0.21f);
    }
}
