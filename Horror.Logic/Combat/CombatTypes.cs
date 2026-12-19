namespace Horror.Logic.Combat;

/// <summary>How a firearm behaves while the trigger is held.</summary>
public enum EFireMode
{
  /// <summary>No ranged attack: the slot is purely a melee profile.</summary>
  None,

  /// <summary>One shot per trigger press.</summary>
  Semi,

  /// <summary>Keeps firing while the trigger is held.</summary>
  Auto,

  /// <summary>A fixed number of shots per trigger press.</summary>
  Burst,
}

/// <summary>Which melee attack is being performed.</summary>
public enum EMeleeAttack
{
  /// <summary>Fast attack; mashing chains the combo.</summary>
  Light,

  /// <summary>Slow, expensive windup with heavy damage and knockback.</summary>
  Heavy,
}

/// <summary>Where a hit landed. Used for feedback (blood, hit sounds) and events.</summary>
public enum EHitZone
{
  Body,
  Head,
  Limbs,
}

/// <summary>
/// Tuning for one weapon. Data only — no engine types, no behaviour — so a new
/// weapon is a new content entry and nothing else in the code changes.
/// A melee-only weapon sets <see cref="Mode"/> to <see cref="EFireMode.None"/>.
/// </summary>
public sealed class WeaponStats
{
  public string Id { get; init; } = "unarmed";
  public string DisplayName { get; init; } = "—";

  public EFireMode Mode { get; init; } = EFireMode.None;

  /// <summary>Shots per press when <see cref="Mode"/> is <see cref="EFireMode.Burst"/>.</summary>
  public int BurstCount { get; init; } = 3;

  public int Damage { get; init; } = 12;
  public float Range { get; init; } = 60f;

  /// <summary>Minimum seconds between shots (also the auto-fire rate).</summary>
  public float FireInterval { get; init; } = 0.2f;

  public double ReloadSeconds { get; init; } = 1.6d;
  public int MagazineSize { get; init; } = 12;
  public int ReserveAmmo { get; init; } = 36;

  /// <summary>Spread in degrees with the weapon at rest and not aiming.</summary>
  public float SpreadHip { get; init; } = 2.6f;

  /// <summary>Spread in degrees with the weapon at rest while aiming.</summary>
  public float SpreadAim { get; init; } = 0.7f;

  /// <summary>Extra spread added per shot.</summary>
  public float SpreadPerShot { get; init; } = 1.2f;

  /// <summary>Ceiling for accumulated spread.</summary>
  public float SpreadMax { get; init; } = 9f;

  /// <summary>Spread recovered per second once the shooting stops.</summary>
  public float SpreadRecovery { get; init; } = 7f;

  /// <summary>Projectiles per shot (buckshot fires several).</summary>
  public int Pellets { get; init; } = 1;

  /// <summary>Distance where damage starts to drop off.</summary>
  public float FalloffStart { get; init; } = 22f;

  /// <summary>Damage multiplier at maximum range.</summary>
  public float MinDamageFactor { get; init; } = 0.45f;

  /// <summary>Damage multiplier applied to a head hit.</summary>
  public float CriticalMultiplier { get; init; } = 2.6f;

  /// <summary>Damage multiplier applied to a limb hit.</summary>
  public float LimbsMultiplier { get; init; } = 0.75f;

  /// <summary>Viewmodel kick and camera punch, in arbitrary "units of punch".</summary>
  public float Recoil { get; init; } = 1f;

  /// <summary>Field of view multiplier while aiming (0.75 = zoomed in 25%).</summary>
  public float AimFovScale { get; init; } = 0.75f;

  /// <summary>Draw time when switching to this weapon.</summary>
  public double EquipSeconds { get; init; } = 0.45d;

  /// <summary>Weapon has a mounted flashlight.</summary>
  public bool HasFlashlight { get; init; } = false;

  /// <summary>Chance (0..1) that a shot jams the weapon. Horror guns are unreliable.</summary>
  public float JamChance { get; init; } = 0f;

  /// <summary>Seconds to clear a jam / inspect the weapon.</summary>
  public double InspectSeconds { get; init; } = 1.2d;

  /// <summary>Melee profile used with this weapon equipped (quick melee / bash).</summary>
  public MeleeStats Melee { get; init; } = new();

  public bool Ranged => Mode != EFireMode.None;
}

/// <summary>
/// Tuning for hand-to-hand combat. Every weapon slot carries one, so a knife and
/// a rifle butt are the same system with different numbers.
/// </summary>
public sealed class MeleeStats
{
  public string Id { get; init; } = "unarmed";
  public string DisplayName { get; init; } = "Кулаки";

  public int LightDamage { get; init; } = 14;
  public int HeavyDamage { get; init; } = 34;

  /// <summary>Reach in metres.</summary>
  public float Range { get; init; } = 2.1f;

  /// <summary>Width of the swing cone in degrees.</summary>
  public float ArcDegrees { get; init; } = 100f;

  /// <summary>Seconds between the attack starting and the hit landing.</summary>
  public float LightWindup { get; init; } = 0.1f;

  /// <summary>Seconds of lockout after a light hit lands.</summary>
  public float LightRecovery { get; init; } = 0.24f;

  public float HeavyWindup { get; init; } = 0.4f;
  public float HeavyRecovery { get; init; } = 0.65f;

  /// <summary>How long the next light attack may be queued after a hit lands.</summary>
  public float ComboWindow { get; init; } = 0.6f;

  /// <summary>Number of steps in a combo; the last one is the finisher.</summary>
  public int ComboSteps { get; init; } = 3;

  /// <summary>Damage multiplier applied to the last combo step.</summary>
  public float ComboFinisherMultiplier { get; init; } = 1.7f;

  public float StaminaLight { get; init; } = 7f;
  public float StaminaHeavy { get; init; } = 22f;

  /// <summary>Impulse applied to a light hit (m/s).</summary>
  public float Knockback { get; init; } = 4.5f;

  /// <summary>Impulse applied to a heavy hit (m/s).</summary>
  public float HeavyKnockback { get; init; } = 11f;

  /// <summary>Damage multiplier for hitting a weak point with a melee attack.</summary>
  public float CriticalMultiplier { get; init; } = 1.8f;

  /// <summary>Damage multiplier for hitting a limb with a melee attack.</summary>
  public float LimbsMultiplier { get; init; } = 0.8f;

  /// <summary>Damage multiplier while the target is blocking.</summary>
  public float BlockDamageFactor { get; init; } = 0.25f;

  /// <summary>Attacker stamina drained by a blocked hit.</summary>
  public float BlockStaminaPerHit { get; init; } = 9f;

  /// <summary>
  /// Window after raising a block in which an incoming hit is parried instead of
  /// merely blocked.
  /// </summary>
  public float ParrySeconds { get; init; } = 0.22f;

  /// <summary>Immobilisation applied to a target hit by a heavy attack.</summary>
  public float StaggerSeconds { get; init; } = 0.55f;
}
