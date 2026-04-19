using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// バトル結果種別
/// </summary>
public enum BattleResultType
{
    Victory,
    Defeat
}

/// <summary>
/// 戦場の状態を保持するデータクラス。全ユニットと障害物の情報を管理する
/// </summary>
public class BattleFieldData
{
    /// <summary>戦場上の全ユニットリスト</summary>
    public List<UnitDataBase> Units { get; } = new List<UnitDataBase>();

    /// <summary>障害物のワールド座標リスト</summary>
    public List<Vector3> ObstaclePositions { get; } = new List<Vector3>();

    /// <summary>バトル結果。null = 進行中</summary>
    public BattleResultType? Result { get; set; } = null;

    /// <summary>
    /// 指定チームの生存ユニット一覧を返す
    /// </summary>
    public List<UnitDataBase> GetAliveUnits(Team team)
    {
        var result = new List<UnitDataBase>();
        foreach (var unit in Units)
        {
            if (unit.Team == team && unit.IsAlive)
                result.Add(unit);
        }
        return result;
    }

    /// <summary>
    /// IDでユニットを取得する。存在しない場合は例外をスローする
    /// </summary>
    public UnitDataBase GetUnit(string unitID)
    {
        foreach (var unit in Units)
        {
            if (unit.UnitID == unitID)
                return unit;
        }
        throw new ArgumentException($"ユニットID '{unitID}' が見つかりません");
    }
}
