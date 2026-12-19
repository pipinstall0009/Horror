namespace Horror.Logic.Combat;

public partial class CombatLogic
{
  /// <summary>
  /// Combat inputs. Continuous state (trigger, stamina) arrives through
  /// <see cref="Tick"/> so a test — or a replay — can drive the block with one
  /// deterministic stream; discrete actions are separate inputs.
  /// </summary>
  public static class Input
  {
    /// <summary>Per-frame snapshot: timers, whether the trigger is held, stamina.</summary>
    public readonly record struct Tick(double Delta, bool TriggerHeld, float Stamina);

    /// <summary>Quick attack (chains into a combo).</summary>
    public readonly record struct LightAttack;

    /// <summary>Heavy attack: slow, expensive, knocks the target back.</summary>
    public readonly record struct HeavyAttack;

    public readonly record struct Reload;

    /// <summary>Aim down sights (firearms only).</summary>
    public readonly record struct Aim(bool Held);

    /// <summary>Guard raised or lowered (melee weapons only).</summary>
    public readonly record struct Block(bool Held);

    /// <summary>The player was hit; combat locks up for the given time.</summary>
    public readonly record struct Stagger(double Seconds);

    /// <summary>A different weapon became active; stats are re-read from the repo.</summary>
    public readonly record struct Equipped;

    /// <summary>Health reached zero.</summary>
    public readonly record struct Die;

    /// <summary>Cycle the action to clear a weapon jam.</summary>
    public readonly record struct ClearJam;

    /// <summary>Inspect the equipped weapon (check ammo, look at it).</summary>
    public readonly record struct Inspect;
  }
}
