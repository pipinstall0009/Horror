namespace Horror.Gameplay.Levels;

using System;
using Godot;

/// <summary>
/// Data-driven list of levels. Adding a level is a new entry here (plus its
/// scene file), not a code change: the world resolves the scene path from the
/// catalog and falls back to the <c>res://src/game/level/&lt;id&gt;.tscn</c>
/// convention for anything not listed, so old ids keep working.
/// </summary>
[GlobalClass]
public partial class LevelCatalog : Resource
{
  public const string ConventionRoot = "res://src/game/level";

  [Export] public Godot.Collections.Array<LevelDefinition> Levels { get; set; } = new();

  [Export] public string DefaultLevelId { get; set; } = "Level_01";

  /// <summary>Resolves a level id to a scene path, or null when unknown.</summary>
  public string? ResolvePath(string levelId)
  {
    foreach (var level in Levels)
    {
      if (level is not null && string.Equals(level.Id, levelId, StringComparison.Ordinal))
      {
        return level.ScenePath;
      }
    }

    return null;
  }

  /// <summary>Human-readable name for menus, falling back to the id.</summary>
  public string DisplayName(string levelId)
  {
    foreach (var level in Levels)
    {
      if (level is not null && string.Equals(level.Id, levelId, StringComparison.Ordinal))
      {
        return string.IsNullOrEmpty(level.DisplayName) ? level.Id : level.DisplayName;
      }
    }

    return levelId;
  }
}
