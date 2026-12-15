namespace Horror.Logic.Save;

/// <summary>Metadata shown in the load menu without reading the full save.</summary>
public sealed class SaveSlotInfo
{
  public string Name { get; set; } = string.Empty;
  public string LevelName { get; set; } = string.Empty;
  public string SavedAt { get; set; } = string.Empty;
  public double PlayedSeconds { get; set; }

  /// <summary>True when a thumbnail image exists for this slot.</summary>
  public bool HasThumbnail { get; set; }
}
