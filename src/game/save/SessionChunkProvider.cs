namespace Horror.Gameplay.Save;

using System.Collections.Generic;
using Horror.Logic.Save;
using Horror.Logic.Session;

/// <summary>
/// Session-scoped bookkeeping: playtime and progression flags. Also the natural
/// owner for any future "story progress" data, which is why it lives in the
/// framework layer next to the game node. It doubles as the
/// <see cref="ISessionFlags"/> implementation used by objectives and interactables.
/// </summary>
public sealed class SessionChunkProvider : ISaveChunkProvider, ISessionFlags
{
  public RunRules Rules { get; } = new();
  public double PlayedSeconds { get; set; }

  public List<string> Flags { get; } = new();

  public string ChunkId => "session";

  public int Order => 20;

  public void Capture(SaveDocument document)
    => document.SetChunk(ChunkId, new SessionSaveChunk
    {
      Setup = Rules.Setup,
      SavesUsed = Rules.SavesUsed,
      PlayedSeconds = PlayedSeconds,
      Flags = Flags,
    });

  public void Restore(SaveDocument document)
  {
    var chunk = document.GetChunk<SessionSaveChunk>(ChunkId);
    Rules.Begin(chunk?.Setup ?? new(), chunk?.SavesUsed ?? 0);
    PlayedSeconds = chunk?.PlayedSeconds ?? 0d;

    Flags.Clear();
    if (chunk?.Flags is { } flags)
    {
      Flags.AddRange(flags);
    }
  }

  public void ResetForNewGame()
  {
    PlayedSeconds = 0d;
    Flags.Clear();
  }

  // ISessionFlags ---------------------------------------------------------

  public IReadOnlyCollection<string> All => Flags;

  public bool Has(string flag) => Flags.Contains(flag);

  public void Set(string flag)
  {
    if (!string.IsNullOrEmpty(flag) && !Flags.Contains(flag))
    {
      Flags.Add(flag);
    }
  }

  public void Clear() => Flags.Clear();
}
