namespace Horror.Gameplay.Items;

using Godot;

/// <summary>
/// Registry of every item definition. Systems look items up by id, so a new item
/// is a catalog entry plus a scene, never a code change.
/// </summary>
[GlobalClass]
public partial class ItemCatalog : Resource
{
  [Export] public Godot.Collections.Array<ItemDefinition> Items { get; set; } = new();

  public ItemDefinition? Find(string itemId)
  {
    foreach (var item in Items)
    {
      if (item is not null && item.Id == itemId)
      {
        return item;
      }
    }

    return null;
  }

  /// <summary>Display name for an id, falling back to the raw id.</summary>
  public string DisplayName(string itemId) => Find(itemId)?.DisplayName ?? itemId;
}
