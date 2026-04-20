using System.Collections;
using UnityEngine;

/// <summary>
/// ユニットのキューブ表現とHP/装甲表示を管理するMonoBehaviourコンポーネント
/// </summary>
public class UnitView : MonoBehaviour
{
    /// <summary>このビューが対応するユニットID</summary>
    public string UnitID { get; private set; }

    private Renderer _renderer;
    private Color _baseColor;

    /// <summary>
    /// ビューを初期化する。ユニットIDと表示色を設定する
    /// </summary>
    public void Initialize(string unitID, Color color)
    {
        UnitID = unitID;
        _renderer = GetComponent<Renderer>();
        _baseColor = color;
    }

    /// <summary>
    /// 現在ターンのユニットとして黄色ハイライトを適用する。falseで元の色に戻す
    /// </summary>
    public void SetHighlight(bool active)
    {
        if (_renderer != null)
            _renderer.material.color = active ? Color.yellow : _baseColor;
    }

    /// <summary>
    /// 攻撃エフェクトを再生する。キューブを白にフラッシュさせる
    /// </summary>
    public IEnumerator PlayAttackEffect()
    {
        _renderer.material.color = Color.white;
        yield return new WaitForSeconds(0.2f);
        _renderer.material.color = _baseColor;
    }

    /// <summary>
    /// 被弾エフェクトを再生する。キューブを赤にフラッシュさせる
    /// </summary>
    public IEnumerator PlayDamageEffect()
    {
        _renderer.material.color = new Color(1f, 0.3f, 0.3f);
        yield return new WaitForSeconds(0.35f);
        _renderer.material.color = _baseColor;
    }

    /// <summary>
    /// ユニット撃破時の処理。キューブを非表示にする
    /// </summary>
    public void OnUnitDestroyed()
    {
        gameObject.SetActive(false);
    }


}
