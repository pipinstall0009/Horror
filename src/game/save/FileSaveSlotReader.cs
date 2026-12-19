namespace Horror.Game.Save;

using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
using Horror.Logic.Menu;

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
        if (!seen.Add(id))
        {
          continue;
        }

        var path = dir.TrimEnd('/') + "/" + file;
        list.Add(ReadOne(id, path));
      }
      d.ListDirEnd();
    }
    list.Sort((a, b) => b.SavedAtUnix.CompareTo(a.SavedAtUnix));
    LatestSlotId = list.Count > 0 ? list[0].SlotId : null;
    return list;
  }

  private static SaveSlotInfo ReadOne(string id, string path)
  {
    var time = (long)FileAccess.GetModifiedTime(path);
    var level = "—";
    double play = 0;
    var valid = true;
    try
    {
      using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
      if (f == null)
      {
        return new SaveSlotInfo(id, level, play, time, false);
      }

      using var doc = JsonDocument.Parse(f.GetAsText());
      var root = doc.RootElement;
      if (root.TryGetProperty("chunks", out var chunks))
      {
        if (chunks.TryGetProperty("world", out var w))
        {
          if (w.TryGetProperty("levelId", out var lv))
          {
            level = lv.GetString() ?? level;
          }
          else if (w.TryGetProperty("level", out var lv2))
          {
            level = lv2.GetString() ?? level;
          }
        }
        if (chunks.TryGetProperty("session", out var s))
        {
          if (s.TryGetProperty("playtimeSeconds", out var pt))
          {
            play = pt.GetDouble();
          }
          else if (s.TryGetProperty("playtime", out var pt2))
          {
            play = pt2.GetDouble();
          }
        }
      }
    }
    catch { valid = false; }
    return new SaveSlotInfo(id, level, play, time, valid);
  }
}

public static class SaveSlotFiles
{
  private static bool IsSafeSlotId(string slotId)
  {
    if (string.IsNullOrEmpty(slotId) || slotId.Length > 64)
    {
      return false;
    }

    foreach (var character in slotId)
    {
      if (!char.IsAsciiLetterOrDigit(character) && character != '_' && character != '-')
      {
        return false;
      }
    }
    return true;
  }

  public static string? FindPath(string slotId)
  {
    if (!IsSafeSlotId(slotId))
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

    var bytes = file.GetBuffer((long)file.GetLength());
    var error = DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
    return error == Error.Ok ? bytes : null;
  }

  public static void Restore(string slotId, byte[] bytes)
  {
    if (!IsSafeSlotId(slotId))
    {
      return;
    }

    DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("user://saves"));
    var path = "user://saves/" + slotId + ".json";
    using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
    file?.StoreBuffer(bytes);
  }
}
