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
    /// ターン開始処理を行う。APを最大値まで回復し、移動フラグをリセットする。
    /// 前ターンに移動しなかった場合は慣性もリセットする
    /// </summary>
    public void BeginUnitTurn()
    {
        if (GetCurrentUnit() is MechData mech)
        {
            if (!mech.HasMoved)
                mech.CurrentMomentum = 0f;
            mech.CurrentAP = mech.MaxAP;
            mech.HasMoved  = false;
        }
    }

    /// <summary>
    /// 現在ユニットを先頭としたターン順のUnitIDリストを返す
    /// </summary>
    public List<string> GetTurnOrderIDs()
    {
        return _queue.GetOrderSnapshot();
    }

    /// <summary>
    /// 攻撃を実行しダメージ結果を返す。攻撃者のAPを全消費し、防御者が撃破された場合はキューから除外する
    /// </summary>
    public DamageResult ExecuteAttack(string attackerID, string targetID)
    {
        var attacker = _field.GetUnit(attackerID) as MechData;
        var target = _field.GetUnit(targetID);

        if (attacker == null)
            throw new System.InvalidOperationException($"攻撃者 '{attackerID}' がMechDataではありません");

        var result = DamageCalculator.Compute(attacker, target);
        DamageCalculator.Apply(target, result);

        // 攻撃でAP全消費
        attacker.CurrentAP = 0;

        if (!target.IsAlive)
            _queue.RemoveUnit(targetID);

        return result;
    }

    /// <summary>
    /// 指定ユニットの移動を確定させる。位置・向き・慣性・移動済みフラグを更新する
    /// </summary>
    /// <param name="unitID">移動させるユニットのID</param>
    /// <param name="worldDest">移動先ワールド座標（Y成分は現在値を維持）</param>
    /// <param name="newFacingAngle">移動後の向き（度数法、Y軸回転）</param>
    /// <param name="newMomentum">次ターンへ引き継ぐ慣性量</param>
    public void ExecuteMove(string unitID, UnityEngine.Vector3 worldDest, float newFacingAngle, float newMomentum)
    {
        var unit = _field.GetUnit(unitID) as MechData;
        if (unit == null)
            throw new System.InvalidOperationException($"ユニット '{unitID}' がMechDataではありません");

        unit.Position        = new UnityEngine.Vector3(worldDest.x, unit.Position.y, worldDest.z);
        unit.FacingAngle     = newFacingAngle;
        unit.CurrentMomentum = newMomentum;
        unit.HasMoved        = true;
    }

    /// <summary>
    /// 現在のターンを終了し、次のユニットのターンに進む
    /// </summary>
    public void AdvanceTurn()
    {
        _queue.AdvanceTurn();
    }

    /// <summary>
    /// ターン終了が可能かどうかを返す
    /// </summary>
    public bool CanEndTurn()
    {
        // TODO: 行動制限ルールが追加されたらここで判定する
        return true;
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
