using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 戦闘UIを管理するクラス。タイムライン・行動パネル・結果オーバーレイを制御する
/// </summary>
public class BattleUIManager
{
    // タイムライン（右上）
    private Transform _timelineContent;
    private readonly List<GameObject> _timelineEntries = new List<GameObject>();

    // 行動パネル（下部）
    private TextMeshProUGUI _unitNameText;
    private TextMeshProUGUI _hpText;
    private TextMeshProUGUI _armorText;
    private TextMeshProUGUI _apText;
    private TextMeshProUGUI _momentumText;
    private TextMeshProUGUI _hintText;
    private Button _attackButton;
    private Image _attackButtonImage;

    // 結果オーバーレイ
    private GameObject _resultOverlay;
    private TextMeshProUGUI _resultText;

    private TMP_FontAsset _fontAsset;

    public System.Action OnAttackButtonClicked;
    public System.Action OnEndTurnButtonClicked;

    /// <summary>
    /// 指定Canvasの子としてUI要素を手続き的に生成する
    /// </summary>
    public void Initialize(Canvas canvas, TMP_FontAsset fontAsset)
    {
        _fontAsset = fontAsset;
        CreateTimelinePanel(canvas.transform);
        CreateActionPanel(canvas.transform);
        CreateResultOverlay(canvas.transform);
    }

    /// <summary>
    /// タイムラインを再構築する。ユニット撃破後の更新にも使用する
    /// </summary>
    public void UpdateTimeline(List<UnitDataBase> orderedUnits, string currentUnitID)
    {
        foreach (var entry in _timelineEntries)
            Object.Destroy(entry);
        _timelineEntries.Clear();

        foreach (var unit in orderedUnits)
        {
            var entry = CreateTimelineEntry(unit, unit.UnitID == currentUnitID);
            entry.transform.SetParent(_timelineContent, false);
            _timelineEntries.Add(entry);
        }
    }

    /// <summary>
    /// 行動パネルを現在ターンのユニット情報で更新する
    /// </summary>
    public void UpdateActionPanel(UnitDataBase unit, bool isPlayerTurn)
    {
        _unitNameText.text = unit.DisplayName;
        _unitNameText.color = unit.Team == Team.Ally
            ? new Color(0.6f, 0.88f, 1f)
            : new Color(1f, 0.6f, 0.6f);

        _hpText.text = $"HP  {unit.CurrentHP} / {unit.MaxHP}";
        _armorText.text = $"装甲  {unit.CurrentArmor} / {unit.Armor}";

        if (unit is MechData mech)
        {
            _apText.text = BuildAPText(mech.CurrentAP, mech.MaxAP);
            _momentumText.text = $"慣性  {mech.CurrentMomentum:F2}";
        }
        else
        {
            _apText.text = string.Empty;
            _momentumText.text = string.Empty;
        }

        _hintText.text = string.Empty;
    }

    /// <summary>
    /// ヒントテキストを手動で更新する。移動・攻撃フェーズに応じてBattleControllerから呼び出す
    /// </summary>
    public void SetHintText(string text)
    {
        if (_hintText != null)
            _hintText.text = text;
    }

    /// <summary>
    /// 攻撃ボタンのアクティブ状態を切り替える
    /// </summary>
    public void SetAttackButtonActive(bool active)
    {
        if (_attackButtonImage != null)
            _attackButtonImage.color = active
                ? new Color(0.85f, 0.3f, 0.15f)
                : new Color(0.3f, 0.3f, 0.45f);
    }

    /// <summary>
    /// バトル結果オーバーレイを表示する
    /// </summary>
    public void ShowResult(BattleResultType result)
    {
        _resultOverlay.SetActive(true);
        _resultText.text = result == BattleResultType.Victory ? "勝利！" : "敗北...";
        _resultText.color = result == BattleResultType.Victory
            ? Color.yellow
            : new Color(1f, 0.4f, 0.4f);
    }

    // ==========================================================
    // 生成メソッド群
    // ==========================================================

