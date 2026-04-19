using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 戦闘シーン全体を制御するメインオーケストレーター。
/// シーンの手続き的構築とゲームループを担う。
/// SampleSceneの空のGameObjectにアタッチしてPlayを押すだけで動作する
/// </summary>
public class BattleController : MonoBehaviour
{
    // --- データ ---
    private BattleFieldData _fieldData;
    private BattleManager _battleManager;
    private EnemyAIBrain _enemyAI;

    // --- ビュー ---
    private readonly Dictionary<string, UnitView> _unitViews = new Dictionary<string, UnitView>();
    private BattleUIManager _uiManager;

    // --- アセット ---
    private Material _defaultMaterial;
    private TMP_FontAsset _fontAsset;

    // --- 状態 ---
    private BattleState _state = BattleState.PlayerTurn;

    /// <summary>
    /// Addressablesからマテリアルをロードしてシーンを構築する。
    /// ロードに失敗した場合はStandardシェーダーのフォールバックマテリアルを使用する
    /// </summary>
    private async void Start()
    {
        _defaultMaterial = await AddressableLoader.LoadAsync<Material>("DefaultMaterial.mat");
        _fontAsset = await AddressableLoader.LoadAsync<TMP_FontAsset>("DefaultFont.asset");

        SetupScene();
        SetupCamera();
        SetupUI();
        InitializeBattle();
        StartCurrentTurn();
    }

    private void Update()
    {
        if (_state != BattleState.PlayerTurn) return;
        if (Mouse.current.leftButton.wasPressedThisFrame)
            HandlePlayerClick();
    }

    // ==========================================================
    // シーン構築
    // ==========================================================

    /// <summary>
    /// 地面・障害物・ユニットをすべて手続き的に生成する
    /// </summary>
    private void SetupScene()
    {
        // 地面
        CreateCube("Ground", new Vector3(0, -0.05f, 0), new Vector3(14f, 0.1f, 14f), new Color(0.75f, 0.78f, 0.72f));

        // グリッド線代わりの枠（視覚的アクセント）
        CreateCube("Border_N", new Vector3(0, 0.05f, 7f), new Vector3(14f, 0.1f, 0.15f), new Color(0.4f, 0.4f, 0.4f));
        CreateCube("Border_S", new Vector3(0, 0.05f, -7f), new Vector3(14f, 0.1f, 0.15f), new Color(0.4f, 0.4f, 0.4f));
        CreateCube("Border_E", new Vector3(7f, 0.05f, 0), new Vector3(0.15f, 0.1f, 14f), new Color(0.4f, 0.4f, 0.4f));
        CreateCube("Border_W", new Vector3(-7f, 0.05f, 0), new Vector3(0.15f, 0.1f, 14f), new Color(0.4f, 0.4f, 0.4f));

        // 障害物（中央付近）
        CreateCube("Obstacle", new Vector3(0.5f, 1f, 0.5f), new Vector3(1.5f, 2f, 1.5f), new Color(0.35f, 0.35f, 0.35f));

        // フィールドデータ初期化
        _fieldData = new BattleFieldData();
        _fieldData.ObstaclePositions.Add(new Vector3(0.5f, 0, 0.5f));

        // 味方ユニット（青）
        CreateUnit("ally1", "Ally 1", Team.Ally,
            position: new Vector3(-3f, 1f, -3.5f),
            color: new Color(0.15f, 0.45f, 1f),
            maxHP: 30, armor: 15, attackPower: 8, attackRange: 20f);

        CreateUnit("ally2", "Ally 2", Team.Ally,
            position: new Vector3(0f, 1f, -3.5f),
            color: new Color(0.15f, 0.65f, 0.9f),
            maxHP: 30, armor: 15, attackPower: 8, attackRange: 20f);

        // 敵ユニット（赤）
        CreateUnit("enemy1", "Enemy", Team.Enemy,
            position: new Vector3(2f, 1f, 3.5f),
            color: new Color(1f, 0.18f, 0.18f),
            maxHP: 40, armor: 20, attackPower: 10, attackRange: 20f);
    }

