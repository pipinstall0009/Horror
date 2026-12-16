namespace Horror.Gameplay.Objectives;

using Godot;

/// <summary>Data-driven list of the objectives available in the game.</summary>
[GlobalClass]
public partial class ObjectiveCatalog : Resource
{
  [Export] public Godot.Collections.Array<ObjectiveDefinition> Objectives { get; set; } = new();
}
