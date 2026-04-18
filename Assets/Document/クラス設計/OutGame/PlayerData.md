# PlayerData クラス設計

## 概要

プレイヤーの所持リソース・インベントリ・ガレージ編成を管理するクラス群。
セーブデータへのシリアライズ対象であり、バトル外の全ゲーム進行に関わる状態を保持する。

---

## `PlayerData`

### 役割
プレイヤーの進行状態とリソースを保持するクラス。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| Credits | `int` | 現在の所持クレジット（ゲーム内通貨） |
| ClearedMissionIDs | `List<string>` | クリア済みミッションIDの一覧（重複なし） |
| TotalPlayTimeSeconds | `float` | 累計プレイ時間（秒） |
| Inventory | `Inventory` | 所持機体・装備の管理オブジェクト |
| DeploymentOrder | `List<string>` | 出撃編成の機体InstanceIDリスト（ActionQueue構築の順序） |

### メソッド

#### `AddCredits(int amount) → void`
Creditsにamountを加算する。

#### `SpendCredits(int amount) → bool`
残高が足りている場合のみCreditsからamountを減算してtrueを返す。
残高不足の場合は何もせずfalseを返す。

#### `MarkMissionCleared(string missionID) → void`
ClearedMissionIDsにmissionIDを追加する。既に含まれている場合は何もしない。

#### `IsMissionCleared(string missionID) → bool`
指定ミッションがクリア済みかどうかを返す。

---

## `Inventory`

### 役割
プレイヤーが所持する機体・装備の一覧を管理するクラス。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| OwnedMechs | `List<OwnedItem>` | 所持機体のインスタンス一覧 |
| OwnedEquipments | `List<OwnedItem>` | 所持装備のインスタンス一覧 |

### メソッド

#### `AddItem(OwnedItem item) → void`
機体または装備をインベントリに追加する（OwnedItem.DataIDのマスター種別で振り分ける）。

#### `RemoveItem(string instanceID) → bool`
指定InstanceIDのアイテムを削除してtrueを返す。存在しない場合はfalseを返す。

#### `GetMech(string instanceID) → OwnedItem?`
指定InstanceIDの機体OwnedItemを返す。存在しない場合はnull。

#### `GetEquipment(string instanceID) → OwnedItem?`
指定InstanceIDの装備OwnedItemを返す。存在しない場合はnull。

#### `GetAllUnequippedMechs() → List<OwnedItem>`
IsEquipped == false の機体一覧を返す。

#### `GetAllUnequippedEquipments() → List<OwnedItem>`
IsEquipped == false の装備一覧を返す。

---

## `OwnedItem`（値オブジェクト）

### 役割
所持するアイテム1個のインスタンスを表す。
同一DataIDの機体・装備でも複数所持できるよう、InstanceIDで個体を区別する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| InstanceID | `string` | このアイテムインスタンスを一意に識別するUUID |
| DataID | `string` | 対応するマスターデータのID（UnitDataBaseまたはEquipmentのID） |
| IsEquipped | `bool` | 現在いずれかのMechSetupスロットに装着されているかどうか |

---

## `MechSetup`

### 役割
1機の機体に対するガレージ編成データ。
どの装備をどのスロットに装着し、どのパイロットを搭乗させるかを定義する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| MechInstanceID | `string` | 編成対象の機体OwnedItemのInstanceID |
| LeftArmEquipmentID | `string?` | 左腕スロットに装着する装備のInstanceID。nullは未装備 |
| RightArmEquipmentID | `string?` | 右腕スロットに装着する装備のInstanceID。nullは未装備 |
| BackEquipmentID | `string?` | 背部スロットに装着する装備のInstanceID。nullは未装備 |
| AccessoryIDs | `List<string>` | アクセサリスロットに装着する装備のInstanceIDリスト |
| AssignedPilotID | `string?` | 搭乗させるパイロットのPilotID。nullはパイロットなし |

### 制約
- 同一装備InstanceIDを複数スロットに同時装着することはできない
- AccessoryIDsの要素数はユニットの `MaxAccessorySlots` を超えてはならない
- AssignedPilotIDは編成中の他機体に割り当てられていないパイロットのIDでなければならない
