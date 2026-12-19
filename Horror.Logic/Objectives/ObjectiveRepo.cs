namespace Horror.Logic.Objectives;

using System;
using System.Collections.Generic;
using System.Linq;
using Horror.Logic.Events;
using Horror.Logic.Session;

public enum EObjectiveState
{
  Inactive,
  Active,
  Completed,
  Failed,
}

/// <summary>
/// One objective and its completion rule. A rule references an item id, an enemy
/// kind or a session flag; whichever is set decides what completes it.
/// </summary>
public sealed record ObjectiveInfo(
  string Id,
  string Title,
  string Description,
  EObjectiveState State,
  string? RequiredItemId = null,
  string? RequiredEnemyKind = null,
  string? RequiredFlag = null,
  bool AutoActivate = false
);

/// <summary>
/// Tracks objectives and completes them from gameplay events. Subscribing to the
/// event bus means pickups, kills and flags can satisfy objectives without the
/// systems that emit them knowing that objectives exist.
/// </summary>
public interface IObjectiveRepo : IDisposable
{
  event Action<ObjectiveInfo>? Changed;

  IReadOnlyList<ObjectiveInfo> Objectives { get; }

  void Register(ObjectiveInfo objective);

  void Activate(string id);

  void Complete(string id);

  void SetFlag(string flag);

  bool HasFlag(string flag);

  void ResetAll();

  IReadOnlyList<string> ActiveIds { get; }

  IReadOnlyList<string> CompletedIds { get; }

  void Restore(IEnumerable<string> activeIds, IEnumerable<string> completedIds);
}

public sealed class ObjectiveRepo : IObjectiveRepo
{
  private readonly Dictionary<string, ObjectiveInfo> _objectives = new(StringComparer.Ordinal);
  private readonly List<string> _order = new();
  private readonly List<IDisposable> _subscriptions = new();
  private readonly IEventBus _events;
  private readonly ISessionFlags _flags;

  public ObjectiveRepo(IEventBus events, ISessionFlags flags)
  {
    _events = events;
    _flags = flags;

    _subscriptions.Add(events.Subscribe<GameEvents.ItemPickedUp>(OnItemPickedUp));
    _subscriptions.Add(events.Subscribe<GameEvents.EnemyDied>(OnEnemyDied));
  }

  public event Action<ObjectiveInfo>? Changed;

  public IReadOnlyList<ObjectiveInfo> Objectives
    => _order.Select(id => _objectives[id]).ToList();

  public IReadOnlyList<string> ActiveIds
    => _order.Where(id => _objectives[id].State == EObjectiveState.Active).ToList();

  public IReadOnlyList<string> CompletedIds
    => _order.Where(id => _objectives[id].State == EObjectiveState.Completed).ToList();

  public void Register(ObjectiveInfo objective)
  {
    if (string.IsNullOrEmpty(objective.Id))
    {
      return;
    }

    if (!_objectives.ContainsKey(objective.Id))
    {
      _order.Add(objective.Id);
    }

    _objectives[objective.Id] = objective;
  }

  public void Activate(string id) => Transition(id, EObjectiveState.Active);

  public void Complete(string id) => Transition(id, EObjectiveState.Completed);

  public void SetFlag(string flag)
  {
    if (string.IsNullOrEmpty(flag))
    {
      return;
    }

    _flags.Set(flag);
    _events.Publish(new GameEvents.FlagSet(flag));
    EvaluateFlag(flag);
  }

  public bool HasFlag(string flag) => _flags.Has(flag);

  public void ResetAll()
  {
    _flags.Clear();

    foreach (var id in _order)
    {
      _objectives[id] = _objectives[id] with
      {
        // Auto-activating objectives are active again for a fresh run.
        State = _objectives[id].AutoActivate ? EObjectiveState.Active : EObjectiveState.Inactive,
      };
    }

    Changed?.Invoke(default!);
  }

  public void Restore(IEnumerable<string> activeIds, IEnumerable<string> completedIds)
  {
    foreach (var id in _order)
    {
      if (_objectives[id].State == EObjectiveState.Completed)
      {
        continue;
      }

      _objectives[id] = _objectives[id] with { State = EObjectiveState.Inactive };
    }

    foreach (var id in activeIds)
    {
      if (_objectives.TryGetValue(id, out var value))
      {
        _objectives[id] = value with { State = EObjectiveState.Active };
      }
    }

    foreach (var id in completedIds)
    {
      if (_objectives.TryGetValue(id, out var value))
      {
        _objectives[id] = value with { State = EObjectiveState.Completed };
      }
    }

    Changed?.Invoke(default!);
  }

  public void Dispose()
  {
    foreach (var subscription in _subscriptions)
    {
      subscription.Dispose();
    }

    _subscriptions.Clear();
    Changed = null;
    GC.SuppressFinalize(this);
  }

  private void Transition(string id, EObjectiveState state)
  {
    if (!_objectives.TryGetValue(id, out var objective) || objective.State == state)
    {
      return;
    }

    var updated = objective with { State = state };
    _objectives[id] = updated;

    _events.Publish(new GameEvents.ObjectiveChanged(id, state.ToString()));
    Changed?.Invoke(updated);
  }

  private void OnItemPickedUp(GameEvents.ItemPickedUp @event)
  {
    foreach (var objective in ActiveMatching(rule => rule.RequiredItemId == @event.ItemId))
    {
      Complete(objective.Id);
    }
  }

  private void OnEnemyDied(GameEvents.EnemyDied @event)
  {
    foreach (var objective in ActiveMatching(rule => rule.RequiredEnemyKind == @event.Kind))
    {
      Complete(objective.Id);
    }
  }

  private void EvaluateFlag(string flag)
  {
    foreach (var objective in ActiveMatching(rule => rule.RequiredFlag == flag))
    {
      Complete(objective.Id);
    }
  }

  private List<ObjectiveInfo> ActiveMatching(Func<ObjectiveInfo, bool> predicate)
    => Objectives
      .Where(objective => objective.State == EObjectiveState.Active)
      .Where(objective => objective.RequiredItemId is not null
        || objective.RequiredEnemyKind is not null
        || objective.RequiredFlag is not null)
      .Where(predicate)
      .ToList();
}
