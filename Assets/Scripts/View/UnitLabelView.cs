using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ScreenSpaceOverlay Canvas上でユニットの名前・HP・装甲をスクリーン追従表示するコンポーネント
/// </summary>
public class UnitLabelView : MonoBehaviour
{
    private Transform _worldTarget;
    private RectTransform _rectTransform;
    private TextMeshProUGUI _nameText;
    private TextMeshProUGUI _statusText;

    /// <summary>
    /// ラベルを初期化する。追従対象のワールドTransformとユニット情報を設定する
    /// </summary>
    public void Initialize(Transform worldTarget, string displayName, Color teamColor,
        int maxHP, int maxArmor, TMP_FontAsset fontAsset)
    {
        _worldTarget = worldTarget;
        _rectTransform = GetComponent<RectTransform>();
        _rectTransform.pivot = new Vector2(0.5f, 0f);

        var bg = gameObject.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.55f);

        var vlg = gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.padding = new RectOffset(8, 8, 4, 4);
        vlg.spacing = 2f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var csf = gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _nameText = CreateText("NameText", fontAsset, 16, teamColor, FontStyles.Bold);
        _nameText.text = displayName;

        _statusText = CreateText("StatusText", fontAsset, 14, Color.white, FontStyles.Normal);

        UpdateDisplay(maxHP, maxHP, maxArmor, maxArmor);
    }

    /// <summary>
    /// HP・装甲値のテキストを更新する
    /// </summary>
    public void UpdateDisplay(int currentHP, int maxHP, int currentArmor, int maxArmor)
    {
        if (_statusText != null)
            _statusText.text = $"HP {currentHP}/{maxHP}  装甲 {currentArmor}/{maxArmor}";
    }

    private void Update()
    {
        if (_worldTarget == null || Camera.main == null) return;

        // ユニット上部にオフセットしたワールド座標をスクリーン座標に変換する
        var screenPos = Camera.main.WorldToScreenPoint(_worldTarget.position + Vector3.up * 2.2f);

        // カメラの後ろにある場合は非表示にする
        if (screenPos.z < 0f)
        {
            gameObject.SetActive(false);
            return;
        }

        _rectTransform.position = new Vector3(screenPos.x, screenPos.y, 0f);
    }

    private TextMeshProUGUI CreateText(string name, TMP_FontAsset font, int size,
        Color color, FontStyles style)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.AddComponent<RectTransform>();

        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        return text;
    }
}
