# SkillSystem クラス設計

## 概要

アクティブ・パッシブ・トグルの3種類のスキルを管理するシステム。
APの消費・回復・クールダウン管理とトリガー条件による自動発動を担う。

---

## 列挙型

### `SkillType`
スキルの発動方式

| 値 | 説明 |
|----|------|
| Active | 手動発動。APを消費して任意のタイミングで使用する |
| Passive | トリガー条件で自動発動。APを消費しない |
| Toggle | オン/オフを切り替える。オン中の条件発動時にAP/Momentumを消費する |

### `TargetType`
スキルの対象種別

| 値 | 説明 |
|----|------|
| Self | 自身のみ |
| SingleAlly | 味方1体 |
| SingleEnemy | 敵1体 |
| AreaAroundSelf | 自身を中心とした円形範囲 |
| AreaAtPoint | 指定座標を中心とした円形範囲 |
| Field | バトルフィールド全体 |

### `SkillEffectType`
スキル効果の種別

| 値 | 説明 |
|----|------|
| StatModify | 能力値の変更（バフ・デバフ） |
| MomentumModify | Momentumの変更（加算または固定値セット） |
| DirectDamage | 即時ダメージ |
| ArmorModify | 装甲値の変更 |
| ApplyStatus | 状態異常の付与 |
| FieldEffect | フィールド効果の生成 |
| ConsumeAP | APの消費 |
| ConsumeMomentum | Momentumの消費 |

### `TriggerType`
パッシブ・トグルスキルの発動タイミング

| 値 | 説明 |
|----|------|
| OnTurnStart | ユニットのターン開始時 |
| OnTurnEnd | ユニットのターン終了時 |
| OnRoundStart | ラウンド開始時 |
| OnDamageReceived | ダメージを受けた時 |
| OnArmorBreak | 装甲が0になった時 |
| OnDealtDamage | ダメージを与えた時 |
| OnCollision | 衝突した時 |
| OnMomentumThreshold | Momentumが閾値を超えた/下回った時 |
| OnEnemyDestroyed | 敵を撃破した時 |

### `ConditionType`
トリガー発動の条件比較方式

| 値 | 説明 |
|----|------|
| GreaterThan | ContextValueがConditionValueより大きい時 |
| LessThan | ContextValueがConditionValueより小さい時 |
| EqualTo | ContextValueがConditionValueと等しい時 |
| None | 条件なし（トリガー発火で必ず発動） |

---

## `SkillData`（マスターデータ）

### 役割
スキルの定義を保持するマスターデータクラス。変更されない読み取り専用データ。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| SkillID | `string` | スキルを一意に識別するID |
| SkillName | `string` | 表示名 |
| SkillType | `SkillType` | スキルの発動方式 |
| ApCost | `int` | 使用時に消費するAP。Passive/Toggleは0 |
| CooldownRounds | `int` | 使用後のクールダウンラウンド数（0=クールダウンなし） |
| MaxUsesPerBattle | `int` | バトル中の最大使用回数（-1=無制限） |
| TargetType | `TargetType` | 対象種別 |
| Range | `float` | ターゲット選択の有効射程 |
| Effects | `List<SkillEffect>` | 発動時に適用するエフェクト一覧 |
| ActivationTriggers | `List<ActivationTrigger>` | Passive/Toggle専用の発動トリガー一覧 |

---

## `SkillEffect`（値オブジェクト）

### 役割
スキル発動時に適用される単一の効果を表す。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| EffectType | `SkillEffectType` | 効果の種別 |
| Params | `Dictionary<string, float>` | 効果パラメータ。EffectTypeごとに使用するキーが異なる |

