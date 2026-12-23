namespace Horror.Tests;

using Godot;
using Horror.Gameplay;

public sealed partial class CharacterLab : Node3D
{
  public override void _Process(double delta)
  {
    if (GetTree().GetFirstNodeInGroup("player") is Player { InputEnabled: true } player)
    {
      player.GetNode<PlayerVisual>("Visual").SetPreview(true);
      SetProcess(false);
    }
  }
}
