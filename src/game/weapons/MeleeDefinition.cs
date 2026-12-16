namespace Horror.Gameplay.Weapons;

using Godot;
using Horror.Logic.Combat;

/// <summary>
/// Content definition for hand-to-hand combat. Fists, a knife and a rifle butt
/// are the same system with different numbers, so a new melee style is a new
/// .tres entry.
/// </summary>
[GlobalClass]
public partial class MeleeDefinition : Resource
{
  [Export] public string Id { get; set; } = "fists";

  [Export] public string DisplayName { get; set; } = "Кулаки";

  [Export] public int LightDamage { get; set; } = 14;
  [Export] public int HeavyDamage { get; set; } = 34;

  /// <summary>Reach in metres.</summary>
  [Export] public float Range { get; set; } = 2.1f;

  /// <summary>Width of the swing cone in degrees.</summary>
  [Export] public float ArcDegrees { get; set; } = 100f;

  [Export] public float LightWindup { get; set; } = 0.1f;
  [Export] public float LightRecovery { get; set; } = 0.24f;
  [Export] public float HeavyWindup { get; set; } = 0.4f;
  [Export] public float HeavyRecovery { get; set; } = 0.65f;

  /// <summary>How long the next light attack may be queued after a hit lands.</summary>
  [Export] public float ComboWindow { get; set; } = 0.6f;
  [Export] public int ComboSteps { get; set; } = 3;
  [Export] public float ComboFinisherMultiplier { get; set; } = 1.7f;

  [Export] public float StaminaLight { get; set; } = 7f;
  [Export] public float StaminaHeavy { get; set; } = 22f;

  [Export] public float Knockback { get; set; } = 4.5f;
  [Export] public float HeavyKnockback { get; set; } = 11f;

  [Export] public float CriticalMultiplier { get; set; } = 1.8f;
  [Export] public float LimbsMultiplier { get; set; } = 0.8f;

  /// <summary>Damage multiplier while the target is blocking.</summary>
  [Export] public float BlockDamageFactor { get; set; } = 0.25f;
  [Export] public float BlockStaminaPerHit { get; set; } = 9f;

  /// <summary>Window after raising a block in which a hit is parried.</summary>
  [Export] public float ParrySeconds { get; set; } = 0.22f;

  /// <summary>Immobilisation applied to a target hit by a heavy attack.</summary>
  [Export] public float StaggerSeconds { get; set; } = 0.55f;

  public MeleeStats ToStats() => new()
  {
    Id = Id,
    DisplayName = DisplayName,
    LightDamage = LightDamage,
    HeavyDamage = HeavyDamage,
    Range = Range,
    ArcDegrees = ArcDegrees,
    LightWindup = LightWindup,
    LightRecovery = LightRecovery,
    HeavyWindup = HeavyWindup,
    HeavyRecovery = HeavyRecovery,
    ComboWindow = ComboWindow,
    ComboSteps = ComboSteps,
    ComboFinisherMultiplier = ComboFinisherMultiplier,
    StaminaLight = StaminaLight,
    StaminaHeavy = StaminaHeavy,
    Knockback = Knockback,
    HeavyKnockback = HeavyKnockback,
    CriticalMultiplier = CriticalMultiplier,
    LimbsMultiplier = LimbsMultiplier,
    BlockDamageFactor = BlockDamageFactor,
    BlockStaminaPerHit = BlockStaminaPerHit,
    ParrySeconds = ParrySeconds,
    StaggerSeconds = StaggerSeconds,
  };
}
