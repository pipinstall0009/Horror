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
  private const string FilePath = "user://options.json";

  private static readonly JsonSerializerOptions JsonOptions = new()
  {
    WriteIndented = true,
  };

  private readonly GameLogger _logger;

  public OptionsStore(GameLogger logger)
  {
    _logger = logger;
  }

  public OptionsSnapshot Load()
  {
    if (!FileAccess.FileExists(FilePath))
    {
      return new OptionsSnapshot();
    }

    try
    {
      var json = FileAccess.GetFileAsString(FilePath);
      return JsonSerializer.Deserialize<OptionsSnapshot>(json, JsonOptions)
        ?? new OptionsSnapshot();
    }
    catch (Exception exception)
    {
      _logger.Error(exception, "Не удалось прочитать настройки");
      return new OptionsSnapshot();
    }
  }

  public void Save(OptionsSnapshot snapshot)
  {
    try
    {
      var json = JsonSerializer.Serialize(snapshot, JsonOptions);
      using var file = FileAccess.Open(FilePath, FileAccess.ModeFlags.Write);
      if (file is null)
      {
        _logger.Error($"Не удалось открыть {FilePath} для записи.");
        return;
      }

      file.StoreString(json);
    }
    catch (Exception exception)
    {
      _logger.Error(exception, "Не удалось сохранить настройки");
    }
  }
}
