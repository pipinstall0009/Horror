namespace Horror.Logic.Events;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Default <see cref="IEventBus"/>. Handlers are dispatched over a snapshot, so a
/// subscriber may safely unsubscribe (or subscribe) while an event is being
/// delivered.
/// </summary>
public sealed class EventBus : IEventBus
{
  private readonly Dictionary<Type, List<Delegate>> _handlers = new();

  public void Publish<T>(in T @event) where T : struct
  {
    if (!_handlers.TryGetValue(typeof(T), out var list) || list.Count == 0)
    {
      return;
    }

    foreach (var handler in list.ToArray())
    {
      ((Action<T>)handler)(@event);
    }
  }

  public IDisposable Subscribe<T>(Action<T> handler) where T : struct
  {
    ArgumentNullException.ThrowIfNull(handler);

    if (!_handlers.TryGetValue(typeof(T), out var list))
    {
      list = new List<Delegate>();
      _handlers[typeof(T)] = list;
    }

    list.Add(handler);
    return new Subscription(() => Unsubscribe(handler));
  }

  public void Unsubscribe<T>(Action<T> handler) where T : struct
  {
    if (_handlers.TryGetValue(typeof(T), out var list))
    {
      list.Remove(handler);
    }
  }

  public void Dispose() => _handlers.Clear();

  private sealed class Subscription : IDisposable
  {
    private readonly Action _onDispose;
    private bool _disposed;

    public Subscription(Action onDispose) => _onDispose = onDispose;

    public void Dispose()
    {
      if (_disposed)
      {
        return;
      }

      _disposed = true;
      _onDispose();
    }
  }
}
