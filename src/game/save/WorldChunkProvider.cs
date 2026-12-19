namespace Horror.Gameplay.Save;

using Horror.Logic.Save;

/// <summary>
/// Saves which level is loaded. Restoring delegates to the world so the level
/// streams back in and the player is placed at the saved entrypoint.
/// </summary>
public sealed class WorldChunkProvider : ISaveChunkProvider
{
  private readonly World _world;

  public WorldChunkProvider(World world)
  {
    _world = world;
  }

  public string ChunkId => "world";

  /// <summary>Commit the scene only after all data providers have restored.</summary>
  public int Order => int.MaxValue;

  public void Capture(SaveDocument document)
    => document.SetChunk(ChunkId, new WorldSaveChunk { LevelName = _world.CurrentLevelName });

  public void Restore(SaveDocument document) => _world.LoadFromSave(document);

  public void ResetForNewGame() { }
}
