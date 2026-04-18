# Unit クラス設計

## 概要

全ユニット種別（ロボット・車両・固定砲台・ヘリコプター・ミサイル）の基底クラスおよびサブクラス群。
モデルデータのみを保持し、MonoBehaviourには依存しない純粋C#クラスとして設計する。

---

## 列挙型

### `UnitType`
ユニットの種別を表す

| 値 | 説明 |
|----|------|
| Mech | ロボット（曲線移動・Momentumあり） |
| Vehicle | 車両（道路移動・Momentumあり） |
| Turret | 固定砲台（移動不可・360度旋回） |
| Helicopter | ヘリコプター（全方位直線移動・Momentumなし） |
| Missile | ミサイル（プレイヤーまたは自律制御・全装甲0） |

### `ArmorDirection`
装甲の方向を表す

| 値 | 説明 |
|----|------|
| Front | 前面装甲 |
| Rear | 背面装甲 |
| Left | 左側面装甲 |
| Right | 右側面装甲 |

---

## `UnitDataBase`（抽象基底クラス）

### 役割
全ユニット種別に共通するデータとふるまいを定義する抽象クラス。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| UnitID | `string` | ユニットを一意に識別するID |
| UnitName | `string` | 表示名 |
| UnitType | `UnitType` | ユニット種別 |
| BaseHP | `int` | 最大HP（初期値） |
| CurrentHP | `int` | 現在HP |
| ArmorFront | `int` | 前面装甲の現在値 |
| ArmorRear | `int` | 背面装甲の現在値 |
| ArmorLeft | `int` | 左側面装甲の現在値 |
| ArmorRight | `int` | 右側面装甲の現在値 |
| Position | `Vector2` | バトルフィールド上の現在位置 |
| Direction | `Vector2` | 機体の向き（正規化ベクトル） |
| PilotID | `string?` | 搭乗中のパイロットID。nullは無人 |
| MaxAccessorySlots | `int` | 装備可能なアクセサリの最大数 |
| AccessorySlots | `List<Accessory>` | 装備中のアクセサリ一覧 |
| ActiveStatusEffects | `List<ActiveStatusEffect>` | 現在付与されている状態異常の一覧 |
| SkillRuntimeState | `SkillRuntimeState` | スキル・APのランタイム状態 |

### メソッド

#### `GetArmorValue(ArmorDirection direction) → int`
指定した方向の装甲値を返す。

#### `TakeDamage(int damage, ArmorDirection hitDirection) → void`
指定方向の装甲→HPの順にダメージを適用する。
装甲が0の場合は残りダメージが全てHPに入る。

#### `IsDestroyed() → bool`
CurrentHPが0以下の場合にtrueを返す。

---

## `MechData : UnitDataBase`

### 役割
ロボット種別ユニットのデータクラス。曲線移動・Momentumシステムを持つ。

### 追加フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| WeightCapacity | `int` | 装備重量の上限 |
| BaseSpeed | `float` | 重量ペナルティ適用前の基礎速度 |
| BaseMaxMomentum | `float` | 重量ペナルティ適用前の最大Momentum |
| BaseTurnRate | `float` | 重量ペナルティ適用前の旋回力 |
| CurrentMomentum | `float` | 現在のMomentum値 |
| LeftArmSlot | `Weapon?` | 左腕スロットの装備武器 |
| RightArmSlot | `Weapon?` | 右腕スロットの装備武器 |
| BackSlot | `Equipment?` | 背部スロットの装備（武器または補助パーツ） |

### メソッド

#### `GetTotalWeight() → int`
全装備（左腕・右腕・背部・アクセサリ）の重量合計を返す。

#### `GetOverWeight() → int`
`Max(0, GetTotalWeight() - WeightCapacity)` を返す。

---

## `VehicleData : UnitDataBase`

### 役割
車両種別ユニットのデータクラス。道路ネットワーク上の交差点間のみを移動できる。

### 追加フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| WeightCapacity | `int` | 装備重量の上限 |
| BaseSpeed | `float` | 重量ペナルティ適用前の基礎速度 |
| BaseMaxMomentum | `float` | 重量ペナルティ適用前の最大Momentum |
| CurrentMomentum | `float` | 現在のMomentum値 |
| MainWeaponSlot | `Weapon?` | 主砲スロットの装備武器 |
| CurrentRoadNodeID | `string` | 現在いる道路ノードのID |

### 制約
- `BaseTurnRate`は持たない（道路形状に完全依存するため）
- 交差点（RoadNode）でのみ曲がれる

### メソッド

#### `GetTotalWeight() → int`
全装備の重量合計を返す。

---

## `TurretData : UnitDataBase`

### 役割
固定砲台種別ユニットのデータクラス。移動不可・その場で360度旋回・高火力重装甲。

### 追加フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| TurretSlot | `Weapon?` | 砲台スロットの装備武器 |

### 制約
- 移動不可（Positionは変更されない）
- Momentumを持たない（CurrentMomentum = 0固定）
- その場で360度旋回可能（Directionのみ変更可能）
- 重量ペナルティなし

---

## `HelicopterData : UnitDataBase`

### 役割
ヘリコプター種別ユニットのデータクラス。全方位への直線移動が可能で、移動後に任意の向きへ変更できる。

### 追加フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| WeightCapacity | `int` | 装備重量の上限 |
| WeightPenaltyMultiplier | `float` | 重量ペナルティを強く受ける係数（1.0より大きい値） |
| BaseSpeed | `float` | 重量ペナルティ適用前の基礎速度 |
| PylonLeftSlot | `Weapon?` | 左ハードポイントの装備武器 |
| PylonRightSlot | `Weapon?` | 右ハードポイントの装備武器 |

### 制約
- Momentumを持たない
- 移動後に任意の向きへ変更可能（移動方向とDirectionは無関係）
- HPと装甲が極端に低い設定となる

---

## `MissileData : UnitDataBase`

### 役割
操作可能ミサイルまたは自律ロケットのデータクラス。敵・障害物接触で爆発する。

### 追加フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| BaseSpeed | `float` | 基礎速度 |
| BaseMaxMomentum | `float` | 最大Momentum |
| BaseTurnRate | `float` | 旋回力（DumbRocketは0） |
| CurrentMomentum | `float` | 現在のMomentum値 |
| ExplosionRadius | `float` | 爆発の影響半径 |
| ExplosionDamage | `int` | 爆発ダメージ |

### 制約
- 全装甲値は0（ArmorFront/Rear/Left/Right = 0）
- UnitDataBaseを継承するが戦闘ユニットとは別扱いでActionQueueに挿入される
