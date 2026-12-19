namespace Horror.Gameplay.Levels;

using System.IO;
using Godot;
using Horror.Logic.Content;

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

  private ContentIndex<LevelDefinition>? _index;
  private ContentIndex<LevelDefinition> Index => _index ??= new(ResourcePath, Levels, level => level.Id);

  public void Validate()
  {
    Index.Require(new(DefaultLevelId), $"{ResourcePath}.DefaultLevelId");
    foreach (var level in Levels)
    {
      if (string.IsNullOrWhiteSpace(level.ScenePath) || !ResourceLoader.Exists(level.ScenePath, "PackedScene"))
      {
        throw new InvalidDataException($"{ResourcePath}[{level.Id}].ScenePath: {level.ScenePath}");
      }
    }
  }

  public string? ResolvePath(string levelId) => Index.Find(new(levelId))?.ScenePath;

  public string DisplayName(string levelId)
    => Index.Find(new(levelId))?.DisplayName is { Length: > 0 } name ? name : levelId;
}
