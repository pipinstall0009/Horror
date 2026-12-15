namespace Horror.Logic.Save;

/// <summary>
/// In-memory quicksave slot, so quicksave/quickload never touch the disk.
/// Mirrors the Yolk approach where the quicksave file is kept in RAM.
/// </summary>
public interface IQuickSaveStore
{
  bool HasQuicksave { get; }
  SaveDocument? Document { get; }
  void Store(SaveDocument document);
  void Clear();
}

public class QuickSaveStore : IQuickSaveStore
{
  public bool HasQuicksave => Document is not null;
  public SaveDocument? Document { get; private set; }

  public void Store(SaveDocument document) => Document = document;
  public void Clear() => Document = null;
}
