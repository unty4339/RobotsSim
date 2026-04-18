# PilotSystem クラス設計

## 概要

パイロットのデータ管理・機体への割り当て・スキル有効化判定・台詞選択を担うシステム。
パイロットスキルはSkillSystemと共通のSkillEffect/ActivationTrigger構造を使用する。

---

## 列挙型

### `VoiceLineTrigger`
台詞が再生されるタイミング

| 値 | 説明 |
|----|------|
| OnBattleStart | バトル開始時 |
| OnTurnStart | 自分のターン開始時 |
| OnAttack | 攻撃実行時 |
| OnSkillUse | スキル使用時 |
| OnDamageReceived | ダメージを受けた時 |
| OnArmorBreak | 装甲が破壊された時 |
| OnCriticalHP | HPが残り少なくなった時 |
| OnEnemyDestroyed | 敵を撃破した時 |
| OnAllyDestroyed | 味方が撃破された時 |
| OnVictory | 勝利時 |
| OnDefeat | 敗北時 |

---

## `PilotData`（マスターデータ）

### 役割
パイロットの定義を保持するマスターデータクラス。変更されない読み取り専用データ。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| PilotID | `string` | パイロットを一意に識別するID |
| PilotName | `string` | 表示名 |
| PortraitAssetID | `string` | 立ち絵画像のAddressablesキー |
| Biography | `string` | プロフィール・説明文 |
| PilotSkills | `List<PilotSkillData>` | このパイロットが持つスキル一覧 |
| VoiceLines | `List<PilotVoiceLine>` | 台詞データ一覧 |

---

## `PilotSkillData`

### 役割
パイロット固有のスキル定義。
SkillDataと同一の構造を持つが、パイロット専用のクラスとして分離する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| SkillID | `string` | スキルを一意に識別するID |
| SkillName | `string` | 表示名 |
| SkillType | `SkillType` | スキルの発動方式 |
| ApCost | `int` | 使用時に消費するAP |
| CooldownRounds | `int` | 使用後のクールダウンラウンド数 |
| Effects | `List<SkillEffect>` | 発動時に適用するエフェクト一覧 |
| ActivationTriggers | `List<ActivationTrigger>` | Passive/Toggle専用の発動トリガー一覧 |

### 制約
- 機体スキルと同一のSkillIDを持つパイロットスキルは、搭乗中に無効化される
- APプールは機体スキルと共有する（UnitDataBase.SkillRuntimeState.CurrentAP）

---

## `PilotVoiceLine`（値オブジェクト）

### 役割
パイロットの台詞データ1件を表す。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| VoiceLineID | `string` | 台詞を一意に識別するID |
| Trigger | `VoiceLineTrigger` | 台詞が再生されるタイミング |
| Text | `string` | 表示テキスト |
| VoiceAssetID | `string?` | 音声ファイルのAddressablesキー。nullは音声なし（テキストのみ） |
| Weight | `float` | 同一トリガーに複数の台詞がある場合の出現重み（高いほど選ばれやすい） |

---

## `PilotManager`

### 役割
パイロットの割り当て・スキル有効化判定・台詞選択を一元管理するクラス。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| AllPilotData | `Dictionary<string, PilotData>` | 全パイロットマスターデータのID引きマップ |
| UnitPilotAssignments | `Dictionary<string, string>` | unitID → pilotIDの割り当てマップ |

### メソッド

#### `AssignPilot(string pilotID, string unitID) → bool`
パイロットを指定ユニットに割り当てる。
既に他のユニットに割り当てられているパイロットIDが指定された場合はfalseを返す。
成功した場合はUnitPilotAssignmentsを更新してtrueを返す。

#### `UnassignPilot(string unitID) → void`
指定ユニットへのパイロット割り当てを解除する。

#### `GetPilot(string unitID) → PilotData?`
指定ユニットに搭乗しているパイロットのPilotDataを返す。割り当てなしの場合はnull。

#### `GetActiveSkills(string unitID, List<string> mechSkillIDs) → List<PilotSkillData>`
搭乗中パイロットが有効なスキル一覧を返す。
機体スキルのSkillIDリスト（mechSkillIDs）と重複するSkillIDを持つパイロットスキルを除外する。
パイロットが割り当てられていない場合は空リストを返す。

#### `SelectVoiceLine(string unitID, VoiceLineTrigger trigger) → PilotVoiceLine?`
指定ユニットのパイロットから、指定トリガーに対応する台詞をWeight加重ランダムで1件選択して返す。
パイロット未割り当て、または対応する台詞がない場合はnullを返す。

#### `GetVoiceLinePriority(VoiceLineTrigger trigger) → int`
台詞の表示優先度を返す（複数のトリガーが同時に発火した場合の優先順位決定に使用）。
優先度: OnCriticalHP > OnArmorBreak > OnDamageReceived > OnEnemyDestroyed > OnAttack > OnSkillUse > OnTurnStart > その他
