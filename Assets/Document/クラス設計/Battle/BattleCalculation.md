# BattleCalculation クラス設計

## 概要

バトル中の数値計算（命中率・ダメージ・Momentum・重量ペナルティ）を担う静的クラス群。
各クラスは状態を持たず、入力値から結果を算出して返す純粋関数として設計する。

---

## `AccuracyCalculator`（静的クラス）

### 役割
武器の命中率を計算する。距離・Momentumブレを考慮して最終命中率[0, 1]を算出する。

### メソッド

#### `Calculate(Weapon weapon, float distance, float shooterMomentum) → float`
最終命中率を計算して[0, 1]の範囲でクランプして返す。

**計算ロジック:**
1. `BaseAccuracy = weapon.AccuracyCurve.Evaluate(distance)`
2. `AccuracyPenaltyValue = (weapon.MomentumBonusType == AccuracyPenalty) ? shooterMomentum * ブレ係数 : 0`
3. `FinalAccuracy = Clamp(BaseAccuracy - AccuracyPenaltyValue, 0.0, 1.0)`

**引数:**
- `weapon` : 使用する武器
- `distance` : 射手とターゲットの距離
- `shooterMomentum` : 射手の現在Momentum

**戻り値:** 命中率（0.0 = 必ず外れ、1.0 = 必ず当たる）

---

## `DamageResult`（値オブジェクト）

### 役割
ダメージ計算の結果を表す不変の値オブジェクト。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| ArmorDamage | `int` | 装甲に適用されたダメージ量 |
| HPDamage | `int` | HPに適用されたダメージ量 |
| IsArmorBroken | `bool` | この攻撃で装甲値が0になったかどうか |

---

## `DamageCalculator`（静的クラス）

### 役割
武器攻撃のダメージを計算する。
Momentumボーナス・装甲/HP分配を行い、DamageResultを返す。

### メソッド

#### `Calculate(Weapon weapon, UnitDataBase attacker, UnitDataBase target, ArmorDirection hitDirection) → DamageResult`
ダメージ計算を行い結果を返す。

**計算ロジック:**
1. モーメンタムボーナスを算出する
   - `RelativeSpeed` : `BonusDamage = attacker.CurrentMomentum * Cos(角度差) * 実弾ボーナス係数`
   - `Charge` : `BonusDamage = attacker.CurrentMomentum * 近接ボーナス係数`
   - それ以外 : `BonusDamage = 0`
2. `TotalDamage = weapon.Damage + BonusDamage`
3. 装甲/HP分配
   - `ArmorValue = target.GetArmorValue(hitDirection)`
   - `DamageToArmor = Min(TotalDamage, ArmorValue)`
   - `DamageToHP = TotalDamage - DamageToArmor`
4. DamageResultを構築して返す（IsArmorBroken = ArmorValue > 0 && ArmorValue - DamageToArmor == 0）

**引数:**
- `weapon` : 使用した武器
- `attacker` : 攻撃側ユニット（Momentumボーナス算出に使用）
- `target` : 攻撃対象ユニット
- `hitDirection` : 命中した方向（装甲選択に使用）

**戻り値:** `DamageResult`

---

## `MomentumCalculator`（静的クラス）

### 役割
移動後・衝突後のMomentum更新値を計算する。

### フィールド（定数）

| 名前 | 型 | 説明 |
|------|----|------|
| DecayConstant | `float` | Momentum減衰定数（0.5） |
| AccelerationConstant | `float` | 移動距離→Momentum変換係数 |
| CollisionDecayConstant | `float` | 衝突時のMomentum減衰率（0.3） |

### メソッド

#### `CalcNextMomentum(float current, float moveDistance) → float`
移動後のMomentumを計算して返す。
`NextMomentum = (current * DecayConstant) + (moveDistance * AccelerationConstant)`

**引数:**
- `current` : 移動前の現在Momentum
- `moveDistance` : 今ターンの移動距離

**戻り値:** 更新後のMomentum値

#### `CalcCollisionMomentum(float current) → float`
衝突後のMomentumを計算して返す。
`FinalMomentum = current * CollisionDecayConstant`

**引数:**
- `current` : 衝突直前のMomentum

**戻り値:** 衝突減衰後のMomentum値（大幅に低下する）

---

## `WeightPenaltyCalculator`（静的クラス）

### 役割
装備総重量に基づいてMomentum・旋回力・速度への重量ペナルティを計算・適用する。

### フィールド（定数）

| 名前 | 型 | 説明 |
|------|----|------|
| PenaltyRateConstant | `float` | 過積載重量あたりのペナルティ低下率 |
| MinPenaltyMultiplier | `float` | ペナルティ乗数の下限値（0.2） |

### メソッド

#### `CalcPenaltyMultiplier(int totalWeight, int weightCapacity) → float`
重量ペナルティ乗数を計算して返す。

**計算ロジック:**
1. `OverWeight = Max(0, totalWeight - weightCapacity)`
2. `Multiplier = 1.0 - (OverWeight * PenaltyRateConstant)`
3. `return Clamp(Multiplier, MinPenaltyMultiplier, 1.0)`

**引数:**
- `totalWeight` : 装備総重量
- `weightCapacity` : ユニットの重量上限

**戻り値:** ペナルティ乗数（1.0 = ペナルティなし、0.2 = 最大ペナルティ）

#### `ApplyPenalty(MechData unit) → void`
ペナルティ乗数を算出してMechDataの最終ステータスに反映する。
- `FinalMaxMomentum = unit.BaseMaxMomentum * multiplier`
- `FinalTurnRate = unit.BaseTurnRate * multiplier`
- `FinalSpeed = unit.BaseSpeed * multiplier`

**制約:** TurretDataには適用しない。HelicopterDataはWeightPenaltyMultiplierを係数に追加乗算する。
