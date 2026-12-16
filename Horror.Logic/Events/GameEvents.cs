namespace Horror.Logic.Events;

/// <summary>
/// Cross-system events. Plain structs with no engine types, so any layer —
/// including headless tests — can publish or observe them.
/// </summary>
public static class GameEvents
{
  /// <summary>A level finished streaming in.</summary>
  public readonly record struct LevelLoaded(string LevelName);

  /// <summary>Damage was dealt to the player.</summary>
  /// <param name="OriginX">Where the hit came from, for the damage indicator.</param>
  /// <param name="OriginZ">Where the hit came from, for the damage indicator.</param>
  public readonly record struct PlayerDamaged(
    int Amount,
    int HealthAfter,
    string Source,
    float OriginX = 0f,
    float OriginZ = 0f);

  /// <summary>The player's health reached zero.</summary>
  public readonly record struct PlayerDied;

  /// <summary>An enemy (or any other entity) died.</summary>
  public readonly record struct EnemyDied(string Kind, float X, float Y, float Z);

  /// <summary>An item landed in the player's inventory.</summary>
  public readonly record struct ItemPickedUp(string ItemId, int Amount);

  /// <summary>An item was consumed or dropped.</summary>
  public readonly record struct ItemRemoved(string ItemId, int Amount);

  /// <summary>The interaction prompt changed; an empty prompt means "nothing".</summary>
  public readonly record struct InteractionFocusChanged(string Prompt);

  /// <summary>An objective changed state.</summary>
  public readonly record struct ObjectiveChanged(string ObjectiveId, string State);

  /// <summary>A session flag was set (used by progression and objectives).</summary>
  public readonly record struct FlagSet(string Flag);

  /// <summary>A shot was fired (muzzle flash, and noise enemies could react to).</summary>
  public readonly record struct ShotFired(string WeaponId, int AmmoLeft);

  /// <summary>
  /// A shot or swing connected. The HUD turns this into a hitmarker; anything else
  /// that cares about "the player landed a hit" can listen without knowing about
  /// the weapon or the target.
  /// </summary>
  public readonly record struct HitLanded(bool Flesh, bool Critical, bool Killed, bool Melee);

  /// <summary>The player switched weapons.</summary>
  public readonly record struct WeaponChanged(string WeaponId);

  /// <summary>A reload started: the HUD runs its progress bar from it.</summary>
  public readonly record struct ReloadStarted(string WeaponId, double Seconds);

  /// <summary>A reload finished.</summary>
  public readonly record struct ReloadFinished(string WeaponId);
}
