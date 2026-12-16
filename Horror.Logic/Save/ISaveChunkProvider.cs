namespace Horror.Logic.Save;

/// <summary>
/// Implemented by any system that owns part of the save file. Providers are
/// registered with the <see cref="ISaveSystem"/>; capture and restore iterate
/// them, so a new saveable system never has to edit the save/load code.
/// </summary>
public interface ISaveChunkProvider
{
  /// <summary>Stable chunk id used inside the save document (e.g. "player").</summary>
  string ChunkId { get; }

  /// <summary>Restore/capture order; smaller first.</summary>
  int Order { get; }

  /// <summary>Writes this system's state into the document.</summary>
  void Capture(SaveDocument document);

  /// <summary>Applies this system's state from the document.</summary>
  void Restore(SaveDocument document);

  /// <summary>Resets this system's state for a brand-new run.</summary>
  void ResetForNewGame();
}
