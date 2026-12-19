namespace Horror.Logic.Items;

using System;
using System.Collections.Generic;
using System.IO;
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
  private readonly Func<string, int>? _limit;

  public InventoryRepo(IEventBus events, int capacity = 8, Func<string, int>? limit = null)
  {
    _events = events;
    _limit = limit;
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
    if (amount <= 0 || string.IsNullOrWhiteSpace(itemId) || amount > Limit(itemId) - Count(itemId))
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

    if (amount > _items[index].Amount)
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

  private int Limit(string id) => _limit?.Invoke(id) ?? int.MaxValue;

  public void Restore(IEnumerable<ItemStack> items)
  {
    var validated = new List<ItemStack>();
    var seen = new HashSet<string>(StringComparer.Ordinal);
    foreach (var stack in items)
    {
      if (validated.Count >= Capacity || string.IsNullOrWhiteSpace(stack.ItemId) ||
          stack.Amount <= 0 || stack.Amount > Limit(stack.ItemId) || !seen.Add(stack.ItemId))
      {
        throw new InvalidDataException($"Invalid inventory stack: {stack}");
      }

      validated.Add(stack);
    }

    _items.Clear();
    _items.AddRange(validated);
    Changed?.Invoke(default);
  }

  public void Dispose()
  {
    Changed = null;
    GC.SuppressFinalize(this);
  }
}
