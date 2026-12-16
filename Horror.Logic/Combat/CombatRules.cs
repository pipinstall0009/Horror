namespace Horror.Logic.Combat;

using System;

/// <summary>Outcome of an incoming hit after blocking and parrying are applied.</summary>
public readonly record struct IncomingHit(int Amount, bool Blocked, bool Parried, float StaminaCost);

/// <summary>
/// Rules for taking a hit with a guard up. The engine supplies the facts it is
/// the only one that can know (is the attacker in front, how long has the block
/// been raised); the decision itself lives here and is unit tested.
/// </summary>
public static class CombatRules
{
  /// <summary>
  /// Reduces an incoming hit according to the defender's guard state.
  /// <paramref name="frontal"/> must be computed by the caller from the attacker's
  /// position relative to the defender's facing.
  /// </summary>
  public static IncomingHit Resolve(
    int amount,
    bool blocking,
    bool frontal,
    double blockSeconds,
    MeleeStats? melee)
  {
    if (amount <= 0 || !blocking || !frontal)
    {
      return new IncomingHit(Math.Max(amount, 0), false, false, 0f);
    }

    var guard = melee ?? new MeleeStats();

    if (blockSeconds <= guard.ParrySeconds)
    {
      // A parry negates the hit and only costs a little stamina.
      return new IncomingHit(0, true, true, MathF.Max(guard.StaminaLight * 0.5f, 0f));
    }

    var blocked = Math.Max(1, (int)MathF.Round(amount * Math.Clamp(guard.BlockDamageFactor, 0f, 1f)));
    return new IncomingHit(blocked, true, false, MathF.Max(guard.BlockStaminaPerHit, 0f));
  }
}
