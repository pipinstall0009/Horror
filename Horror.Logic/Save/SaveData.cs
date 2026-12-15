namespace Horror.Logic.Save;

using System.Collections.Generic;

/// <summary>
/// Serializable save payload. Kept as a plain POCO so it can be written with
/// System.Text.Json from the framework layer.
/// </summary>
public sealed class SaveData
{
  public int Version { get; set; } = 1;
  public string LevelName { get; set; } = "Level_01";
  public float PlayerX { get; set; }
  public float PlayerY { get; set; }
  public float PlayerZ { get; set; }
  public float PlayerYaw { get; set; }
  public int Health { get; set; } = 100;
  public float Battery { get; set; } = 100f;
  public double PlayedSeconds { get; set; }
  public List<string> Flags { get; set; } = new();
}

/// <summary>Metadata shown in the load menu without reading the full save.</summary>
public sealed class SaveSlotInfo
{
  public string Name { get; set; } = string.Empty;
  public string LevelName { get; set; } = string.Empty;
  public string SavedAt { get; set; } = string.Empty;
  public double PlayedSeconds { get; set; }
}