    /// <summary>
    /// タイムラインパネル（右上）を生成する
    /// </summary>
    private void CreateTimelinePanel(Transform parent)
    {
        var panel = CreatePanel(parent, "TimelinePanel", new Color(0.07f, 0.07f, 0.13f, 0.88f));
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = new Vector2(-14f, -14f);
        panelRect.sizeDelta = new Vector2(200f, 0f);

        var vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.padding = new RectOffset(8, 8, 8, 10);
        vlg.spacing = 4;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var panelCsf = panel.AddComponent<ContentSizeFitter>();
        panelCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // タイトル行
        var title = CreateSimpleText(panel.transform, "TimelineTitle",
            fontSize: 17, color: new Color(0.8f, 0.8f, 0.8f), alignment: TextAlignmentOptions.Top, bold: true);
        title.text = "行動順";
        var titleLE = title.gameObject.AddComponent<LayoutElement>();
        titleLE.preferredHeight = 30f;

        // 区切り線
        var divGO = new GameObject("Divider");
        divGO.transform.SetParent(panel.transform, false);
        divGO.AddComponent<RectTransform>();
        var divImg = divGO.AddComponent<Image>();
        divImg.color = new Color(0.45f, 0.45f, 0.55f, 0.8f);
        var divLE = divGO.AddComponent<LayoutElement>();
        divLE.preferredHeight = 2f;

        // エントリを並べるコンテンツ領域
        var contentGO = new GameObject("TimelineContent");
        contentGO.transform.SetParent(panel.transform, false);
        contentGO.AddComponent<RectTransform>();

        var contentVlg = contentGO.AddComponent<VerticalLayoutGroup>();
        contentVlg.childAlignment = TextAnchor.UpperLeft;
        contentVlg.spacing = 4;
        contentVlg.childControlWidth = true;
        contentVlg.childControlHeight = false;
        contentVlg.childForceExpandWidth = true;
        contentVlg.childForceExpandHeight = false;

        var contentCsf = contentGO.AddComponent<ContentSizeFitter>();
        contentCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var contentLE = contentGO.AddComponent<LayoutElement>();
        contentLE.flexibleWidth = 1f;

        _timelineContent = contentGO.transform;
    }

    /// <summary>
    /// タイムラインの1エントリを生成して返す
    /// </summary>
    private GameObject CreateTimelineEntry(UnitDataBase unit, bool isCurrent)
    {
        var go = new GameObject($"Entry_{unit.UnitID}");
        go.AddComponent<RectTransform>();

        var img = go.AddComponent<Image>();
        img.color = unit.Team == Team.Ally
            ? (isCurrent ? new Color(0.22f, 0.52f, 0.95f, 0.95f) : new Color(0.13f, 0.28f, 0.58f, 0.75f))
            : (isCurrent ? new Color(0.95f, 0.28f, 0.22f, 0.95f) : new Color(0.52f, 0.13f, 0.13f, 0.75f));

        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 44f;

        // 現在ユニットには左端に黄色インジケーターを表示
        if (isCurrent)
        {
            var indGO = new GameObject("Indicator");
            indGO.transform.SetParent(go.transform, false);
            var indRect = indGO.AddComponent<RectTransform>();
            indRect.anchorMin = new Vector2(0f, 0f);
            indRect.anchorMax = new Vector2(0f, 1f);
            indRect.pivot = new Vector2(0f, 0.5f);
            indRect.offsetMin = Vector2.zero;
            indRect.offsetMax = new Vector2(4f, 0f);
            var indImg = indGO.AddComponent<Image>();
            indImg.color = Color.yellow;
        }

        // ユニット名テキスト
        var textGO = new GameObject("EntryText");
        textGO.transform.SetParent(go.transform, false);
        var textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 2f);
        textRect.offsetMax = new Vector2(-4f, -2f);

        var text = textGO.AddComponent<TextMeshProUGUI>();
        text.font = _fontAsset;
        text.fontSize = isCurrent ? 17 : 15;
        text.fontStyle = isCurrent ? FontStyles.Bold : FontStyles.Normal;
        text.alignment = TextAlignmentOptions.Left;
        text.color = Color.white;

        // HP状態をシンボルで補足表示
        float hpRatio = unit.MaxHP > 0 ? (float)unit.CurrentHP / unit.MaxHP : 0f;
        string hpMark = hpRatio > 0.6f ? string.Empty : hpRatio > 0.3f ? " \u25b2" : " \u25bc";
        text.text = $"{unit.DisplayName}{hpMark}";

