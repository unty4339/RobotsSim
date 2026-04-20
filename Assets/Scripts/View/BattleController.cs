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
    private readonly Dictionary<string, UnitLabelView> _unitLabelViews = new Dictionary<string, UnitLabelView>();
    private BattleUIManager _uiManager;
    private MovementRangeView _movementRangeView;
    private Canvas _battleCanvas;

    // --- アセット ---
    private Material _defaultMaterial;
    private TMP_FontAsset _fontAsset;

    // --- 状態 ---
    private BattleState _state = BattleState.PlayerTurn;
    private bool _isAttackMode = false;

    // 地面平面（毎フレームのレイキャスト用。Y=0の水平面）
    private static readonly Plane _groundPlane = new Plane(Vector3.up, Vector3.zero);

    /// <summary>
    /// Addressablesからマテリアルをロードしてシーンを構築する。
    /// ロードに失敗した場合はStandardシェーダーのフォールバックマテリアルを使用する
    /// </summary>
    private void Start()
    {
        _defaultMaterial = AddressableLoader.Load<Material>("DefaultMaterial.mat");
        _fontAsset = AddressableLoader.Load<TMP_FontAsset>("DefaultFont.asset");

        SetupScene();
        SetupCamera();
        SetupUI();
        SetupUnitLabels();
        InitializeBattle();

        var rangeGO = new GameObject("MovementRangeView");
        _movementRangeView = rangeGO.AddComponent<MovementRangeView>();

        StartCurrentTurn();
    }

    private void Update()
    {
        if (_state != BattleState.PlayerTurn) return;

        var current = _battleManager.GetCurrentUnit() as MechData;
        if (current == null) return;

        if (_isAttackMode)
        {
            _movementRangeView.HidePreview();
            if (Mouse.current.rightButton.wasPressedThisFrame)
                HandleAttackModeRightClick(current);
            return;
        }

        // 移動入力は未移動ユニットのみ受け付ける
        if (current.HasMoved) return;

        var (R, Smax, Smin) = MovementCalculator.ComputeLimits(current);
        var screenPos = Mouse.current.position.ReadValue();
        var ray = Camera.main.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));

        if (_groundPlane.Raycast(ray, out float enter))
        {
            Vector3 worldHit    = ray.GetPoint(enter);
            Vector2 targetLocal = WorldToUnitLocal(current, worldHit);

            var (kappa, s) = _movementRangeView.UpdatePreview(targetLocal, R, Smax, Smin);

            if (Mouse.current.rightButton.wasPressedThisFrame && s > 0f)
            {
                StartCoroutine(ExecutePlayerMove(current.UnitID, kappa, s));
            }
        }
        else
        {
            _movementRangeView.HidePreview();
        }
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
            AttackRange = attackRange,
            FacingAngle = (team == Team.Enemy) ? 180f : 0f
        };
        _fieldData.Units.Add(data);

        var go = CreateCube(displayName, position, new Vector3(1f, 2f, 1f), color);
        go.transform.rotation = Quaternion.Euler(0f, data.FacingAngle, 0f);
        var view = go.AddComponent<UnitView>();
        view.Initialize(id, color);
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
        // ボタン入力処理に必要なEventSystemを生成する（未存在の場合のみ）
        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        var canvasGO = new GameObject("BattleCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        _battleCanvas = canvas;
        _uiManager = new BattleUIManager();
        _uiManager.Initialize(canvas, _fontAsset);

        _uiManager.OnAttackButtonClicked = () =>
        {
            if (_state != BattleState.PlayerTurn) return;
            _isAttackMode = !_isAttackMode;
            _uiManager.SetAttackButtonActive(_isAttackMode);
            if (_isAttackMode)
            {
                _movementRangeView.HidePreview();
                _uiManager.SetHintText("敵を右クリックして攻撃");
            }
            else
            {
                var mech = _battleManager.GetCurrentUnit() as MechData;
                _uiManager.SetHintText(mech != null && !mech.HasMoved
                    ? "右クリック: 移動 / 攻撃ボタン: 攻撃モードへ"
                    : "攻撃ボタン: 攻撃モードへ");
            }
        };

        _uiManager.OnEndTurnButtonClicked = () =>
        {
            if (_state != BattleState.PlayerTurn) return;
            if (!_battleManager.CanEndTurn()) return;
            _isAttackMode = false;
            _uiManager.SetAttackButtonActive(false);
            _battleManager.AdvanceTurn();
            StartCurrentTurn();
        };
    }

    // ==========================================================
    // バトル制御
    // ==========================================================

    /// <summary>
    /// 各ユニットのスクリーン追従ラベルをCanvasに生成する
    /// </summary>
    private void SetupUnitLabels()
    {
        foreach (var kvp in _unitViews)
        {
            var unit = _fieldData.GetUnit(kvp.Key);
            Color teamColor = unit.Team == Team.Ally
                ? new Color(0.6f, 0.88f, 1f)
                : new Color(1f, 0.6f, 0.6f);

            var labelGO = new GameObject($"UnitLabel_{kvp.Key}");
            labelGO.AddComponent<RectTransform>();
            labelGO.transform.SetParent(_battleCanvas.transform, false);
            var label = labelGO.AddComponent<UnitLabelView>();
            label.Initialize(kvp.Value.transform, unit.DisplayName, teamColor,
                unit.MaxHP, unit.Armor, _fontAsset);
            _unitLabelViews[kvp.Key] = label;
        }
    }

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
        var orderedUnits = new List<UnitDataBase>();
        foreach (var id in orderIDs)
            orderedUnits.Add(_fieldData.GetUnit(id));
        _uiManager.UpdateTimeline(orderedUnits, current.UnitID);

        // 行動パネル更新
        _uiManager.UpdateActionPanel(current, isPlayerTurn);
        _isAttackMode = false;
        _uiManager.SetAttackButtonActive(false);

        // 移動範囲表示とヒントテキスト制御
        _movementRangeView.HideRange();
        if (isPlayerTurn && current is MechData playerMech)
        {
            var (R, Smax, Smin) = MovementCalculator.ComputeLimits(playerMech);
            _movementRangeView.ShowRange(playerMech.Position, playerMech.FacingAngle, R, Smax, Smin);
            _uiManager.SetHintText("右クリック: 移動 / 攻撃ボタン: 攻撃モードへ");
        }

        if (!isPlayerTurn)
            StartCoroutine(ExecuteEnemyTurn(current as MechData));
    }

    /// <summary>
    /// 攻撃モード中の右クリックで敵ユニットを狙い攻撃する
    /// </summary>
    private void HandleAttackModeRightClick(MechData attacker)
    {
        var screenPos = Mouse.current.position.ReadValue();
        var ray = Camera.main.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
        if (!Physics.Raycast(ray, out var hit)) return;

        var clickedView = hit.collider.GetComponent<UnitView>();
        if (clickedView == null) return;

        var clickedUnit = _fieldData.GetUnit(clickedView.UnitID);
        if (clickedUnit.Team != Team.Enemy || !clickedUnit.IsAlive) return;

        _isAttackMode = false;
        _uiManager.SetAttackButtonActive(false);
        StartCoroutine(ExecutePlayerAttack(attacker.UnitID, clickedUnit.UnitID));
    }

    /// <summary>
    /// プレイヤーの移動を実行するコルーチン。弧に沿ってアニメーションし、データを更新する
    /// </summary>
    private IEnumerator ExecutePlayerMove(string unitID, float kappa, float s)
    {
        _state = BattleState.Animating;
        _movementRangeView.HideRange();

        var unit = _fieldData.GetUnit(unitID) as MechData;
        if (unit == null) { _state = BattleState.PlayerTurn; yield break; }

        const float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float u = elapsed / duration;
            (Vector3 worldPos, float worldAngleDeg) = MovementCalculator.EvaluateWorldPosition(unit, kappa, s, u);
            if (_unitViews.TryGetValue(unitID, out var v))
            {
                v.transform.position = worldPos;
                v.transform.rotation = Quaternion.Euler(0f, worldAngleDeg, 0f);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        // u=1 の最終位置・向きを確定させる
        (Vector3 finalPos, float finalAngle) = MovementCalculator.EvaluateWorldPosition(unit, kappa, s, 1f);
        if (_unitViews.TryGetValue(unitID, out var finalView))
        {
            finalView.transform.position = finalPos;
            finalView.transform.rotation = Quaternion.Euler(0f, finalAngle, 0f);
        }

        // データ更新（慣性=今ターンの移動距離）
        _battleManager.ExecuteMove(unitID, finalPos, finalAngle, s);

        _uiManager.SetHintText("攻撃ボタン: 攻撃モードへ");

        _state = BattleState.PlayerTurn;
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
        if (_unitLabelViews.TryGetValue(targetID, out var targetLabel))
            targetLabel.UpdateDisplay(target.CurrentHP, target.MaxHP, target.CurrentArmor, target.Armor);

        if (!target.IsAlive)
        {
            targetView?.OnUnitDestroyed();
            if (_unitLabelViews.TryGetValue(targetID, out var deadLabel))
                deadLabel.gameObject.SetActive(false);
        }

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
        if (_unitLabelViews.TryGetValue(target.UnitID, out var targetLabel))
            targetLabel.UpdateDisplay(target.CurrentHP, target.MaxHP, target.CurrentArmor, target.Armor);

        if (!target.IsAlive)
        {
            targetView?.OnUnitDestroyed();
            if (_unitLabelViews.TryGetValue(target.UnitID, out var deadLabel))
                deadLabel.gameObject.SetActive(false);
        }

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
        _movementRangeView.HideRange();
        foreach (var view in _unitViews.Values)
            view.SetHighlight(false);
        _uiManager.ShowResult(result);
    }

    // ==========================================================
    // 移動ユーティリティ
    // ==========================================================

    /// <summary>
    /// ワールド座標をユニットの局所2D座標（仕様書座標系: X=右, Y=前方）に変換する
    /// </summary>
    private static Vector2 WorldToUnitLocal(MechData unit, Vector3 worldPos)
    {
        var local = Quaternion.Inverse(Quaternion.Euler(0f, unit.FacingAngle, 0f))
                    * (worldPos - unit.Position);
        return new Vector2(local.x, local.z);
    }
}

/// <summary>
/// バトルの現在状態を表す列挙型
/// </summary>
public enum BattleState
{
    /// <summary>プレイヤーの入力待ち状態</summary>
    PlayerTurn,
    /// <summary>攻撃・移動エフェクト再生中。重複入力を防ぐ</summary>
    Animating,
    /// <summary>敵AIが処理中</summary>
    EnemyTurn,
    /// <summary>勝敗確定。入力を受け付けない</summary>
    BattleOver
}
