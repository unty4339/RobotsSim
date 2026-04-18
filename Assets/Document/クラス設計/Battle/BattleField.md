# BattleField クラス設計

## 概要

バトル中のフィールド状態管理・ターン進行・勝敗判定を担うクラス群。
`BattleField` がデータ、`ActionQueue` がターン順序、`BattleManager` が進行制御を担う。

---

## 列挙型

### `BattleResultType`

| 値 | 説明 |
|----|------|
| Victory | 勝利 |
| Defeat | 敗北 |

### `VictoryConditionType`
ミッションの勝利条件種別

| 値 | 説明 |
|----|------|
| Annihilation | 敵全滅 |
| Defend | 指定ラウンド数の防衛 |
| DestroyObjective | 指定目標オブジェクトの破壊 |

---

## `BattleField`

### 役割
バトル中のフィールド全体の状態を保持するデータコンテナ。
ユニット・フィールド効果・ロックオンエリアを管理する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| MapData | `MapData` | 使用中のマップデータ |
| AllyUnits | `List<UnitDataBase>` | 味方ユニット一覧 |
| EnemyUnits | `List<UnitDataBase>` | 敵ユニット一覧 |
| ActiveFieldEffects | `List<ActiveFieldEffect>` | バトルフィールド上で有効なフィールド効果一覧 |
| ActiveLockOnAreas | `List<ActiveLockOnArea>` | 未発射のロックオンエリア一覧 |
| IsBattleOver | `bool` | 勝敗が確定したかどうかのフラグ |
| BattleResult | `BattleResultType?` | 確定した勝敗。未確定時はnull |
| CurrentRound | `int` | 現在のラウンド数（1始まり） |
| VictoryCondition | `VictoryConditionType` | このバトルの勝利条件 |
| DefendTargetRounds | `int` | Defend勝利条件時の防衛目標ラウンド数 |

### メソッド

#### `GetAllUnits() → IEnumerable<UnitDataBase>`
味方・敵を結合した全ユニットを返す。

#### `GetUnit(string unitID) → UnitDataBase`
指定IDのユニットを返す。存在しない場合は例外をスローする。

#### `AddFieldEffect(ActiveFieldEffect effect) → void`
フィールド効果を追加する。

#### `RemoveUnit(string unitID) → void`
指定IDのユニットをAllyUnitsまたはEnemyUnitsから削除する。

#### `CheckVictoryCondition() → BattleResultType?`
現在の状態に基づいて勝敗を判定する。
- Annihilation: EnemyUnits空→Victory、AllyUnits空→Defeat
- Defend: CurrentRound >= DefendTargetRounds かつ AllyUnits非空→Victory、AllyUnits空→Defeat
- DestroyObjective: MissionObjectiveトリガー発火→Victory、MissionFailureトリガー発火→Defeat
勝敗が確定した場合、IsBattleOverをtrueに設定してBattleResultを更新し、その値を返す。未確定時はnullを返す。

---

## `ActionQueue`

### 役割
ユニットの行動順序を管理するキュー。
味方を固定順（編成順）に並べ、敵を均等にインターリーブ配置する。
遅延スキルなどによる動的挿入もサポートする。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| Queue | `List<string>` | 行動順のunitIDリスト |
| CurrentIndex | `int` | 現在処理中のインデックス |

### メソッド

#### `BuildQueue(List<UnitDataBase> allies, List<UnitDataBase> enemies) → void`
ラウンド開始時にキューを構築する。
味方を編成順に並べ、敵をその間に均等に割り込む形でキューを組み立てる。

#### `InsertAt(string unitID, int index) → void`
指定インデックスにunitIDを挿入する。
遅延スキルや特殊イベントによる動的なキュー変更に使用する。

#### `Advance() → string`
CurrentIndexを進め、次に行動するユニットのunitIDを返す。
キューの末尾を超えた場合はラウンド終了を意味する。

#### `PeekNext() → string`
CurrentIndexを進めずに、次のunitIDを返す。

#### `Remove(string unitID) → void`
ユニット撃破時に、そのunitIDをキューから全て削除する。

#### `IsEmpty() → bool`
処理すべきユニットが残っていない（ラウンド終了）場合にtrueを返す。

---

## `BattleManager`

### 役割
バトル全体の進行を制御するコントローラー。
ラウンド開始・ユニットフェイズ進行・ラウンド終了・勝敗チェックの順序を管理する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| Field | `BattleField` | 管理対象のバトルフィールド |
| Queue | `ActionQueue` | 行動順序キュー |
| StatusEffectManager | `StatusEffectManager` | 状態異常の処理委譲先 |
| SkillManager | `SkillManager` | スキルのトリガー評価委譲先 |

### メソッド

#### `StartBattle(BattleField field) → void`
バトルを開始する。
ActionQueueを構築し、最初のラウンドを開始する。

#### `ProcessUnitTurn(string unitID) → void`
指定ユニットのターンを処理する。
- ターン開始時: StatusEffectManager.ProcessUnitTurnStart・SkillManager.EvaluateTriggers(OnTurnStart)を呼び出す
- 行動（移動・攻撃・スキル使用）をUIまたはAIから受け取り適用する
- ターン終了時: SkillManager.EvaluateTriggers(OnTurnEnd)を呼び出す
- 勝敗チェックを行い、確定していればバトルを終了する

#### `EndRound() → void`
ラウンド終了フェイズを処理する。
- StatusEffectManager.ProcessRoundEnd でフィールド効果をデクリメント
- SkillManager.EvaluateTriggers(OnRoundStart) で次ラウンド開始トリガーを評価
- CurrentRoundをインクリメント
- 防衛勝利条件チェックを行う
- 次ラウンドのActionQueueを再構築する

#### `HandleUnitDestroyed(string unitID) → void`
ユニット撃破時の処理。
ActionQueueからunitIDを削除し、BattleField.RemoveUnit後にCheckVictoryConditionを呼び出す。

#### `HandleObstacleDestroyed(string obstacleID) → void`
障害物破壊時の処理。
ObstacleData.OnDestroyTriggerに応じてMissionObjective/MissionFailureの勝敗判定を発火する。
Explosion指定の場合は爆発範囲内のユニット・隣接障害物にダメージを与える。
