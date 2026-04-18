# EnemyAI クラス設計

## 概要

Utility AI（効用ベースAI）によって敵ユニットの行動を決定するシステム。
ターゲット評価 → 行動候補生成 → スコアリング → 最高スコア行動の選択、という4段階のパイプラインで動作する。

---

## 列挙型

### `AIPersonality`
AIの行動傾向。スコアリングの重み付けを変化させて実現する。

| 値 | 説明 |
|----|------|
| Attacker | 与ダメージを最重視する攻撃的な行動傾向 |
| Defender | 被ダメージリスクを最重視する防御的な行動傾向 |
| Sniper | 最大射程・低Momentumを優先する狙撃重視の行動傾向 |
| Berserker | 守りを度外視して直線突撃・近接攻撃を優先する行動傾向 |

---

## `AIWeights`（値オブジェクト）

### 役割
Scorerが使用するスコアリングの重み係数セット。AIPersonalityごとに異なる値を持つ。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| DamageWeight | `float` | 期待与ダメージへの重み |
| DefenseWeight | `float` | 被ダメージリスク回避への重み |
| CoverWeight | `float` | 射線確保・遮断への重み |
| MomentumWeight | `float` | 適切なMomentum管理への重み |

---

## `AIAction`（値オブジェクト）

### 役割
AIが選択した1ターン分の行動内容を表す不変の値オブジェクト。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| MoveTarget | `Vector2?` | 移動先座標。nullは移動なし |
| FaceDirection | `Vector2?` | 移動後の向き。nullはデフォルト（移動方向） |
| SkillID | `string?` | 使用するスキルのID。nullはスキルなし |
| AttackTargetID | `string?` | 攻撃対象ユニットのID。nullは攻撃なし |

---

## `TargetScore`（値オブジェクト）

### 役割
ターゲット評価の結果を表す。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| TargetUnitID | `string` | 評価対象ユニットのID |
| ThreatScore | `float` | 脅威度スコア（高いほど優先してターゲットにする） |

---

## `TargetEvaluator`（静的クラス）

### 役割
敵ユニット一覧を評価して優先ターゲットリストを生成する。

### メソッド

#### `Evaluate(UnitDataBase self, IEnumerable<UnitDataBase> enemies) → List<TargetScore>`
各敵ユニットの脅威度を評価してスコア降順のリストを返す。
評価軸: 現在HP残量、弱点部位（薄い装甲方向）、射程内かどうか、過去の被ダメージ量など。

---

## `ActionCandidateGenerator`

### 役割
ユニット種別ごとのルールに基づいて行動候補（AIActionのリスト）を生成する。

### メソッド

#### `Generate(UnitDataBase self, BattleField field, List<TargetScore> targets) → List<AIAction>`
ユニット種別（UnitType）に応じた行動候補を生成して返す。

**種別ごとの生成ロジック:**

- **Mech**: スプライン曲線を複数生成し、各終点・終点向きと攻撃対象の組み合わせを候補とする。現在のMomentumによる曲率制限・最小/最大移動距離を考慮する
- **Vehicle**: A*アルゴリズムでRoadNetworkを探索し、到達可能な交差点への経路を列挙する。各経路終点でのMainWeaponの射角・射程を考慮する
- **Turret**: 移動なし（MoveTarget = null）、各ターゲットへの向き変更のみを候補とする
- **Helicopter**: 全方位への直線移動を候補に含める。移動後の任意の向き指定（特に敵の背面を取る方向）も候補に加える

---

## `Scorer`

### 役割
AIActionに対して複数の評価軸でスコアリングし最終スコアを算出する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| Weights | `AIWeights` | 評価軸の重み係数セット（AIPersonalityに依存） |

### メソッド

#### `Score(AIAction action, UnitDataBase self, BattleField field) → float`
AIActionの総合スコアを算出して返す。

**評価軸:**
1. **期待与ダメージ**: 命中率・弱点着弾・Momentumボーナス・撃破可能性を推定して得点化
2. **被ダメージリスク**: 移動後の自身の厚い装甲がプレイヤーユニットに向いているかを評価
3. **射線の確保/遮断**: 移動後に障害物のカバー状態にいるか、ターゲットへの射線が通るかを評価
4. **Momentum管理**: 次ターンに備えた適切な速度維持（Mech/Vehicle）または不要な移動を避けているか（Turret/Helicopter）

`TotalScore = (ExpectedDamageScore * Weights.DamageWeight) + (DefenseScore * Weights.DefenseWeight) + (CoverScore * Weights.CoverWeight) + (MomentumScore * Weights.MomentumWeight)`

---

## `EnemyAIBrain`

### 役割
敵ユニット1体の1ターン分の行動を決定するコントローラー。
4段階パイプラインを順に実行して最終行動を返す。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| UnitID | `string` | 制御対象ユニットのID |
| Personality | `AIPersonality` | このユニットのAI行動傾向 |
| CandidateGenerator | `ActionCandidateGenerator` | 行動候補生成の委譲先 |
| Scorer | `Scorer` | スコアリングの委譲先（Personalityに対応したWeightsを持つ） |

### メソッド

#### `DecideAction(UnitDataBase self, BattleField field) → AIAction`
以下の4段階パイプラインで行動を決定して返す:
1. `TargetEvaluator.Evaluate(self, field.AllyUnits)` でターゲットリストを生成
2. `CandidateGenerator.Generate(self, field, targets)` で行動候補を生成
3. 候補ごとに `Scorer.Score(action, self, field)` でスコアを算出
4. 最高スコアのAIActionを返す

行動候補が空の場合は何もしない（移動なし・攻撃なし）のAIActionを返す。
