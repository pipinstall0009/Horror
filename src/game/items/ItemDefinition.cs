namespace Horror.Gameplay.Items;

using Godot;

/// <summary>Display data for one item. Pure content: no behaviour, no state.</summary>
[GlobalClass]
public partial class ItemDefinition : Resource
{
  [Export] public string Id { get; set; } = string.Empty;

  [Export] public string DisplayName { get; set; } = string.Empty;

  [Export] public string Description { get; set; } = string.Empty;

  [Export] public int MaxStack { get; set; } = 1;

  [Export] public Texture2D? Icon { get; set; }
}
