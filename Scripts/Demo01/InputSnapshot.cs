using UnityEngine;

/// <summary>在渲染帧采集键盘状态，交给 SimulationRoot 在固定步中消费。两个循环的执行次数可能不同。</summary>
public class InputSnapshot : MonoBehaviour
{
    bool jumpLatched; // 按下空格后记为 true，固定步取走后清零，避免漏掉两步之间的短按。
    bool rewindLatched; // 按下 R 后保留到单独读取，回声的输入记录中不包含这个请求。

    float moveXSampled; // 最近一帧采到的水平轴值。固定步只取它的正负号来决定方向。
    bool jumpSampled; // 最近一帧空格是否仍按住。多个固定步可以复用这次采样。

    /// <summary>每个渲染帧记录按下事件，并更新当前持续输入。</summary>
    void Update()
    {
        // 玩家可能在下一次物理步前就松开空格。这里只在按下时置位，松开时仍保留这次请求。
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpLatched = true;
        }

        // R 的消费时机独立于普通输入，原始按键不会写入 InputFrame。
        if (Input.GetKeyDown(KeyCode.R))
        {
            rewindLatched = true;
        }

        // 持续状态每帧覆盖，按住或松开会在下一次消费时生效。
        moveXSampled = Input.GetAxisRaw("Horizontal");
        jumpSampled = Input.GetKey(KeyCode.Space);
    }

    /// <summary>组装本次固定步的移动和跳跃请求，消费掉一次性的跳跃事件。</summary>
    /// <returns>可供角色执行并写入历史的一条输入。</returns>
    public InputFrame ConsumeFrame()
    {
        // 将水平轴按符号归一到 -1、0、1。跑动速度由角色配置决定。
        var frame = new InputFrame
        {
            moveX = (sbyte)System.Math.Sign(moveXSampled)
        };

        // 分别写入两个互不覆盖的标记。短按后已经松开时，可只保留 JumpDown。
        if (jumpLatched) frame.flags |= InputFrame.JumpDownMask;
        if (jumpSampled) frame.flags |= InputFrame.JumpHeldMask;

        // 只清除按下事件，避免同一次按键触发多步跳跃。方向和按住状态留给后续步骤。
        jumpLatched = false;
        return frame;
    }

    /// <summary>取走上次消费后记录的 R 请求。是否能生成回声由 EchoManager 判断。</summary>
    /// <returns>这段时间内只要按过一次 R 就返回 true，读取后清空。</returns>
    public bool ConsumeRewindLatched()
    {
        // 先保留这次请求的值再清零，这样同一次按键只会交给一个固定步。
        bool result = rewindLatched;
        rewindLatched = false;
        return result;
    }

    /// <summary>本体复位时清空事件和持续输入，避免沿用跌落前的按键。</summary>
    public void Reset()
    {
        // 同时清掉尚未执行的短按事件和上一帧的持续输入，下一次 Update 会重新采样。
        jumpLatched = false;
        rewindLatched = false;
        moveXSampled = 0;
        jumpSampled = false;
    }
}
