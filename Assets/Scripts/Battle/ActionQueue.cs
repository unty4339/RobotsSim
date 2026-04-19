using System.Collections.Generic;

/// <summary>
/// バトルのターン順を管理するキュー。設計書BattleField.md準拠で味方→敵の順に構築する
/// </summary>
public class ActionQueue
{
    private readonly List<string> _turnOrder = new List<string>();
    private int _currentIndex;

    /// <summary>
    /// ターンキューを構築する。味方ユニットを先に追加し、次に敵ユニットを追加する
    /// </summary>
    public void BuildQueue(List<UnitDataBase> allies, List<UnitDataBase> enemies)
    {
        _turnOrder.Clear();
        _currentIndex = 0;
        foreach (var ally in allies)
            _turnOrder.Add(ally.UnitID);
        foreach (var enemy in enemies)
            _turnOrder.Add(enemy.UnitID);
    }

    /// <summary>
    /// 現在ターンのユニットIDを返す
    /// </summary>
    public string GetCurrentUnitID()
    {
        if (_turnOrder.Count == 0)
            throw new System.InvalidOperationException("ターンキューが空です");
        return _turnOrder[_currentIndex];
    }

    /// <summary>
    /// 次のユニットのターンに進む。末尾に達した場合は先頭に折り返す
    /// </summary>
    public void AdvanceTurn()
    {
        if (_turnOrder.Count == 0) return;
        _currentIndex = (_currentIndex + 1) % _turnOrder.Count;
    }

    /// <summary>
    /// 現在ユニットを先頭としたターン順のIDスナップショットを返す
    /// </summary>
    public List<string> GetOrderSnapshot()
    {
        var result = new List<string>(_turnOrder.Count);
        for (int i = 0; i < _turnOrder.Count; i++)
            result.Add(_turnOrder[(_currentIndex + i) % _turnOrder.Count]);
        return result;
    }

    /// <summary>
    /// 特定ユニットをキューから除外する。撃破時に呼び出す
    /// </summary>
    public void RemoveUnit(string unitID)
    {
        int removedIndex = _turnOrder.IndexOf(unitID);
        if (removedIndex < 0) return;

        _turnOrder.RemoveAt(removedIndex);

        // 除外位置より後ろにいたカーソルをズレ補正
        if (removedIndex < _currentIndex)
            _currentIndex--;

        if (_turnOrder.Count > 0)
            _currentIndex = _currentIndex % _turnOrder.Count;
    }
}
