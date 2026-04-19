using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 戦闘UIを管理するクラス。ターン表示・操作ヒント・結果オーバーレイを制御する
/// </summary>
public class BattleUIManager
{
    private Text _turnText;
    private Text _hintText;
    private GameObject _resultOverlay;
    private Text _resultText;

    /// <summary>
    /// 指定Canvasの子としてUI要素を手続き的に生成する
    /// </summary>
    public void Initialize(Canvas canvas)
    {
        // ターン表示（上部中央）
        _turnText = CreateText(
            canvas.transform, "TurnText",
            new Vector2(0, -50), new Vector2(700, 55),
            fontSize: 30, Color.white);

        // 操作ヒント（ターン表示の下）
        _hintText = CreateText(
            canvas.transform, "HintText",
            new Vector2(0, -100), new Vector2(700, 40),
            fontSize: 22, Color.yellow);

        // 結果オーバーレイ（全画面半透明黒）
        _resultOverlay = CreatePanel(canvas.transform, "ResultOverlay", new Color(0, 0, 0, 0.72f));
        _resultText = CreateText(
            _resultOverlay.transform, "ResultText",
            Vector2.zero, new Vector2(700, 120),
            fontSize: 54, Color.white);
        // アンカーを中央に変更
        var rt = _resultText.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        _resultOverlay.SetActive(false);
    }

    /// <summary>
    /// ターン表示と操作ヒントテキストを更新する
    /// </summary>
    public void SetTurnDisplay(string unitName, bool isPlayerTurn)
    {
        _turnText.text = $"{unitName} のターン";
        _hintText.text = isPlayerTurn ? "▶ 敵をクリックして攻撃" : "";
    }

    /// <summary>
    /// バトル結果オーバーレイを表示する
    /// </summary>
    public void ShowResult(BattleResultType result)
    {
        _resultOverlay.SetActive(true);
        if (result == BattleResultType.Victory)
        {
            _resultText.text = "勝利！";
            _resultText.color = Color.yellow;
        }
        else
        {
            _resultText.text = "敗北...";
            _resultText.color = new Color(1f, 0.4f, 0.4f);
        }
    }

    private Text CreateText(Transform parent, string name, Vector2 anchoredPos, Vector2 size, int fontSize, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        var text = go.AddComponent<Text>();
        text.font = GetDefaultFont();
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;

        // テキストの視認性向上のため影を追加
        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.8f);
        shadow.effectDistance = new Vector2(2, -2);

        return text;
    }

    private GameObject CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var image = go.AddComponent<Image>();
        image.color = color;
        return go;
    }

    private Font GetDefaultFont()
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }
}
