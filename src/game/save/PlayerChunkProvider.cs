namespace Horror.Gameplay.Save;

using System;
using Horror.Logic.Player;
using Horror.Logic.Save;

/// <summary>
/// Saves player vitals and transform. The transform is read through the world so
/// this provider does not depend on the player node directly.
/// </summary>
public sealed class PlayerChunkProvider : ISaveChunkProvider
{
  private readonly IPlayerRepo _player;
  private readonly World _world;

  public PlayerChunkProvider(IPlayerRepo player, World world)
  {
    _player = player;
    _world = world;
  }

  public string ChunkId => "player";

  public int Order => 10;

  public void Capture(SaveDocument document)
  {
    var chunk = new PlayerSaveChunk
    {
      Health = _player.Health.Value,
      Battery = _player.Battery.Value,
      Stamina = _player.Stamina.Value,
    };

    if (_world.TryGetPlayerTransform(out var position, out var yaw))
    {
      chunk.X = position.X;
      chunk.Y = position.Y;
      chunk.Z = position.Z;
      chunk.Yaw = yaw;
    }

    document.SetChunk(ChunkId, chunk);
  }

  public void Restore(SaveDocument document)
  {
    _player.Reset();

    if (document.GetChunk<PlayerSaveChunk>(ChunkId) is not { } chunk)
    {
      return;
    }

    _player.SetHealth(chunk.Health);
    _player.DrainStamina(Math.Max(_player.MaxStamina.Value - chunk.Stamina, 0f));

    var missingBattery = Math.Max(_player.MaxBattery.Value - chunk.Battery, 0f);
    if (missingBattery > 0f)
    {
      _player.DrainBattery(missingBattery);
    }
  }

  public void ResetForNewGame() => _player.Reset();
}
