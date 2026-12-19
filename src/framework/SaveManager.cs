namespace Horror.Framework;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using Horror.Logic.Save;

/// <summary>
/// JSON save slots stored under <c>user://saves</c> using the chunked
/// <see cref="SaveDocument"/> format. Old flat (v1) files are detected and
/// upgraded on load, so pre-chunk saves keep working.
/// </summary>
public sealed class SaveManager
{
  public const string AutosaveSlot = "autosave";
  public const string QuicksaveSlot = "quicksave";

  /// <summary>Extension of the staging file a write is assembled in.</summary>
  public const string TempSuffix = ".tmp";

  private static readonly JsonSerializerOptions JsonOptions = new()
  {
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
  };

  private readonly GameLogger _logger;
  private readonly string _root;
  private readonly string _thumbnailRoot;

  public SaveManager(GameLogger logger)
  {
    _logger = logger;
    _root = ProjectSettings.GlobalizePath("user://saves");
    _thumbnailRoot = Path.Combine(_root, "thumbnails");
    Directory.CreateDirectory(_root);
    Directory.CreateDirectory(_thumbnailRoot);
  }

  public bool Exists(string slot) => File.Exists(PathFor(slot));

  public bool HasThumbnail(string slot) => File.Exists(ThumbnailPathFor(slot));

  public void Write(string slot, SaveDocument document)
  {
    try
    {
      Directory.CreateDirectory(_root);
      document.SavedAt = DateTime.Now;

      var path = PathFor(slot);
      var staging = path + TempSuffix;

      // Build the file beside its final name, then swap it in. A crash, a full disk
      // or a killed process can then never leave a half-written slot standing where
      // a good save used to be.
      File.WriteAllText(staging, JsonSerializer.Serialize(document, JsonOptions));
      File.Move(staging, path, overwrite: true);

      _logger.Log($"Сохранение '{slot}' записано.");
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Не удалось записать сохранение '{slot}'");
    }
  }

  public SaveDocument? Read(string slot)
  {
    var path = PathFor(slot);
    if (!File.Exists(path))
    {
      _logger.Log($"Сохранение '{slot}' не найдено.");
      return null;
    }

    try
    {
      var json = File.ReadAllText(path);
      return ReadDocument(json);
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Не удалось прочитать сохранение '{slot}'");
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
      File.Delete(path + TempSuffix);
      DeleteThumbnail(slot);
      _logger.Log($"Сохранение '{slot}' удалено.");
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Не удалось удалить сохранение '{slot}'");
    }
  }

  /// <summary>Stores a PNG thumbnail next to the save file.</summary>
  public void WriteThumbnail(string slot, Image image)
  {
    try
    {
      Directory.CreateDirectory(_thumbnailRoot);
      image.SavePng(ThumbnailPathFor(slot));
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Не удалось сохранить превью '{slot}'");
    }
  }

  /// <summary>Loads a slot thumbnail or returns null when missing.</summary>
  public Texture2D? ReadThumbnail(string slot)
  {
    var path = ThumbnailPathFor(slot);
    if (!File.Exists(path))
    {
      return null;
    }

    var image = new Image();
    if (image.Load(path) != Error.Ok)
    {
      return null;
    }

    return ImageTexture.CreateFromImage(image);
  }

  public void DeleteThumbnail(string slot)
  {
    try
    {
      var path = ThumbnailPathFor(slot);
      if (File.Exists(path))
      {
        File.Delete(path);
      }
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Не удалось удалить превью '{slot}'");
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
      .Select(file =>
      {
        var slot = Path.GetFileNameWithoutExtension(file.Name);
        SaveDocument? document = null;
        try
        {
          document = ReadDocument(File.ReadAllText(file.FullName));
        }
        catch
        {
          // Unreadable saves still appear in the list with what we have.
        }

        return new SaveSlotInfo
        {
          Name = slot,
          LevelName = document?.GetChunk<WorldSaveChunk>("world")?.LevelName ?? string.Empty,
          SavedAt = file.LastWriteTime.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.CurrentCulture),
          PlayedSeconds = document?.GetChunk<SessionSaveChunk>("session")?.PlayedSeconds ?? 0d,
          HasThumbnail = HasThumbnail(slot),
        };
      })
      .ToList();
  }

  private SaveDocument? ReadDocument(string json)
  {
    var document = JsonSerializer.Deserialize<SaveDocument>(json, JsonOptions);
    if (document is null)
    {
      return null;
    }

    if (document.Version == 1)
    {
      var upgraded = ReadLegacyV1(json);
      if (upgraded is null)
      {
        // A v1 file we cannot read must not turn into an empty save: that would
        // look like a successful load and silently discard the player's progress.
        _logger.Warn("Сохранение версии 1 повреждено — слот не загружен.");
        return null;
      }

      document = upgraded;
    }

    return SaveMigrations.Upgrade(document);
  }

  /// <summary>
  /// Parses a legacy flat v1 payload and stores it under the "legacy" chunk so
  /// <see cref="SaveMigrations"/> can upgrade it into chunks.
  /// </summary>
  private static SaveDocument? ReadLegacyV1(string json)
  {
    try
    {
      using var payload = JsonDocument.Parse(json);
      var legacy = payload.RootElement.Deserialize<SaveMigrations.LegacySaveV1>(JsonOptions);
      if (legacy is null)
      {
        return null;
      }

      var document = new SaveDocument { Version = 1, SavedAt = legacy.SavedAt };
      document.Chunks["legacy"] = JsonSerializer.SerializeToElement(legacy);
      return document;
    }
    catch
    {
      return null;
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

  private string ThumbnailPathFor(string slot)
  {
    var safe = string.Concat(slot.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
    if (string.IsNullOrEmpty(safe))
    {
      safe = "save";
    }

    return Path.Combine(_thumbnailRoot, $"{safe}.png");
  }

}
