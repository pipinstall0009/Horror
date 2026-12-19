namespace Horror.Gameplay.Items;

using Godot;
using Horror.Logic.Content;

/// <summary>
/// Registry of every item definition. Systems look items up by id, so a new item
/// is a catalog entry plus a scene, never a code change.
/// </summary>
[GlobalClass]
public partial class ItemCatalog : Resource
{
  [Export] public Godot.Collections.Array<ItemDefinition> Items { get; set; } = new();

  private ContentIndex<ItemDefinition>? _index;

  [IgnoreMember]
  internal ContentIndex<ItemDefinition> Index => _index ??= new(ResourcePath, Items, item => item.Id);

  public ItemDefinition? Find(string itemId) => Index.Find(new(itemId));

  /// <summary>Display name for an id, falling back to the raw id.</summary>
  public string DisplayName(string itemId) => Find(itemId)?.DisplayName ?? itemId;
}
