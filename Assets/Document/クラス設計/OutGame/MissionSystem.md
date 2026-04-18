# MissionSystem クラス設計

## 概要

ワールドマップ上のミッション管理システム。
期限付きミッションの期限管理・新規補充・選択・完了報酬を担う。
ゲーム内時間はフェイズ単位で管理し、ミッション1回消化ごとに1フェイズ進む。

---

## `MissionData`（マスターデータ）

### 役割
ミッションの定義を保持するマスターデータクラス。変更されない読み取り専用データ。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| MissionID | `string` | ミッションを一意に識別するID |
| MissionName | `string` | 表示名 |
| MapID | `string` | 使用するマップのID |
| Duration | `int` | ワールドマップに出現してから消滅するまでのフェイズ数 |
| Difficulty | `int` | 難易度（表示・報酬計算に使用） |
| EnemyComposition | `List<EnemySpawnData>` | 出現する敵ユニットとスポーン地点の一覧 |
| VictoryCondition | `VictoryConditionType` | 勝利条件種別 |
| DefendRounds | `int?` | Defend勝利条件時の防衛ラウンド数。それ以外のVictoryConditionではnull |
| Rewards | `RewardData` | クリア時に得られる報酬 |
| IsFreeMission | `bool` | trueの場合は周回可能なフリーミッション |
| RequiredClearedMissionID | `string?` | 出現前提のクリア済みミッションID。nullは前提なし |

---

## `EnemySpawnData`（値オブジェクト）

### 役割
ミッション内で出現する敵ユニット1体のスポーン情報を表す。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| UnitDataID | `string` | スポーンする敵ユニットのマスターデータID |
| SpawnPointIndex | `int` | MapData.SpawnPointsEnemyのインデックス |

---

## `RewardData`（値オブジェクト）

### 役割
ミッションクリア時に得られる報酬を表す。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| Credits | `int` | 獲得するクレジット量 |
| EquipmentIDs | `List<string>` | 獲得する装備のマスターデータIDリスト |
| MechIDs | `List<string>` | 獲得する機体のマスターデータIDリスト |

---

## `ActiveMissionState`

### 役割
ワールドマップ上に現在出現しているミッションのランタイム状態を表す。
期限カウントダウンと完了フラグを管理する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| MissionID | `string` | 対応するMissionDataのID |
| CurrentTimer | `int` | 現在の残り期限フェイズ数 |
| IsCompleted | `bool` | このミッションがクリア済みかどうか |

### メソッド

#### `DecrementTimer() → bool`
CurrentTimerを1減算する。
0以下になった場合にtrueを返す（消滅すべき状態）。
すでに0の場合も同様にtrueを返す。

---

## `MissionManager`

### 役割
ワールドマップ上のミッション群を管理するクラス。
フェイズ進行・新規ミッション補充・選択・完了処理を担う。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| ActiveMissions | `List<ActiveMissionState>` | 現在ワールドマップに出現中のミッション一覧 |
| CurrentPhase | `int` | 現在のゲーム内フェイズ数 |
| AllMissionMasterData | `Dictionary<string, MissionData>` | 全ミッションマスターデータのID引きマップ |

### メソッド

#### `AdvancePhase(PlayerData playerData) → void`
フェイズを1進める。ミッション1回クリア後のワールドマップ復帰時に呼び出す。
1. 全ActiveMissionsのDecrementTimerを呼び出す
2. CurrentTimer == 0 になったActiveMissionState（IsCompleted == false のもの）をActiveから除去
3. CurrentPhaseをインクリメント
4. 新規ミッションをActiveに補充する（前提クリア条件を満たすものから追加）

#### `GetAvailableMissions() → List<ActiveMissionState>`
現在出現中（IsCompleted == false）のActiveMissionStateの一覧を返す。

#### `GetMissionData(string missionID) → MissionData`
指定IDのMissionDataを返す。存在しない場合は例外をスローする。

#### `SelectMission(string missionID) → MissionData`
指定ミッションを選択してブリーフィング画面へ渡すMissionDataを返す。

#### `CompleteMission(string missionID, BattleResultType result, PlayerData playerData) → RewardData?`
ミッション完了処理を行う。
- result == Victory の場合のみ、対応するActiveMissionStateのIsCompletedをtrueに設定する
- PlayerData.MarkMissionCleared を呼び出す
- Victoryの場合はMissionData.Rewardsを返す。Defeatの場合はnullを返す
