# MapData クラス設計

## 概要

バトルフィールドのマップ構造を表すデータクラス群。
平面座標系で管理し、障害物・スポーン地点・車両用道路ネットワークを含む。

---

## 列挙型

### `DestroyTrigger`
障害物破壊時に発火するイベント種別

| 値 | 説明 |
|----|------|
| None | 特別な処理なし。ただコライダーが消滅して射線が開通する |
| Explosion | 指定半径内の全ユニット・隣接障害物にダメージ。連鎖爆発が発生する可能性あり |
| MissionObjective | ミッション勝利判定を発火する（破壊目標ミッション） |
| MissionFailure | ゲームオーバー判定を発火する（防衛対象が破壊された等） |

---

## `MapData`

### 役割
1つのバトルマップの全データを保持するクラス。
スポーン地点・障害物・道路ネットワーク（車両マップのみ）を管理する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| MapID | `string` | マップを一意に識別するID |
| MapName | `string` | 表示名 |
| Bounds | `Rect` | マップの有効範囲（ユニット移動可能領域） |
| SpawnPointsAlly | `List<Vector2>` | 味方のスポーン座標一覧（インデックスで参照） |
| SpawnPointsEnemy | `List<Vector2>` | 敵のスポーン座標一覧（インデックスで参照） |
| Obstacles | `List<ObstacleData>` | マップ上の全障害物データ一覧 |
| RoadNetwork | `RoadNetwork?` | 車両が移動可能な道路ネットワーク。車両専用マップのみ設定、それ以外はnull |

---

## `ObstacleData`

### 役割
マップ上の障害物1つを表すデータクラス。
破壊可能・不破壊の両方を扱い、破壊時に特定のイベントを発火できる。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| ObstacleID | `string` | 障害物を一意に識別するID |
| PrefabID | `string` | 表示に使用するプレハブのAddressablesキー |
| Position | `Vector2` | バトルフィールド上の座標 |
| IsIndestructible | `bool` | trueの場合は破壊不可（ダメージを受けない） |
| MaxHP | `int` | 最大HP（IsIndestructible == true の場合は参照されない） |
| CurrentHP | `int` | 現在HP |
| OnDestroyTrigger | `DestroyTrigger` | 破壊時に発火するイベント種別 |

### メソッド

#### `TakeDamage(int damage) → bool`
ダメージを適用し、破壊された場合にtrueを返す。
IsIndestructible == true の場合は何もせずfalseを返す。

#### `IsDestroyed() → bool`
CurrentHPが0以下の場合にtrueを返す。

---

## `RoadNetwork`

### 役割
車両が移動可能な道路ネットワークを表す。
ノード間の接続グラフとして道路構造を定義し、A*による経路探索を提供する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| Nodes | `List<RoadNode>` | 全道路ノード一覧 |

### メソッド

#### `GetNode(string nodeID) → RoadNode`
指定IDのRoadNodeを返す。存在しない場合は例外をスローする。

#### `FindPath(string fromNodeID, string toNodeID) → List<string>`
A*アルゴリズムで出発ノードから目的ノードへの最短経路を探索する。
結果は経路上のNodeIDリスト（出発ノードIDから目的ノードIDまでの順序）を返す。
経路が存在しない場合は空リストを返す。

---

## `RoadNode`

### 役割
道路ネットワーク上の交差点または端点を表すノード。
車両はノード間の直線セグメントのみを移動し、ノードでのみ曲がれる。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| NodeID | `string` | ノードを一意に識別するID |
| Position | `Vector2` | バトルフィールド上の座標 |
| ConnectedNodeIDs | `List<string>` | 隣接する（直接移動可能な）ノードのIDリスト |

### 制約
- 車両の `Direction` はノード間セグメントの接線方向に自動決定される（プレイヤーが直接操作しない）
- AI経路探索はこのグラフに対してA*アルゴリズムを使用する（`RoadNetwork.FindPath` に委譲）
