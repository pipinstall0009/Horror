namespace Horror.Logic.Combat;

public partial class CombatLogic
{
  /// <summary>
  /// Combat outputs. Each one is a fact the view can act on (trace a shot, play a
  /// swing, spend stamina) and none of them mention an engine type.
  /// </summary>
  public static class Output
  {
    /// <summary>A shot goes off: trace <paramref name="Pellets"/> rays inside the cone.</summary>
    public readonly record struct Fire(float SpreadDegrees, int Pellets, float Recoil);

    /// <summary>Trigger pulled with no ammo and no reserve left.</summary>
    public readonly record struct DryFire;

    public readonly record struct ReloadStarted(double Seconds);

    public readonly record struct ReloadFinished;

    /// <summary>A melee swing started: the viewmodel can begin its animation.</summary>
    public readonly record struct MeleeStarted(EMeleeAttack Attack);

    /// <summary>The moment the melee hit lands; the view sweeps the attack cone.</summary>
    public readonly record struct MeleeSwing(EMeleeAttack Attack, int ComboStep, float Range, float ArcDegrees);

    public readonly record struct BlockChanged(bool Blocking);

    /// <summary>The attack or defence cost stamina; the player repo owns the value.</summary>
    public readonly record struct StaminaSpent(float Amount);

    /// <summary>The attack was refused for lack of stamina.</summary>
    public readonly record struct StaminaDenied;

    /// <summary>A new weapon is active (announced after switching).</summary>
    public readonly record struct WeaponEquipped(string Id);

    public readonly record struct Staggered;

    public readonly record struct Died;

    /// <summary>Weapon jammed: the action must be cycled before firing again.</summary>
    public readonly record struct Jammed;

    /// <summary>Jam cleared: weapon is operational again.</summary>
    public readonly record struct JamCleared;
  }
}
