using UnityEngine;

/// <summary>
/// ユニット種別
/// </summary>
public enum UnitType
{
    Mech
}

/// <summary>
/// 所属チーム
/// </summary>
public enum Team
{
    Ally,
    Enemy
}

/// <summary>
/// ユニットの基底データクラス。全ユニット種別に共通するフィールドを定義する
/// </summary>
public abstract class UnitDataBase
{
    /// <summary>ユニット固有ID</summary>
    public string UnitID;

    /// <summary>表示名</summary>
    public string DisplayName;

    /// <summary>ユニット種別</summary>
    public UnitType Type;

    /// <summary>最大HP</summary>
    public int MaxHP;

    /// <summary>現在HP</summary>
    public int CurrentHP;

    /// <summary>最大装甲値（四方向統合の簡略値）</summary>
    public int Armor;

    /// <summary>現在の装甲値</summary>
    public int CurrentArmor;

    /// <summary>ワールド座標上の位置</summary>
    public Vector3 Position;

    /// <summary>所属チーム</summary>
    public Team Team;

    /// <summary>生存判定。HPが1以上であれば生存とみなす</summary>
    public bool IsAlive => CurrentHP > 0;
}

/// <summary>
/// メック（ロボット）ユニットのデータ。設計書Unit.md準拠の簡略実装
/// </summary>
public class MechData : UnitDataBase
{
    /// <summary>攻撃力（装備スロットを簡略化した単一の攻撃値）</summary>
    public int AttackPower;

    /// <summary>攻撃射程距離</summary>
    public float AttackRange;

    /// <summary>ターン開始時に回復するAPの上限値</summary>
    public int MaxAP = 3;

    /// <summary>現在の残りAP。攻撃で全消費され、ターン開始時に MaxAP まで回復する</summary>
    public int CurrentAP = 3;

    /// <summary>旋回性能の基本値（1〜10スケール。高いほど小回りが利く）</summary>
    public float BaseTurnRate = 9f;

    /// <summary>移動速度の基本値（ワールド単位/ターン）</summary>
    public float BaseSpeed = 3f;

    /// <summary>前ターンから引き継がれた慣性量（0以上の実数）</summary>
    public float CurrentMomentum = 0f;

    /// <summary>このターンにすでに移動を行ったか</summary>
    public bool HasMoved = false;

    /// <summary>ユニットが向いている方向（Y軸回転、度数法）。0=+Z方向、180=-Z方向</summary>
    public float FacingAngle = 0f;
}
