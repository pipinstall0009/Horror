namespace Horror.Framework;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Horror.Logic.Menu;
using Horror.Logic.Save;
using SaveSlotInfo = Horror.Logic.Menu.SaveSlotInfo;

public sealed class FileSaveSlotReader : ISaveSlotReader, IDisposable
{
  private CancellationTokenSource? _pending;
  public string? LatestSlotId { get; private set; }

  public IReadOnlyList<SaveSlotInfo> ReadSlots() => Publish(Scan(ProjectSettings.GlobalizePath("user://saves"), default));

  public async Task RefreshAsync(Action<IReadOnlyList<SaveSlotInfo>> apply)
  {
    _pending?.Cancel();
    using var request = new CancellationTokenSource();
    _pending = request;
    LatestSlotId = null;
    var root = ProjectSettings.GlobalizePath("user://saves");
    var token = request.Token;
    try
    {
      var slots = await Task.Run(() => Scan(root, token), token);
      if (!token.IsCancellationRequested)
      {
        apply(Publish(slots));
      }
    }
    catch (OperationCanceledException) when (token.IsCancellationRequested)
    {
      // A newer refresh or scene teardown owns the UI.
    }
    catch (Exception error)
    {
      GD.PushWarning($"Ошибка обновления списка сохранений: {error}");
    }
    finally
    {
      if (_pending == request)
      {
        _pending = null;
      }
    }
  }

  public void Dispose() => _pending?.Cancel();

  private List<SaveSlotInfo> Publish(List<SaveSlotInfo> slots)
  {
    LatestSlotId = slots.Find(slot => slot.IsValid).SlotId;
    foreach (var slot in slots)
    {
      if (!slot.IsValid)
      {
        GD.PushWarning($"Слот {slot.SlotId} недоступен или не содержит уровня");
      }
    }

    return slots;
  }

  private static List<SaveSlotInfo> Scan(string root, CancellationToken token)
  {
    var list = new List<SaveSlotInfo>();
    try
    {
      foreach (var path in Directory.EnumerateFiles(root, "*.json"))
      {
        token.ThrowIfCancellationRequested();
        var id = Path.GetFileNameWithoutExtension(path);
        if (!SaveSlotId.IsValid(id) || id.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
        {
          continue;
        }

        try
        {
          var time = new DateTimeOffset(File.GetLastWriteTimeUtc(path)).ToUnixTimeSeconds();
          var save = SaveCodec.Decode(File.ReadAllText(path));
          var level = save?.GetChunk<WorldSaveChunk>("world")?.LevelName;
          var play = save?.GetChunk<SessionSaveChunk>("session")?.PlayedSeconds ?? 0;
          list.Add(new SaveSlotInfo(id, level ?? "—", play, time, !string.IsNullOrWhiteSpace(level)));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
          list.Add(new SaveSlotInfo(id, "—", 0, 0, false));
        }
      }
    }
    catch (DirectoryNotFoundException)
    {
      // No saves on first launch.
    }

    list.Sort((a, b) => b.SavedAtUnix.CompareTo(a.SavedAtUnix));
    return list;
  }
}

public sealed class DeletedSlot : IDisposable
{
  private readonly string _save;
  private readonly string _preview;
  private readonly string _suffix = $".{Guid.NewGuid():N}.undo";

  private DeletedSlot(string id)
  {
    _save = ProjectSettings.GlobalizePath($"user://saves/{id}.json");
    _preview = ProjectSettings.GlobalizePath($"user://saves/thumbnails/{id}.png");
  }

  public static DeletedSlot? TryDelete(string id)
  {
    if (!SaveSlotId.IsValid(id) || id.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
    {
      return null;
    }

    var slot = new DeletedSlot(id);
    if (!TryMove(slot._save, slot._save + slot._suffix))
    {
      return null;
    }

    if (File.Exists(slot._preview))
    {
      TryMove(slot._preview, slot._preview + slot._suffix);
    }

    return slot;
  }

  public bool Restore()
  {
    if (!TryMove(_save + _suffix, _save))
    {
      return false;
    }

    if (File.Exists(_preview + _suffix))
    {
      TryMove(_preview + _suffix, _preview);
    }

    return true;
  }

  private static bool TryMove(string from, string to)
  {
    try
    {
      File.Move(from, to);
      return true;
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException)
    {
      GD.PushWarning(error.Message);
      return false;
    }
  }

  public void Dispose()
  {
    foreach (var path in new[] { _save, _preview })
    {
      try
      {
        File.Delete(path + _suffix);
      }
      catch (Exception error) when (error is IOException or UnauthorizedAccessException)
      {
        GD.PushWarning(error.Message);
      }
    }
  }
}
