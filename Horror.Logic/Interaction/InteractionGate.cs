namespace Horror.Logic.Interaction;

using Horror.Logic.Items;
using Horror.Logic.Objectives;

public enum InteractionState { Available, Locked, Completed }

/// <summary>One gate per world object. Stable flags survive scene reconstruction.</summary>
public sealed class InteractionGate(
  IInventoryRepo inventory, IObjectiveRepo objectives, string flag,
  string requiredItem = "", bool singleUse = true)
{
  private bool _busy;
  private bool _used;

  public InteractionState State
  {
    get
    {
      if (_busy || (singleUse && (_used || (flag.Length > 0 && objectives.HasFlag(flag)))))
      {
        return InteractionState.Completed;
      }

      return requiredItem.Length == 0 || inventory.Has(requiredItem)
        ? InteractionState.Available
        : InteractionState.Locked;
    }
  }

  public bool TryUse() => Commit(null, 0);

  public bool TryCollect(string itemId, int amount)
    => !string.IsNullOrWhiteSpace(itemId) && Commit(itemId, amount);

  private bool Commit(string? itemId, int amount)
  {
    if (State != InteractionState.Available)
    {
      return false;
    }

    // Inventory notifications are synchronous and may re-enter this gate.
    _busy = true;
    try
    {
      if (itemId is not null && !inventory.Add(itemId, amount))
      {
        return false;
      }

      _used = true;
      if (flag.Length > 0)
      {
        objectives.SetFlag(flag);
      }

      return true;
    }
    finally
    {
      _busy = false;
    }
  }
}
