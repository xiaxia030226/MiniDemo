using UnityEngine;

/// <summary>关卡机关的公共入口。机关可以检测角色、响应其他机关，或同时参与这两个阶段。</summary>
public abstract class Mechanism : MonoBehaviour
{
    /// <summary>第一阶段，按本步最终位置更新自身状态。压板等需要检测角色的机关重写此方法。</summary>
    /// <param name="player">本体，跌落时已回到出生点。</param>
    /// <param name="echo">可复用的回声，只有在场时才参与检测。</param>
    public virtual void Evaluate(CharacterMotor2D player, CharacterMotor2D echo) { }

    /// <summary>第二阶段，所有机关都已完成检测。需要组合检测结果的机关在这里更新联动状态。</summary>
    public virtual void ResolveLinks() { }
}
