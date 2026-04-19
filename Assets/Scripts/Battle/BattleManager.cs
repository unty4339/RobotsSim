using System.Collections.Generic;

/// <summary>
/// バトルのフローを制御するクラス。設計書BattleField.md準拠でターン進行・攻撃実行・勝敗判定を担う
/// </summary>
public class BattleManager
{
    private BattleFieldData _field;
    private ActionQueue _queue;

    /// <summary>
    /// バトル開始時に呼び出す。フィールドデータとターンキューを初期化する
    /// </summary>
    public void Initialize(BattleFieldData field)
    {
        _field = field;
        _queue = new ActionQueue();
        var allies = field.GetAliveUnits(Team.Ally);
        var enemies = field.GetAliveUnits(Team.Enemy);
        _queue.BuildQueue(allies, enemies);
    }

    /// <summary>
    /// 現在ターンのユニットデータを返す
    /// </summary>
    public UnitDataBase GetCurrentUnit()
    {
        return _field.GetUnit(_queue.GetCurrentUnitID());
    }

    /// <summary>
    /// 攻撃を実行しダメージ結果を返す。防御者が撃破された場合はターンキューから除外する
    /// </summary>
    public DamageResult ExecuteAttack(string attackerID, string targetID)
    {
        var attacker = _field.GetUnit(attackerID) as MechData;
        var target = _field.GetUnit(targetID);

        if (attacker == null)
            throw new System.InvalidOperationException($"攻撃者 '{attackerID}' がMechDataではありません");

        var result = DamageCalculator.Compute(attacker, target);
        DamageCalculator.Apply(target, result);

        if (!target.IsAlive)
            _queue.RemoveUnit(targetID);

        return result;
    }

    /// <summary>
    /// 現在のターンを終了し、次のユニットのターンに進む
    /// </summary>
    public void AdvanceTurn()
    {
        _queue.AdvanceTurn();
    }

    /// <summary>
    /// 勝敗を確認する。決着がついていない場合はnullを返す
    /// </summary>
    public BattleResultType? CheckVictory()
    {
        if (_field.GetAliveUnits(Team.Enemy).Count == 0)
        {
            _field.Result = BattleResultType.Victory;
            return BattleResultType.Victory;
        }
        if (_field.GetAliveUnits(Team.Ally).Count == 0)
        {
            _field.Result = BattleResultType.Defeat;
            return BattleResultType.Defeat;
        }
        return null;
    }
}
