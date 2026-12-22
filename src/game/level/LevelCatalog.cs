namespace Horror.Gameplay.Levels;

using System.IO;
using Godot;
using Horror.Logic.Content;

/// <summary>
/// Only registered scenes can be loaded by a session or save file.
/// </summary>
[GlobalClass]
public partial class LevelCatalog : Resource
{
  [Export] public Godot.Collections.Array<LevelDefinition> Levels { get; set; } = new();

  [Export] public string DefaultLevelId { get; set; } = "FamilyHome";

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
