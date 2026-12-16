namespace Horror.Logic.Save;

using System.Collections.Generic;

/// <summary>
/// Orchestrates chunked saves: every registered <see cref="ISaveChunkProvider"/>
/// contributes its own chunk, in <see cref="ISaveChunkProvider.Order"/>.
/// </summary>
public interface ISaveSystem
{
  IReadOnlyList<ISaveChunkProvider> Providers { get; }

  void Register(ISaveChunkProvider provider);

  void Unregister(ISaveChunkProvider provider);

  SaveDocument Capture();

  void Restore(SaveDocument document);

  /// <summary>Resets every provider and starts a fresh run.</summary>
  void ResetForNewGame();
}

public sealed class SaveSystem : ISaveSystem
{
  private readonly List<ISaveChunkProvider> _providers = new();

  public IReadOnlyList<ISaveChunkProvider> Providers => _providers;

  public void Register(ISaveChunkProvider provider)
  {
    _providers.RemoveAll(existing => existing.ChunkId == provider.ChunkId);
    _providers.Add(provider);
    _providers.Sort((left, right) => left.Order.CompareTo(right.Order));
  }

  public void Unregister(ISaveChunkProvider provider) => _providers.Remove(provider);

  public SaveDocument Capture()
  {
    var document = new SaveDocument();
    foreach (var provider in _providers)
    {
      provider.Capture(document);
    }

    return document;
  }

  public void Restore(SaveDocument document)
  {
    foreach (var provider in _providers)
    {
      provider.Restore(document);
    }
  }

  public void ResetForNewGame()
  {
    foreach (var provider in _providers)
    {
      provider.ResetForNewGame();
    }
  }
}
