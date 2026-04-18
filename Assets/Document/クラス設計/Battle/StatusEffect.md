# StatusEffect クラス設計

## 概要

ユニットへの状態異常とバトルフィールド上のフィールド効果を管理するシステム。
マスターデータ・ランタイムデータ・マネージャの3層で構成する。

---

## 列挙型

### `StatusEffectType`
状態異常の種別

| 値 | 説明 |
|----|------|
| StatChange | 能力値の変化（バフ・デバフ）。ターン開始時に適用・解除時に逆算して除去する |
| DamageOverTime | 継続ダメージ。ユニット手番開始時にダメージを与える |
| SmokeScreen | 視線を遮断するフィールド効果（フィールド効果として使用） |
| MoveLock | 移動を封じる。移動コマンドを無効にする |

---

## `StatusEffectData`（マスターデータ）

### 役割
状態異常の定義を保持するマスターデータクラス。変更されない読み取り専用データ。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| StatusEffectID | `string` | 状態異常を一意に識別するID |
| DisplayName | `string` | 表示名 |
| StatusType | `StatusEffectType` | 状態異常の種別 |
| DefaultDuration | `int` | デフォルトの持続ラウンド数（-1=永続） |
| Params | `Dictionary<string, float>` | 効果パラメータ。StatusTypeごとに使用するキーが異なる |

**Paramsのキー例:**
- `StatChange` : `"statTarget"` (対象能力値名), `"addValue"` (加算値), `"multiplyValue"` (乗算値)
- `DamageOverTime` : `"damagePerTick"` (1ターンあたりのダメージ), `"ignoreArmor"` (1.0=装甲無視)
- `SmokeScreen` : `"radius"` (遮断半径)

---

## `ActiveStatusEffect`（ランタイムデータ）

### 役割
ユニットに付与されている状態異常の現在状態を保持する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| StatusEffectID | `string` | 対応するStatusEffectDataのID |
| RemainingDuration | `int` | 残り持続ラウンド数（-1=永続） |
| OverrideParams | `Dictionary<string, float>?` | パラメータ上書き値。nullの場合はマスターデータのParamsを使用 |

### 重複付与ルール
同一StatusEffectIDが既に付与されている場合:
- `RemainingDuration = Max(既存.RemainingDuration, 新規.DefaultDuration)`
- `OverrideParams` は新規値で上書き

---

## `FieldEffectData : StatusEffectData`

### 役割
バトルフィールド上に配置されるエリア効果のマスターデータ。
StatusEffectDataを継承し、フィールド効果専用のパラメータ（radius等）をParamsに格納する。

---

## `ActiveFieldEffect`（ランタイムデータ）

### 役割
バトルフィールド上に存在するフィールド効果の現在状態を保持する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| StatusEffectID | `string` | 対応するFieldEffectDataのID |
| Position | `Vector2` | フィールド上の配置座標 |
| RemainingDuration | `int` | 残り持続ラウンド数（-1=永続） |
| OverrideParams | `Dictionary<string, float>?` | パラメータ上書き値。nullの場合はマスターデータのParamsを使用 |

---

## `StatusEffectManager`

### 役割
状態異常・フィールド効果の付与・除去・ターン処理・効果適用を一元管理するクラス。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| MasterStatusEffects | `Dictionary<string, StatusEffectData>` | 全状態異常マスターデータのID引きマップ |

### メソッド

#### `ApplyStatusEffect(UnitDataBase target, string statusID, Dictionary<string, float>? overrideParams) → void`
対象ユニットに状態異常を付与する。
重複付与ルール（Duration=Max、Params=上書き）を適用する。

#### `RemoveStatusEffect(UnitDataBase target, string statusID) → void`
対象ユニットから指定の状態異常を除去する。
StatChange型の場合は `ApplyStatChange(target, data, apply: false)` で能力値を元に戻す。

#### `ProcessUnitTurnStart(UnitDataBase unit) → void`
ユニットのターン開始時に以下を順に処理する:
1. DamageOverTime型の状態異常ごとにダメージ処理（装甲無視フラグに従う）
2. 全ActiveStatusEffectsのRemainingDurationを-1（-1=永続はスキップ）
3. RemainingDuration == 0 になった状態異常を `RemoveStatusEffect` で除去

#### `ProcessRoundEnd(BattleField field) → void`
ラウンド終了時にBattleField上の全ActiveFieldEffectsを処理する:
1. 全ActiveFieldEffectsのRemainingDurationを-1（-1=永続はスキップ）
2. RemainingDuration == 0 になったActiveFieldEffectをフィールドから削除

#### `ApplyStatChange(UnitDataBase target, StatusEffectData data, bool apply) → void`
StatChange型の状態異常による能力値変化を適用または除去する。

**適用時（apply = true）:**
`CurrentStatValue = (CurrentStatValue + addValue) * multiplyValue`

**除去時（apply = false）:**
`CurrentStatValue = (CurrentStatValue / multiplyValue) - addValue`

#### `IsUnitInFieldEffect(UnitDataBase unit, string fieldEffectID, BattleField field) → bool`
指定ユニットが指定種別のActiveFieldEffect範囲内にいるかどうかを返す。
SmokeScreen範囲内の射線遮断判定などに使用する。
