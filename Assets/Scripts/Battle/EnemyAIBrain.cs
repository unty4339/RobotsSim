using System.Collections.Generic;

/// <summary>
/// 敵AIの意思決定クラス。設計書「敵AIシステム仕様書.md」のUtility AIをv1向けに簡略実装する
/// </summary>
public class EnemyAIBrain
{
    /// <summary>
    /// 攻撃対象を選択する。スコアリングを簡略化し、HP最少の生存味方ユニットを返す
    /// </summary>
    public UnitDataBase SelectTarget(MechData enemy, List<UnitDataBase> aliveAllies)
    {
        if (aliveAllies.Count == 0)
            throw new System.InvalidOperationException("攻撃対象となる味方ユニットが存在しません");

        UnitDataBase weakestTarget = null;
        int lowestHP = int.MaxValue;

        foreach (var ally in aliveAllies)
        {
            if (ally.CurrentHP < lowestHP)
            {
                lowestHP = ally.CurrentHP;
                weakestTarget = ally;
            }
        }

        return weakestTarget;
    }
}