        return go;
    }

    /// <summary>
    /// 行動パネル（下部中央）を生成する
    /// </summary>
    private void CreateActionPanel(Transform parent)
    {
        var panel = CreatePanel(parent, "ActionPanel", new Color(0.07f, 0.07f, 0.13f, 0.88f));
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0f, 14f);
        panelRect.sizeDelta = new Vector2(880f, 0f);

        var vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.padding = new RectOffset(18, 18, 10, 10);
        vlg.spacing = 5;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var csf = panel.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ユニット名（Row 1）
        _unitNameText = CreateSimpleText(panel.transform, "UnitName",
            fontSize: 28, color: Color.white, alignment: TextAlignmentOptions.Left, bold: true);
        _unitNameText.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;

        // ステータス行（Row 2）
        var statsRow = new GameObject("StatsRow");
        statsRow.transform.SetParent(panel.transform, false);
        statsRow.AddComponent<RectTransform>();
        statsRow.AddComponent<LayoutElement>().preferredHeight = 34f;

        var hlg = statsRow.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.spacing = 20f;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        _hpText = CreateSimpleText(statsRow.transform, "HPText",
            fontSize: 21, color: new Color(0.65f, 1f, 0.65f), alignment: TextAlignmentOptions.Left, bold: false);
        _hpText.gameObject.AddComponent<LayoutElement>().preferredWidth = 160f;

        _armorText = CreateSimpleText(statsRow.transform, "ArmorText",
            fontSize: 21, color: new Color(0.65f, 0.85f, 1f), alignment: TextAlignmentOptions.Left, bold: false);
        _armorText.gameObject.AddComponent<LayoutElement>().preferredWidth = 180f;

        _apText = CreateSimpleText(statsRow.transform, "APText",
            fontSize: 21, color: new Color(1f, 0.92f, 0.38f), alignment: TextAlignmentOptions.Left, bold: false);
        _apText.gameObject.AddComponent<LayoutElement>().preferredWidth = 200f;

        _momentumText = CreateSimpleText(statsRow.transform, "MomentumText",
            fontSize: 21, color: new Color(0.9f, 0.75f, 0.45f), alignment: TextAlignmentOptions.Left, bold: false);
        _momentumText.gameObject.AddComponent<LayoutElement>().preferredWidth = 160f;

        // ヒントテキスト（Row 3）
        _hintText = CreateSimpleText(panel.transform, "HintText",
            fontSize: 18, color: Color.yellow, alignment: TextAlignmentOptions.Center, bold: false);
        _hintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

        // ボタン行（Row 4）
        var buttonRow = new GameObject("ButtonRow");
        buttonRow.transform.SetParent(panel.transform, false);
        buttonRow.AddComponent<RectTransform>();
        buttonRow.AddComponent<LayoutElement>().preferredHeight = 44f;

        var btnHlg = buttonRow.AddComponent<HorizontalLayoutGroup>();
        btnHlg.childAlignment = TextAnchor.MiddleLeft;
        btnHlg.spacing = 20f;
        btnHlg.childControlWidth = false;
        btnHlg.childControlHeight = true;
        btnHlg.childForceExpandWidth = false;
        btnHlg.childForceExpandHeight = true;

        _attackButton = CreateButton(buttonRow.transform, "AttackButton", "攻撃",
            new Color(0.3f, 0.3f, 0.45f), 260f);
        _attackButtonImage = _attackButton.GetComponent<Image>();
        _attackButton.onClick.AddListener(() => OnAttackButtonClicked?.Invoke());

        var endTurnBtn = CreateButton(buttonRow.transform, "EndTurnButton", "ターン終了",
            new Color(0.2f, 0.45f, 0.25f), 260f);
        endTurnBtn.onClick.AddListener(() => OnEndTurnButtonClicked?.Invoke());
    }

    /// <summary>
    /// 結果オーバーレイ（全画面）を生成する
    /// </summary>
    private void CreateResultOverlay(Transform parent)
    {
        _resultOverlay = CreatePanel(parent, "ResultOverlay", new Color(0f, 0f, 0f, 0.72f));
        var rect = _resultOverlay.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        _resultText = CreateSimpleText(_resultOverlay.transform, "ResultText",
            fontSize: 60, color: Color.white, alignment: TextAlignmentOptions.Center, bold: true);
        var resultRect = _resultText.GetComponent<RectTransform>();
        resultRect.anchorMin = new Vector2(0.5f, 0.5f);
        resultRect.anchorMax = new Vector2(0.5f, 0.5f);
        resultRect.pivot = new Vector2(0.5f, 0.5f);
        resultRect.anchoredPosition = Vector2.zero;
        resultRect.sizeDelta = new Vector2(800f, 130f);

        _resultOverlay.SetActive(false);
    }

    // ==========================================================
    // ユーティリティ
    // ==========================================================

    /// <summary>
    /// APの残量を黒丸（●）と白丸（○）で表現したテキストを生成する
    /// </summary>
    private string BuildAPText(int current, int max)
    {
        var sb = new StringBuilder("AP  ");
        for (int i = 0; i < max; i++)
            sb.Append(i < current ? "\u25CF " : "\u25CB ");
        return sb.ToString().TrimEnd();
    }

    private Button CreateButton(Transform parent, string name, string label,
        Color bgColor, float width, float height = 44f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();

        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.preferredHeight = height;

        var img = go.AddComponent<Image>();
        img.color = bgColor;

        var btn = go.AddComponent<Button>();
        var cb = btn.colors;
        cb.highlightedColor = new Color(bgColor.r + 0.12f, bgColor.g + 0.12f, bgColor.b + 0.12f, 1f);
        cb.pressedColor     = new Color(bgColor.r - 0.1f,  bgColor.g - 0.1f,  bgColor.b - 0.1f,  1f);
        btn.colors = cb;
        btn.targetGraphic = img;

        var labelGO = new GameObject("Label");
        labelGO.transform.SetParent(go.transform, false);
        var labelRect = labelGO.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        var text = labelGO.AddComponent<TextMeshProUGUI>();
        text.font = _fontAsset;
        text.fontSize = 20;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.text = label;

        return btn;
    }

    private GameObject CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    private TextMeshProUGUI CreateSimpleText(Transform parent, string name,
        int fontSize, Color color, TextAlignmentOptions alignment, bool bold)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();

        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = _fontAsset;
        text.fontSize = fontSize;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.alignment = alignment;
        text.color = color;

        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(1f, -1f);

        return text;
    }
}
