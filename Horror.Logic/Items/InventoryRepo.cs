namespace Horror.Logic.Items;

using System;
using System.Collections.Generic;
using System.Linq;
using Horror.Logic.Events;

/// <summary>One stack of items in the inventory.</summary>
public readonly record struct ItemStack(string ItemId, int Amount);

/// <summary>
/// Player inventory. Only ids and counts live here; display data comes from the
/// item catalog in the framework layer, so the logic layer stays engine-free.
/// Adding a new pickup never touches this class.
/// </summary>
public interface IInventoryRepo : IDisposable
{
  event Action<ItemStack>? Changed;

  IReadOnlyList<ItemStack> Items { get; }

  int Capacity { get; }

  int Count(string itemId);

  bool Has(string itemId);

  bool Add(string itemId, int amount = 1);

  bool Remove(string itemId, int amount = 1);

  void Clear();

  void Restore(IEnumerable<ItemStack> items);
}

public sealed class InventoryRepo : IInventoryRepo
{
  private readonly List<ItemStack> _items = new();
  private readonly IEventBus _events;

  public InventoryRepo(IEventBus events, int capacity = 8)
  {
    _events = events;
    Capacity = Math.Max(capacity, 1);
  }

  public event Action<ItemStack>? Changed;

  public IReadOnlyList<ItemStack> Items => _items;

  public int Capacity { get; }

  public int Count(string itemId)
  {
    foreach (var stack in _items)
    {
      if (stack.ItemId == itemId)
      {
        return stack.Amount;
      }
    }

    return 0;
  }

  public bool Has(string itemId) => Count(itemId) > 0;

  public bool Add(string itemId, int amount = 1)
  {
    if (amount <= 0 || string.IsNullOrEmpty(itemId))
    {
      return false;
    }

    var index = _items.FindIndex(stack => stack.ItemId == itemId);
    if (index >= 0)
    {
      if (amount > int.MaxValue - _items[index].Amount)
      {
        return false;
      }

      _items[index] = _items[index] with { Amount = _items[index].Amount + amount };
    }
    else
    {
      if (_items.Count >= Capacity)
      {
        return false;
      }

      _items.Add(new ItemStack(itemId, amount));
    }

    _events.Publish(new GameEvents.ItemPickedUp(itemId, amount));
    Changed?.Invoke(new ItemStack(itemId, amount));
    return true;
  }

  public bool Remove(string itemId, int amount = 1)
  {
    if (amount <= 0)
    {
      return false;
    }

    var index = _items.FindIndex(stack => stack.ItemId == itemId);
    if (index < 0)
    {
      return false;
    }

    var remaining = _items[index].Amount - amount;
    if (remaining > 0)
    {
      _items[index] = _items[index] with { Amount = remaining };
    }
    else
    {
      _items.RemoveAt(index);
    }

    _events.Publish(new GameEvents.ItemRemoved(itemId, amount));
    Changed?.Invoke(new ItemStack(itemId, amount));
    return true;
  }

  public void Clear()
  {
    _items.Clear();
    Changed?.Invoke(default);
  }

  public void Restore(IEnumerable<ItemStack> items)
  {
    _items.Clear();
    _items.AddRange(items.Where(stack => stack.Amount > 0 && !string.IsNullOrEmpty(stack.ItemId)));
    Changed?.Invoke(default);
  }

  public void Dispose()
  {
    Changed = null;
    GC.SuppressFinalize(this);
  }
}
