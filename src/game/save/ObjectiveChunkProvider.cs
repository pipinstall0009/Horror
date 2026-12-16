namespace Horror.Gameplay.Save;

using System.Linq;
using Horror.Logic.Objectives;
using Horror.Logic.Save;

/// <summary>Persists objective progress as its own save chunk.</summary>
public sealed class ObjectiveChunkProvider : ISaveChunkProvider
{
  private readonly IObjectiveRepo _objectives;

  public ObjectiveChunkProvider(IObjectiveRepo objectives)
  {
    _objectives = objectives;
  }

  public string ChunkId => "objectives";

  public int Order => 50;

  public void Capture(SaveDocument document)
    => document.SetChunk(ChunkId, new ObjectiveSaveChunk
    {
      Active = _objectives.ActiveIds.ToList(),
      Completed = _objectives.CompletedIds.ToList(),
    });

  public void Restore(SaveDocument document)
  {
    var chunk = document.GetChunk<ObjectiveSaveChunk>(ChunkId);
    _objectives.Restore(chunk?.Active ?? new(), chunk?.Completed ?? new());
  }

  public void ResetForNewGame() => _objectives.ResetAll();
}
