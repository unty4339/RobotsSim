using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ユニットのキューブ表現とHP/装甲表示を管理するMonoBehaviourコンポーネント
/// </summary>
public class UnitView : MonoBehaviour
{
    /// <summary>このビューが対応するユニットID</summary>
    public string UnitID { get; private set; }

    private Renderer _renderer;
    private Color _baseColor;
    private Text _hpText;
    private Transform _canvasTransform;

    /// <summary>
    /// ビューを初期化する。ユニットIDと表示色を設定し、HP表示用WorldSpace UIを構築する
    /// </summary>
    public void Initialize(string unitID, Color color, int maxHP, int maxArmor)
    {
        UnitID = unitID;
        _renderer = GetComponent<Renderer>();
        _baseColor = color;
        // マテリアルはBattleControllerのCreateCubeでAddressables経由で設定済み

        var canvasGO = new GameObject("HPCanvas");
        canvasGO.transform.SetParent(transform);
        canvasGO.transform.localPosition = new Vector3(0, 1.8f, 0);
        canvasGO.transform.localScale = Vector3.one * 0.012f;
        _canvasTransform = canvasGO.transform;

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rectTransform = canvasGO.GetComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(300, 80);

        var textGO = new GameObject("HPText");
        textGO.transform.SetParent(canvasGO.transform);
        var textRect = textGO.AddComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(300, 80);
        textRect.anchoredPosition = Vector2.zero;

        _hpText = textGO.AddComponent<Text>();
        _hpText.font = GetDefaultFont();
        _hpText.fontSize = 26;
        _hpText.fontStyle = FontStyle.Bold;
        _hpText.alignment = TextAnchor.MiddleCenter;
        _hpText.color = Color.white;

        UpdateDisplay(maxHP, maxHP, maxArmor, maxArmor);
    }

    /// <summary>
    /// HP・装甲の表示テキストを更新する
    /// </summary>
    public void UpdateDisplay(int currentHP, int maxHP, int currentArmor, int maxArmor)
    {
        if (_hpText != null)
            _hpText.text = $"HP {currentHP}/{maxHP}\n装甲 {currentArmor}/{maxArmor}";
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

    private void LateUpdate()
    {
        // HP表示をカメラ方向に向け続ける
        if (_canvasTransform != null && Camera.main != null)
        {
            _canvasTransform.rotation = Camera.main.transform.rotation;
        }
    }

    private Font GetDefaultFont()
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }
}
