namespace Horror.Gameplay.Levels;

using Godot;

/// <summary>One entry of the <see cref="LevelCatalog"/>.</summary>
[GlobalClass]
public partial class LevelDefinition : Resource
{
  [Export] public string Id { get; set; } = string.Empty;

  [Export(PropertyHint.File, "*.tscn")] public string ScenePath { get; set; } = string.Empty;

  [Export] public string DisplayName { get; set; } = string.Empty;
}