**Paramsのキー例:**
- `StatModify` : `"target"` (対象能力値名), `"add"` (加算値), `"multiply"` (乗算値)
- `MomentumModify` : `"add"` (加算値) または `"set"` (固定値)
- `DirectDamage` : `"damage"` (ダメージ値)
- `ArmorModify` : `"direction"` (ArmorDirection文字列), `"add"` (変化量)
- `ApplyStatus` : `"statusID"` (付与するStatusEffectID)
- `FieldEffect` : `"fieldEffectID"` (生成するFieldEffectID), `"radius"` (半径)
- `ConsumeAP` : `"amount"` (消費AP量)
- `ConsumeMomentum` : `"amount"` (消費Momentum量)

---

## `ActivationTrigger`（値オブジェクト）

### 役割
Passive/Toggleスキルの自動発動条件を表す。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| TriggerType | `TriggerType` | 発動タイミング |
| Condition | `ConditionType` | 発動条件の比較方式 |
| ConditionValue | `float` | 比較対象の閾値 |

---

## `SkillRuntimeState`

### 役割
ユニット1体ごとのスキル・APのランタイム状態を管理するクラス。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| CurrentAP | `int` | 現在のアクションポイント残量 |
| SkillCooldowns | `Dictionary<string, int>` | SkillID→残クールダウンラウンド数のマップ |
| SkillUseCounts | `Dictionary<string, int>` | SkillID→今バトルの使用回数のマップ |
| ActiveToggles | `HashSet<string>` | 現在オンになっているトグルスキルのSkillIDセット |

### メソッド

#### `CanUseSkill(SkillData skill) → bool`
スキルが使用可能かチェックする。
- `CurrentAP >= skill.ApCost`
- `SkillCooldowns[skill.SkillID] == 0`（未登録なら0扱い）
- `skill.MaxUsesPerBattle == -1 || SkillUseCounts[skill.SkillID] < skill.MaxUsesPerBattle`

#### `ConsumeAP(int amount) → void`
CurrentAPをamount分減算する。

#### `RecoverAP(int maxAP) → void`
CurrentAPをmaxAPまで全回復する。ターン開始時に呼び出す。

#### `DecrementCooldowns() → void`
SkillCooldownsの全エントリを1デクリメントし、0未満にはしない。ターン終了時に呼び出す。

#### `RecordSkillUse(string skillID, int cooldownRounds) → void`
スキル使用後にSkillUseCountsをインクリメントし、SkillCooldownsにcooldownRoundsをセットする。

---

## `SkillManager`

### 役割
スキルの発動判定・効果適用・トリガー評価を一元管理するクラス。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| MasterSkillData | `Dictionary<string, SkillData>` | 全スキルマスターデータのID引きマップ |

### メソッド

#### `TryActivateSkill(string skillID, UnitDataBase user, BattleField field) → bool`
アクティブスキルの発動を試みる。
`SkillRuntimeState.CanUseSkill` が falseの場合はfalseを返す。
成功した場合はEffectsを適用し、APを消費・使用記録・クールダウンをセットしてtrueを返す。

#### `EvaluateTriggers(TriggerType trigger, UnitDataBase unit, BattleField field, float contextValue) → void`
指定トリガーに一致するPassive/Toggleスキルを評価し、条件を満たすスキルを発動する。
対象はユニットが保持する全スキル（機体スキル＋パイロットスキル）を対象とする。

#### `ApplySkillEffect(SkillEffect effect, UnitDataBase user, IEnumerable<UnitDataBase> targets, BattleField field) → void`
単一のSkillEffectを対象に適用する。EffectTypeごとに処理を分岐する。

#### `ProcessLockOnAreas(BattleField field) → void`
ターン開始時にActiveLockOnAreasを評価し、範囲内の最近敵へ自動発射する。
発射後（または不発後）にそのActiveLockOnAreaをフィールドから削除する。

#### `GetAllActiveSkills(UnitDataBase unit, List<string> pilotSkillIDs) → IEnumerable<SkillData>`
ユニットが現在使用可能な全スキル（機体スキル＋パイロットスキル）を返す。
同一SkillIDが両方に存在する場合、パイロットスキルは除外する。
