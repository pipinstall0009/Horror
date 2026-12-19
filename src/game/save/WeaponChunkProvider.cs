namespace Horror.Gameplay.Save;

using System.Collections.Generic;
using System.Linq;
using Horror.Logic.Combat;
using Horror.Logic.Save;

/// <summary>
/// Persists the loadout: which weapon is equipped and the ammo of every carried
/// weapon. Saves written before the player could carry more than one weapon only
/// have the equipped weapon's ammo, which is folded into the matching slot here —
/// the chunk id and its old fields are kept, so those saves still load.
/// </summary>
public sealed class WeaponChunkProvider : ISaveChunkProvider
{
  private readonly ICombatRepo _combat;

  private readonly System.Action? _configure;

  public WeaponChunkProvider(ICombatRepo combat, System.Action? configure = null)
  {
    _combat = combat;
    _configure = configure;
  }

  public string ChunkId => "weapon";

  public int Order => 60;

  public void Capture(SaveDocument document)
  {
    var current = _combat.Current;

    document.SetChunk(ChunkId, new WeaponSaveChunk
    {
      Ammo = current?.Ammo.Ammo.Value ?? 0,
      Reserve = current?.Ammo.Reserve.Value ?? 0,
      CurrentId = _combat.CurrentId.Value,
      Slots = _combat
        .SnapshotAmmo()
        .Select(state => new WeaponSlotSaveChunk
        {
          Id = state.Id,
          Ammo = state.Ammo,
          Reserve = state.Reserve,
        })
        .ToList(),
    });
  }

  public void Restore(SaveDocument document)
  {
    _configure?.Invoke();
    _combat.Reset();
    if (document.GetChunk<WeaponSaveChunk>(ChunkId) is not { } chunk)
    {
      return;
    }

    var slots = chunk.Slots.Count > 0
      ? chunk.Slots.Select(state => new WeaponAmmoState(state.Id, state.Ammo, state.Reserve))
      : LegacyAmmo(chunk);

    _combat.RestoreAmmo(chunk.CurrentId ?? string.Empty, slots);
  }

  public void ResetForNewGame() => _combat.Reset();

  /// <summary>Ammo of the single weapon of a pre-loadout save.</summary>
  private static IEnumerable<WeaponAmmoState> LegacyAmmo(WeaponSaveChunk chunk)
  {
    if (string.IsNullOrEmpty(chunk.CurrentId))
    {
      yield break;
    }

    yield return new WeaponAmmoState(chunk.CurrentId, chunk.Ammo, chunk.Reserve);
  }
}
