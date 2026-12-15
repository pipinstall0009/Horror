namespace Horror.Framework;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using Horror.Logic.Save;
/// <summary>
/// JSON save slots stored under <c>user://saves</c>. Mirrors the multi-slot
/// approach of <c>Yolk.Data</c> but keeps the serialization in the framework
/// layer so the logic layer stays engine-free.
/// </summary>
public sealed class SaveManager
{
  public const string AutosaveSlot = "autosave";
  public const string QuicksaveSlot = "quicksave";

  private static readonly JsonSerializerOptions JsonOptions = new()
  {
    WriteIndented = true,
  };

  private readonly GameLogger _logger;
  private readonly string _root;

  public SaveManager(GameLogger logger)
  {
    _logger = logger;
    _root = ProjectSettings.GlobalizePath("user://saves");
    Directory.CreateDirectory(_root);
  }

  public bool Exists(string slot) => File.Exists(PathFor(slot));

  public void Write(string slot, SaveData data)
  {
    try
    {
      Directory.CreateDirectory(_root);
      File.WriteAllText(PathFor(slot), JsonSerializer.Serialize(data, JsonOptions));
      _logger.Log($"Saved slot '{slot}'.");
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Failed to write save '{slot}'");
    }
  }

  public SaveData? Read(string slot)
  {
    var path = PathFor(slot);
    if (!File.Exists(path))
    {
      _logger.Log($"Save slot '{slot}' does not exist.");
      return null;
    }

    try
    {
      return JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path), JsonOptions);
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Failed to read save '{slot}'");
      return null;
    }
  }

  public void Delete(string slot)
  {
    var path = PathFor(slot);
    if (!File.Exists(path))
    {
      return;
    }

    try
    {
      File.Delete(path);
      _logger.Log($"Deleted save slot '{slot}'.");
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Failed to delete save '{slot}'");
    }
  }

  public IReadOnlyList<SaveSlotInfo> List()
  {
    if (!Directory.Exists(_root))
    {
      return Array.Empty<SaveSlotInfo>();
    }

    return Directory
      .EnumerateFiles(_root, "*.json")
      .Select(path => new FileInfo(path))
      .OrderByDescending(file => file.LastWriteTimeUtc)
      .Select(file => new SaveSlotInfo
      {
        Name = Path.GetFileNameWithoutExtension(file.Name),
        LevelName = TryReadLevel(file.FullName),
        SavedAt = file.LastWriteTime.ToString("yyyy-MM-dd HH:mm"),
        PlayedSeconds = 0d,
      })
      .ToList();
  }

  private static string TryReadLevel(string path)
  {
    try
    {
      var data = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path), JsonOptions);
      return data?.LevelName ?? string.Empty;
    }
    catch
    {
      return string.Empty;
    }
  }

  private string PathFor(string slot)
  {
    // Slot names come from user input (menus, console), so strip anything that
    // could escape the save directory.
    var safe = string.Concat(slot.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
    if (string.IsNullOrEmpty(safe))
    {
      safe = "save";
    }

    return Path.Combine(_root, $"{safe}.json");
  }
}
