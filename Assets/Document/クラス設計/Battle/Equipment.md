# Equipment クラス設計

## 概要

武器・補助パーツ・アクセサリの基底クラスおよびサブクラス群。
装備はユニットのスロットに装着され、戦闘や能力値に影響を与える。

---

## 列挙型

### `EquipmentCategory`

| 値 | 説明 |
|----|------|
| Weapon | 武器（攻撃に使用） |
| Auxiliary | 補助パーツ（スロット装着型の強化パーツ） |
| Accessory | アクセサリ（アクセサリスロット装着型） |

### `WeaponType`

| 値 | 説明 |
|----|------|
| Ranged | 遠隔武器（弾薬・射程・命中率カーブあり） |
| Melee | 近接武器（突撃ボーナスあり） |

### `MomentumBonusType`
武器のMomentum連動ボーナス・ペナルティ種別

| 値 | 説明 |
|----|------|
| None | Momentum影響なし |
| RelativeSpeed | 実弾ボーナス（進行方向の敵へ相対速度でダメージ加算） |
| Charge | 突撃ボーナス（近接武器：現在Momentumをダメージに加算） |
| AccuracyPenalty | ブレペナルティ（狙撃武器：Momentum大 → 命中率低下） |

### `ProjectileType`
弾頭の飛翔挙動種別

| 値 | 説明 |
|----|------|
| HitScan | 即時ヒットスキャン（弾速無限・命中判定即時） |
| IndependentMissile | 操作可能ミサイル（MissileDataのユニットを生成し、プレイヤーが操作） |
| DumbRocket | 直進ロケット（ラウンド終了時に向き方向へ自動直進、衝突で爆発） |
| LockOn | ロックオン兵器（使用時にActiveLockOnAreaを生成、次ターン開始時に自動発射） |

---

## `Equipment`（抽象基底クラス）

### 役割
全装備種別に共通するデータを定義する抽象クラス。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| EquipmentID | `string` | 装備を一意に識別するマスターデータID |
| Name | `string` | 表示名 |
| Category | `EquipmentCategory` | 装備カテゴリ |
| Weight | `int` | 装備重量（ユニットの重量計算に使用） |

---

## `Weapon : Equipment`

### 役割
攻撃に使用する武器。AP消費・射角・射程・命中率カーブを持つ。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| WeaponType | `WeaponType` | 武器の種別（遠隔/近接） |
| Damage | `int` | 基本ダメージ値 |
| ApCost | `int` | 1回の攻撃に消費するAP |
| FiringArc | `float` | 射角（度）。射撃可能な円弧の幅 |
| Range | `float` | 有効射程距離 |
| MomentumBonusType | `MomentumBonusType` | Momentum連動ボーナス・ペナルティ種別 |
| ShotCount | `int` | 1回の攻撃で発射する弾数（遠隔武器） |
| AmmoCapacity | `int` | 最大弾薬数（-1=無制限） |
| CurrentAmmo | `int` | 現在の残弾数 |
| AccuracyCurve | `AnimationCurve` | 距離→命中率の変換カーブ（遠隔武器） |
| ProjectileType | `ProjectileType` | 弾頭の飛翔挙動種別 |
| SpawnUnitID | `string?` | IndependentMissile/DumbRocket時に生成するMissileDataのID |

### メソッド

#### `CanFire() → bool`
弾薬が残っているかどうかを返す（AmmoCapacity == -1 の場合は常にtrue）。

#### `ConsumeAmmo() → void`
ShotCount分の弾薬を消費する。

#### `Reload() → void`
CurrentAmmoをAmmoCapacityまで回復する。

---

## `AuxiliaryEquipment : Equipment`

### 役割
能力値強化やスキル付与を行う補助パーツ。ユニット固有スロット（背部など）に装着する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| StatModifiers | `Dictionary<string, float>` | 強化する能力値名とその加算値のマップ |
| GrantedSkills | `List<string>` | この装備を装着中に使用可能になるスキルID一覧 |

---

## `Accessory : Equipment`

### 役割
アクセサリスロットに装着する強化パーツ。複数装備が可能。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| StatModifiers | `Dictionary<string, float>` | 強化する能力値名とその加算値のマップ |
| GrantedSkills | `List<string>` | この装備を装着中に使用可能になるスキルID一覧 |

---

## `ActiveLockOnArea`（ランタイムデータ・値オブジェクト）

### 役割
LockOn武器を使用した際にBattleFieldに生成されるロックオン範囲の状態。
次ターン開始時にSkillManagerが自動発射処理を行い、その後削除される。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| OwnerUnitID | `string` | ロックオンを生成したユニットのID |
| WeaponEquipmentID | `string` | 使用した武器のEquipmentID |
| Position | `Vector2` | ロックオン範囲の基点位置 |
| Direction | `Vector2` | ロックオン範囲の向き（正規化ベクトル） |
| FiringArc | `float` | ロックオン有効角度（度） |
| Range | `float` | ロックオン有効射程 |

### 制約
- 次ターン開始時に範囲内の最近敵へ自動発射する
- 範囲内に敵が存在しない場合は不発（何も起きない）
- 発射後または不発後にBattleFieldから即座に削除する
