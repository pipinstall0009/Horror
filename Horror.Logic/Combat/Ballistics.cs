namespace Horror.Logic.Combat;

using System;

/// <summary>
/// Hit-resolution maths: spread, damage falloff, weak points and melee damage.
/// Pure functions over <see cref="WeaponStats"/> / <see cref="MeleeStats"/> so
/// every combat rule is unit-testable without a scene or a physics server.
/// </summary>
public static class Ballistics
{
  public const float DegToRad = MathF.PI / 180f;

  /// <summary>Current cone width: base spread for the stance plus accumulated bloom.</summary>
  public static float SpreadDegrees(in WeaponStats stats, float bloom, bool aiming)
    => MathF.Max((aiming ? stats.SpreadAim : stats.SpreadHip) + bloom, 0f);

  /// <summary>Bloom after one more shot.</summary>
  public static float AddBloom(in WeaponStats stats, float bloom)
    => MathF.Min(bloom + stats.SpreadPerShot, MathF.Max(stats.SpreadMax, 0f));

  /// <summary>Bloom after recovering for <paramref name="delta"/> seconds.</summary>
  public static float RecoverBloom(in WeaponStats stats, float bloom, double delta)
  {
    if (bloom <= 0f)
    {
      return 0f;
    }

    var next = bloom - (stats.SpreadRecovery * (float)delta);
    return next <= 0.01f ? 0f : next;
  }

  /// <summary>
  /// Random offset inside the spread cone, in radians. The radius uses
  /// <c>sqrt</c> so shots land evenly across the disc instead of clustering in
  /// the middle.
  /// </summary>
  public static (float Yaw, float Pitch) SampleSpread(float spreadDegrees, Random random)
  {
    if (spreadDegrees <= 0f)
    {
      return (0f, 0f);
    }

    var radius = MathF.Sqrt((float)random.NextDouble()) * spreadDegrees * 0.5f * DegToRad;
    var angle = (float)(random.NextDouble() * Math.Tau);
    return (MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);
  }

  /// <summary>Damage multiplier for a hit at <paramref name="distance"/>.</summary>
  public static float FalloffFactor(in WeaponStats stats, float distance)
  {
    var start = stats.FalloffStart;
    var end = stats.Range;

    if (distance <= start || end <= start)
    {
      return 1f;
    }

    var t = Math.Clamp((distance - start) / (end - start), 0f, 1f);
    return 1f + ((Math.Clamp(stats.MinDamageFactor, 0f, 1f) - 1f) * t);
  }

  /// <summary>
  /// Damage multiplier of a hit zone for a firearm. Kept per weapon so content can
  /// say "this shotgun barely cares about headshots" without touching code.
  /// </summary>
  public static float ZoneMultiplier(in WeaponStats stats, EHitZone zone) => zone switch
  {
    EHitZone.Head => MathF.Max(stats.CriticalMultiplier, 0.05f),
    EHitZone.Limbs => Math.Clamp(stats.LimbsMultiplier, 0.05f, 1f),
    EHitZone.Body => 1f,
    _ => 1f,
  };

  /// <summary>Damage multiplier of a hit zone for a melee attack.</summary>
  public static float ZoneMultiplier(in MeleeStats melee, EHitZone zone) => zone switch
  {
    EHitZone.Head => MathF.Max(melee.CriticalMultiplier, 0.05f),
    EHitZone.Limbs => Math.Clamp(melee.LimbsMultiplier, 0.05f, 1f),
    EHitZone.Body => 1f,
    _ => 1f,
  };

  /// <summary>
  /// Final damage of one projectile. The hit zone comes from the hitbox that was
  /// hit, so headshots need no special case here.
  /// </summary>
  public static int DamageAt(in WeaponStats stats, float distance, EHitZone zone)
  {
    var damage = stats.Damage * FalloffFactor(stats, distance) * ZoneMultiplier(stats, zone);
    return Math.Max(1, (int)MathF.Round(damage));
  }

  /// <summary>Push applied to a target hit by a projectile.</summary>
  public static float Impulse(in WeaponStats stats, EHitZone zone)
    => MathF.Max(stats.Recoil, 0.1f) * 1.6f * ZoneMultiplier(stats, zone);

  /// <summary>Damage of one melee hit, including the combo finisher.</summary>
  public static int MeleeDamage(in MeleeStats melee, EMeleeAttack attack, int comboStep, EHitZone zone)
  {
    var baseDamage = attack == EMeleeAttack.Heavy ? melee.HeavyDamage : melee.LightDamage;
    var comboFactor = 1f;

    if (attack == EMeleeAttack.Light && melee.ComboSteps > 1 && comboStep >= melee.ComboSteps - 1)
    {
      comboFactor = MathF.Max(melee.ComboFinisherMultiplier, 1f);
    }

    var damage = baseDamage * comboFactor * ZoneMultiplier(melee, zone);
    return Math.Max(1, (int)MathF.Round(damage));
  }

  /// <summary>Cosine of the half-angle of the melee cone, for a dot-product test.</summary>
  public static float ArcCosine(float arcDegrees)
    => MathF.Cos(Math.Clamp(arcDegrees, 1f, 360f) * 0.5f * DegToRad);

  /// <summary>Knockback impulse of a melee hit.</summary>
  public static float MeleeImpulse(in MeleeStats melee, EMeleeAttack attack)
    => attack == EMeleeAttack.Heavy ? melee.HeavyKnockback : melee.Knockback;

  /// <summary>Stamina cost of a melee attack.</summary>
  public static float MeleeStaminaCost(in MeleeStats melee, EMeleeAttack attack)
    => MathF.Max(attack == EMeleeAttack.Heavy ? melee.StaminaHeavy : melee.StaminaLight, 0f);

  /// <summary>Next combo step after a light hit: wraps back to the first step.</summary>
  public static int AdvanceCombo(int comboStep, in MeleeStats melee)
    => melee.ComboSteps <= 1 ? 0 : (comboStep + 1) % melee.ComboSteps;
}
