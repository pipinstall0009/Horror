namespace Horror.Gameplay.Save;

using System.Linq;
using Horror.Logic.Items;
using Horror.Logic.Save;

/// <summary>Persists the player's inventory as its own save chunk.</summary>
public sealed class InventoryChunkProvider : ISaveChunkProvider
{
  private readonly IInventoryRepo _inventory;

  public InventoryChunkProvider(IInventoryRepo inventory)
  {
    _inventory = inventory;
  }

  public string ChunkId => "inventory";

  public int Order => 40;

  public void Capture(SaveDocument document)
    => document.SetChunk(ChunkId, new InventorySaveChunk
    {
      Items = _inventory.Items.ToList(),
    });

  public void Restore(SaveDocument document)
  {
    var chunk = document.GetChunk<InventorySaveChunk>(ChunkId);
    _inventory.Restore(chunk?.Items ?? new());
  }

  public void ResetForNewGame() => _inventory.Clear();
}