    /// <summary>
    /// Addressablesでロードした_defaultMaterialのインスタンスを使ってキューブを生成する
    /// </summary>
    private GameObject CreateCube(string name, Vector3 position, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        var mat = new Material(_defaultMaterial);
        mat.color = color;
        go.GetComponent<Renderer>().material = mat;
        return go;
    }

    /// <summary>
    /// ユニットのデータオブジェクトとUnitViewを生成し、それぞれ登録する
    /// </summary>
    private void CreateUnit(string id, string displayName, Team team, Vector3 position, Color color,
        int maxHP, int armor, int attackPower, float attackRange)
    {
        var data = new MechData
        {
            UnitID = id,
            DisplayName = displayName,
            Type = UnitType.Mech,
            Team = team,
            Position = position,
            MaxHP = maxHP,
            CurrentHP = maxHP,
            Armor = armor,
            CurrentArmor = armor,
            AttackPower = attackPower,
            AttackRange = attackRange
        };
        _fieldData.Units.Add(data);

        var go = CreateCube(displayName, position, new Vector3(1f, 2f, 1f), color);
        var view = go.AddComponent<UnitView>();
        view.Initialize(id, color, maxHP, armor, _fontAsset);
        _unitViews[id] = view;
    }

    /// <summary>
    /// メインカメラをアイソメトリック視点に配置し、CameraControllerをアタッチする
    /// </summary>
    private void SetupCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            cam = camGO.AddComponent<Camera>();
        }
        cam.transform.position = new Vector3(0f, 13f, -8f);
        cam.transform.rotation = Quaternion.Euler(56f, 0f, 0f);
        cam.backgroundColor = new Color(0.08f, 0.08f, 0.12f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.gameObject.AddComponent<CameraController>();
    }

    /// <summary>
    /// ScreenSpaceOverlay CanvasとBattleUIManagerを初期化する
    /// </summary>
    private void SetupUI()
    {
        var canvasGO = new GameObject("BattleCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        _uiManager = new BattleUIManager();
        _uiManager.Initialize(canvas, _fontAsset);
    }

    // ==========================================================
    // バトル制御
    // ==========================================================

    /// <summary>
    /// バトルマネージャーと敵AIを初期化する
    /// </summary>
    private void InitializeBattle()
    {
        _battleManager = new BattleManager();
        _battleManager.Initialize(_fieldData);
        _enemyAI = new EnemyAIBrain();
    }

    /// <summary>
    /// 現在ターンのユニットに応じて状態・ハイライト・UIをすべて更新する
    /// </summary>
    private void StartCurrentTurn()
    {
        _battleManager.BeginUnitTurn();

        var current = _battleManager.GetCurrentUnit();
        bool isPlayerTurn = current.Team == Team.Ally;
        _state = isPlayerTurn ? BattleState.PlayerTurn : BattleState.EnemyTurn;

        // ハイライト更新
        foreach (var view in _unitViews.Values)
            view.SetHighlight(false);
        if (_unitViews.TryGetValue(current.UnitID, out var currentView))
            currentView.SetHighlight(true);

        // タイムライン更新
        var orderIDs = _battleManager.GetTurnOrderIDs();
        var orderedUnits = new System.Collections.Generic.List<UnitDataBase>();
        foreach (var id in orderIDs)
            orderedUnits.Add(_fieldData.GetUnit(id));
        _uiManager.UpdateTimeline(orderedUnits, current.UnitID);

        // 行動パネル更新
        _uiManager.UpdateActionPanel(current, isPlayerTurn);

        if (!isPlayerTurn)
            StartCoroutine(ExecuteEnemyTurn(current as MechData));
    }

    /// <summary>
    /// マウスクリックでレイキャストし、敵ユニットに当たった場合に攻撃を実行する
    /// </summary>
    private void HandlePlayerClick()
    {
        var screenPos = Mouse.current.position.ReadValue();
        var ray = Camera.main.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
        if (!Physics.Raycast(ray, out var hit)) return;

        var clickedView = hit.collider.GetComponent<UnitView>();
        if (clickedView == null) return;

        var clickedUnit = _fieldData.GetUnit(clickedView.UnitID);
        if (clickedUnit.Team != Team.Enemy || !clickedUnit.IsAlive) return;

        var current = _battleManager.GetCurrentUnit();
        StartCoroutine(ExecutePlayerAttack(current.UnitID, clickedUnit.UnitID));
    }

    /// <summary>
    /// プレイヤー操作による攻撃を実行するコルーチン
    /// </summary>
    private IEnumerator ExecutePlayerAttack(string attackerID, string targetID)
    {
        _state = BattleState.Animating;

        if (_unitViews.TryGetValue(attackerID, out var attackerView))
            yield return StartCoroutine(attackerView.PlayAttackEffect());

        _unitViews.TryGetValue(targetID, out var targetView);
        if (targetView != null)
            yield return StartCoroutine(targetView.PlayDamageEffect());

        var result = _battleManager.ExecuteAttack(attackerID, targetID);
        var target = _fieldData.GetUnit(targetID);
        targetView?.UpdateDisplay(target.CurrentHP, target.MaxHP, target.CurrentArmor, target.Armor);

        if (!target.IsAlive)
            targetView?.OnUnitDestroyed();

        var battleResult = _battleManager.CheckVictory();
        if (battleResult.HasValue)
        {
            EndBattle(battleResult.Value);
            yield break;
        }

        _battleManager.AdvanceTurn();
        StartCurrentTurn();
    }

    /// <summary>
    /// 敵AIによる攻撃を実行するコルーチン。1秒の待機後に行動する
    /// </summary>
    private IEnumerator ExecuteEnemyTurn(MechData enemy)
    {
        yield return new WaitForSeconds(1f);

        var aliveAllies = _fieldData.GetAliveUnits(Team.Ally);
        var target = _enemyAI.SelectTarget(enemy, aliveAllies);

        if (_unitViews.TryGetValue(enemy.UnitID, out var enemyView))
            yield return StartCoroutine(enemyView.PlayAttackEffect());

        _unitViews.TryGetValue(target.UnitID, out var targetView);
        if (targetView != null)
            yield return StartCoroutine(targetView.PlayDamageEffect());

        var result = _battleManager.ExecuteAttack(enemy.UnitID, target.UnitID);
        targetView?.UpdateDisplay(target.CurrentHP, target.MaxHP, target.CurrentArmor, target.Armor);

        if (!target.IsAlive)
            targetView?.OnUnitDestroyed();

        var battleResult = _battleManager.CheckVictory();
        if (battleResult.HasValue)
        {
            EndBattle(battleResult.Value);
            yield break;
        }

        _battleManager.AdvanceTurn();
        StartCurrentTurn();
    }

    /// <summary>
    /// バトルを終了し、全ハイライトをオフにして結果オーバーレイを表示する
    /// </summary>
    private void EndBattle(BattleResultType result)
    {
        _state = BattleState.BattleOver;
        foreach (var view in _unitViews.Values)
            view.SetHighlight(false);
        _uiManager.ShowResult(result);
    }
}

/// <summary>
/// バトルの現在状態を表す列挙型
/// </summary>
public enum BattleState
{
    /// <summary>プレイヤーの入力待ち状態</summary>
    PlayerTurn,
    /// <summary>攻撃エフェクト再生中。重複入力を防ぐ</summary>
    Animating,
    /// <summary>敵AIが処理中</summary>
    EnemyTurn,
    /// <summary>勝敗確定。入力を受け付けない</summary>
    BattleOver
}
