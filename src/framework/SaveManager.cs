namespace Horror.Framework;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

  private readonly TimeProvider _clock;
  private readonly GameLogger _logger;
  private readonly string _root;
  private readonly string _thumbnailRoot;

  public SaveManager(GameLogger logger, TimeProvider? clock = null)
  {
    _clock = clock ?? TimeProvider.System;
    _logger = logger;
    _root = ProjectSettings.GlobalizePath("user://saves");
    _thumbnailRoot = Path.Combine(_root, "thumbnails");
    Directory.CreateDirectory(_root);
    Directory.CreateDirectory(_thumbnailRoot);
  }

  public bool Exists(string slot) => SaveSlotId.IsValid(slot) && File.Exists(PathFor(slot));

  public bool HasThumbnail(string slot) => SaveSlotId.IsValid(slot) && File.Exists(ThumbnailPathFor(slot));

  public bool Write(string slot, SaveDocument document)
  {
    if (!SaveSlotId.IsValid(slot))
    {
      return false;
    }

    try
    {
      Directory.CreateDirectory(_root);
      document.SavedAt = _clock.GetLocalNow().DateTime;

      var path = PathFor(slot);
      var staging = path + TempSuffix;

      // Build the file beside its final name, then swap it in. A crash, a full disk
      // or a killed process can then never leave a half-written slot standing where
      // a good save used to be.
      File.WriteAllText(staging, SaveCodec.Encode(document));
      File.Move(staging, path, overwrite: true);

      _logger.Log($"Сохранение '{slot}' записано.");
      return true;
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Не удалось записать сохранение '{slot}'");
      return false;
    }
  }

  public SaveDocument? Read(string slot)
  {
    if (!SaveSlotId.IsValid(slot))
    {
      return null;
    }

    var path = PathFor(slot);
    if (!File.Exists(path))
    {
      _logger.Log($"Сохранение '{slot}' не найдено.");
      return null;
    }

    try
    {
      var json = File.ReadAllText(path);
      return SaveCodec.Decode(json);
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Не удалось прочитать сохранение '{slot}'");
      return null;
    }
  }

  public void Delete(string slot)
  {
    if (!SaveSlotId.IsValid(slot))
    {
      return;
    }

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
    if (!SaveSlotId.IsValid(slot))
    {
      return;
    }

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
    if (!SaveSlotId.IsValid(slot))
    {
      return null;
    }

    var path = ThumbnailPathFor(slot);
    if (!File.Exists(path))
    {
      return null;
    }

    using var image = new Image();
    if (image.Load(path) != Error.Ok)
    {
      return null;
    }

    return ImageTexture.CreateFromImage(image);
  }

  public void DeleteThumbnail(string slot)
  {
    if (!SaveSlotId.IsValid(slot))
    {
      return;
    }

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
          document = SaveCodec.Decode(File.ReadAllText(file.FullName));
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

  private string PathFor(string slot) => Path.Combine(_root, $"{slot}.json");

  private string ThumbnailPathFor(string slot) => Path.Combine(_thumbnailRoot, $"{slot}.png");
}
