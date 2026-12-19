namespace Horror.Logic.Save;

using System;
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
  private readonly Dictionary<string, System.Text.Json.JsonElement> _extensions = new();
  public Action<string>? Diagnostic { get; init; }
  private readonly List<ISaveChunkProvider> _providers = new();

  public IReadOnlyList<ISaveChunkProvider> Providers => _providers;

  public void Register(ISaveChunkProvider provider)
  {
    if (_providers.RemoveAll(existing => existing.ChunkId == provider.ChunkId) > 0)
    {
      (Diagnostic ?? Console.Error.WriteLine)($"Replaced save provider: {provider.ChunkId}");
    }
    _providers.Add(provider);
    _providers.Sort((left, right) => left.Order == right.Order ? string.CompareOrdinal(left.ChunkId, right.ChunkId) : left.Order.CompareTo(right.Order));
  }

  public void Unregister(ISaveChunkProvider provider) => _providers.Remove(provider);

  public SaveDocument Capture()
  {
    var document = new SaveDocument { Chunks = new(_extensions) };
    foreach (var provider in _providers)
    {
      provider.Capture(document);
    }

    return document;
  }

  public void Restore(SaveDocument document)
  {
    var previous = Capture();
    var applied = 0;
    try
    {
      foreach (var provider in _providers)
      {
        applied++;
        provider.Restore(document);
      }
    }
    catch (Exception failure)
    {
      var errors = new List<Exception> { failure };
      while (applied > 0)
      {
        try
        {
          _providers[--applied].Restore(previous);
        }
        catch (Exception rollback)
        {
          errors.Add(rollback);
        }
      }

      throw new AggregateException("Save restore failed", errors);
    }

    _extensions.Clear();
    foreach (var (id, value) in document.Chunks)
    {
      if (!_providers.Exists(provider => provider.ChunkId == id))
      {
        _extensions.Add(id, value.Clone());
      }
    }
  }

  public void ResetForNewGame()
  {
    _extensions.Clear();
    foreach (var provider in _providers)
    {
      provider.ResetForNewGame();
    }
  }
}
