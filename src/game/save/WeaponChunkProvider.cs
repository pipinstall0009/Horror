namespace Horror.Gameplay.Save;

using Horror.Logic.Combat;
using Horror.Logic.Save;

/// <summary>Persists weapon ammo as its own save chunk.</summary>
public sealed class WeaponChunkProvider : ISaveChunkProvider
{
  private readonly IWeaponRepo _weapon;

  public WeaponChunkProvider(IWeaponRepo weapon)
  {
    _weapon = weapon;
  }

  public string ChunkId => "weapon";

  public int Order => 60;

  public void Capture(SaveDocument document)
    => document.SetChunk(ChunkId, new WeaponSaveChunk
    {
      Ammo = _weapon.Ammo.Value,
      Reserve = _weapon.Reserve.Value,
    });

  public void Restore(SaveDocument document)
  {
    if (document.GetChunk<WeaponSaveChunk>(ChunkId) is { } chunk)
    {
      _weapon.Restore(chunk.Ammo, chunk.Reserve);
    }
  }

  public void ResetForNewGame() => _weapon.Reset();
}
