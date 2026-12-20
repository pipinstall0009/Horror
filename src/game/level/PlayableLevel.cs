namespace Horror.Gameplay.Levels;

using Godot;

/// <summary>Levels can supply a player variant without changing the global spawn path.</summary>
public sealed partial class PlayableLevel : Node3D
{
  [Export] public PackedScene? PlayerTemplate { get; set; }
}
