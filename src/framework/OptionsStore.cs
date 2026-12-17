namespace Horror.Framework;

using System;
using System.Text.Json;
using Godot;
using Horror.Logic.Options;

/// <summary>
/// Reads and writes <see cref="OptionsSnapshot"/> to <c>user://options.json</c>.
/// </summary>
public sealed class OptionsStore
{
  /// <summary>Default settings file; a caller may point the store elsewhere.</summary>
  public const string DefaultFilePath = "user://options.json";

  private static readonly JsonSerializerOptions JsonOptions = new()
  {
    WriteIndented = true,
  };

  private readonly GameLogger _logger;
  private readonly string _filePath;

  public OptionsStore(GameLogger logger, string? filePath = null)
  {
    _logger = logger;
    _filePath = filePath ?? DefaultFilePath;
  }

  /// <summary>
  /// Reads the settings, or null when the file is there but cannot be read.
  /// Null is not the same as "no file yet": the caller must not write a default
  /// snapshot over a file it could not read, because that turns a recoverable
  /// read failure into permanent loss of the player's settings.
  /// </summary>
  public OptionsSnapshot? Load()
  {
    if (!FileAccess.FileExists(_filePath))
    {
      // First run: defaults are the right answer.
      return new OptionsSnapshot();
    }

    try
    {
      var json = FileAccess.GetFileAsString(_filePath);
      return JsonSerializer.Deserialize<OptionsSnapshot>(json, JsonOptions);
    }
    catch (Exception exception)
    {
      _logger.Error(exception, $"Не удалось прочитать {_filePath} — файл оставлен как есть.");
      return null;
    }
  }

  /// <summary>Writes the snapshot to disk. False means the settings were lost.</summary>
  public bool Save(OptionsSnapshot snapshot)
  {
    try
    {
      var json = JsonSerializer.Serialize(snapshot, JsonOptions);
      using var file = FileAccess.Open(_filePath, FileAccess.ModeFlags.Write);
      if (file is null)
      {
        _logger.Error($"Не удалось открыть {_filePath} для записи.");
        return false;
      }

      file.StoreString(json);
      return true;
    }
    catch (Exception exception)
    {
      _logger.Error(exception, "Не удалось сохранить настройки");
      return false;
    }
  }
}
