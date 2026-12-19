namespace Horror.Game.Save;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Logic.Menu;
using Horror.Logic.Save;
using SaveSlotInfo = Horror.Logic.Menu.SaveSlotInfo;

// Engine adapter over the atomic JSON saves. Defensive metadata parse: works with any chunk shape, degrades to file time.
public sealed class FileSaveSlotReader : ISaveSlotReader
{
  private static readonly string[] Dirs = { "user://saves" };
  public string? LatestSlotId { get; private set; }

  public IReadOnlyList<SaveSlotInfo> ReadSlots()
  {
    var list = new List<SaveSlotInfo>();
    var seen = new HashSet<string>();
    foreach (var dir in Dirs)
    {
      using var d = DirAccess.Open(dir);
      if (d == null)
      {
        continue;
      }

      d.ListDirBegin();
      string file;
      while ((file = d.GetNext()) != "")
      {
        if (!file.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
          || file.EndsWith(".tmp.json", StringComparison.OrdinalIgnoreCase))
        {
          continue;
        }

        var id = file[..^5];
        if (!SaveSlotId.IsValid(id) || !seen.Add(id))
        {
          continue;
        }

        var path = dir.TrimEnd('/') + "/" + file;
        list.Add(ReadOne(id, path));
      }
      d.ListDirEnd();
    }
    list.Sort((a, b) => b.SavedAtUnix.CompareTo(a.SavedAtUnix));
    LatestSlotId = list.Find(slot => slot.IsValid).SlotId;
    return list;
  }

  private static SaveSlotInfo ReadOne(string id, string path)
  {
    var time = (long)FileAccess.GetModifiedTime(path);
    using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
    var save = file is null ? null : SaveCodec.Decode(file.GetAsText());
    var level = save?.GetChunk<WorldSaveChunk>("world")?.LevelName;
    if (string.IsNullOrWhiteSpace(level))
    {
      GD.PushWarning($"Слот {id} недоступен или не содержит уровня");
      return new SaveSlotInfo(id, "—", 0, time, false);
    }
    var play = save?.GetChunk<SessionSaveChunk>("session")?.PlayedSeconds ?? 0;
    return new SaveSlotInfo(id, level, play, time, save is not null);
  }
}

public static class SaveSlotFiles
{
  public static string? FindPath(string slotId)
  {
    if (!SaveSlotId.IsValid(slotId))
    {
      return null;
    }

    var path = "user://saves/" + slotId + ".json";
    return FileAccess.FileExists(path) ? path : null;
  }

  public static byte[]? BackupAndDelete(string slotId)
  {
    var path = FindPath(slotId);
    if (path is null)
    {
      return null;
    }

    using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
    if (file is null)
    {
      return null;
    }

    var size = file.GetLength();
    if (size > 16 * 1024 * 1024)
    {
      return null;
    }

    var bytes = file.GetBuffer((long)size);
    if ((ulong)bytes.Length != size)
    {
      return null;
    }

    file.Close();
    var error = DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
    if (error != Error.Ok)
    {
      return null;
    }

    var preview = ProjectSettings.GlobalizePath($"user://saves/thumbnails/{slotId}.png");
    if (System.IO.File.Exists(preview) && DirAccess.RemoveAbsolute(preview) != Error.Ok)
    {
      GD.PushWarning($"Не удалось удалить превью {slotId}");
    }

    return bytes;
  }

  public static bool Restore(string slotId, byte[] bytes)
  {
    if (!SaveSlotId.IsValid(slotId))
    {
      return false;
    }

    var destination = ProjectSettings.GlobalizePath("user://saves/" + slotId + ".json");
    var staging = destination + ".undo.tmp";
    try
    {
      // Undo must preserve the exact bytes, even for an unreadable or newer save.
      if (System.IO.File.Exists(destination))
      {
        return false;
      }

      System.IO.Directory.CreateDirectory(ProjectSettings.GlobalizePath("user://saves"));
      System.IO.File.WriteAllBytes(staging, bytes);
      System.IO.File.Move(staging, destination);
      return true;
    }
    catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException)
    {
      return false;
    }
  }
}
