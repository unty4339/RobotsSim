/// <summary>
/// ダメージ計算の結果を保持する値オブジェクト。設計書BattleCalculation.md準拠
/// </summary>
public class DamageResult
{
    /// <summary>装甲へのダメージ量</summary>
    public int ArmorDamage { get; }

    /// <summary>HPへのダメージ量</summary>
    public int HPDamage { get; }

    /// <summary>この攻撃で装甲が破壊されたか</summary>
    public bool IsArmorBroken { get; }

    /// <summary>
    /// ダメージ結果を初期化する
    /// </summary>
    public DamageResult(int armorDamage, int hpDamage, bool isArmorBroken)
    {
        ArmorDamage = armorDamage;
        HPDamage = hpDamage;
        IsArmorBroken = isArmorBroken;
    }
}

/// <summary>
/// ダメージ計算を行う静的クラス。装甲→HPの順にダメージを適用する
/// </summary>
public static class DamageCalculator
{
    /// <summary>
    /// 攻撃者と防御者からダメージ結果を計算する。装甲を先に削り、超過分をHPに適用する
    /// </summary>
    public static DamageResult Compute(MechData attacker, UnitDataBase defender)
    {
        int totalDamage = attacker.AttackPower;
        int armorDamage = System.Math.Min(totalDamage, defender.CurrentArmor);
        int hpDamage = System.Math.Max(0, totalDamage - armorDamage);
        bool isArmorBroken = (defender.CurrentArmor - armorDamage) <= 0;
        return new DamageResult(armorDamage, hpDamage, isArmorBroken);
    }

    /// <summary>
    /// ダメージ結果をユニットデータに適用し、HPと装甲値を更新する
    /// </summary>
    public static void Apply(UnitDataBase target, DamageResult result)
    {
        target.CurrentArmor -= result.ArmorDamage;
        target.CurrentHP -= result.HPDamage;
        if (target.CurrentArmor < 0) target.CurrentArmor = 0;
        if (target.CurrentHP < 0) target.CurrentHP = 0;
    }
}
