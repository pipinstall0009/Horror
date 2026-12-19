namespace Horror.Logic.Events;

using System;
using System.Collections.Generic;

/// <summary>
/// Default <see cref="IEventBus"/>.
/// <para>
/// Handlers are read from an immutable snapshot array that is replaced on subscribe
/// and unsubscribe, never mutated. Publishing therefore allocates nothing, and a
/// subscriber may subscribe or unsubscribe while an event is being delivered.
/// </para>
/// <para>
/// One failing handler must not stop the others, so each call is isolated: the
/// exception goes to <see cref="OnHandlerError"/> and dispatch continues. That hook
/// exists because the logic layer has no logger by design (see <c>AGENTS.md</c>
/// rule 1) — the engine side points it at the game log at boot. With no sink set the
/// failure is written to <see cref="Console.Error"/>, so it is never silent.
/// </para>
/// </summary>
public sealed class EventBus : IEventBus
{
  /// <summary>
  /// Called with the exception and the event type when a handler throws. Set once by
  /// the framework layer at boot.
  /// </summary>
  public Action<Exception, Type>? OnHandlerError { get; set; }

  private readonly Dictionary<Type, Delegate[]> _handlers = new();

  public void Publish<T>(in T @event) where T : struct
  {
    if (!_handlers.TryGetValue(typeof(T), out var handlers))
    {
      return;
    }

    for (var index = 0; index < handlers.Length; index++)
    {
      try
      {
        ((Action<T>)handlers[index])(@event);
      }
      catch (Exception exception)
      {
        Report(exception, typeof(T));
      }
    }
  }

  public IDisposable Subscribe<T>(Action<T> handler) where T : struct
  {
    ArgumentNullException.ThrowIfNull(handler);

    var handlers = _handlers.TryGetValue(typeof(T), out var existing)
      ? existing
      : Array.Empty<Delegate>();

    var next = new Delegate[handlers.Length + 1];
    Array.Copy(handlers, next, handlers.Length);
    next[^1] = handler;
    _handlers[typeof(T)] = next;

    return new Subscription(() => Unsubscribe(handler));
  }

  public void Unsubscribe<T>(Action<T> handler) where T : struct
  {
    if (!_handlers.TryGetValue(typeof(T), out var handlers))
    {
      return;
    }

    var index = Array.IndexOf(handlers, (Delegate)handler);
    if (index < 0)
    {
      return;
    }

    var next = new Delegate[handlers.Length - 1];
    Array.Copy(handlers, next, index);
    Array.Copy(handlers, index + 1, next, index, handlers.Length - index - 1);
    _handlers[typeof(T)] = next;
  }

  public void Dispose()
  {
    OnHandlerError = null;
    _handlers.Clear();
  }

  private void Report(Exception exception, Type eventType)
  {
    var sink = OnHandlerError;
    if (sink is not null)
    {
      try
      {
        sink(exception, eventType);
        return;
      }
      catch (Exception reportingFailure)
      {
        Console.Error.WriteLine($"[EventBus] Error sink failed: {reportingFailure.Message}");
      }
    }

    Console.Error.WriteLine(
      $"[EventBus] Обработчик события {eventType.Name} упал: {exception}"
    );
  }

  private sealed class Subscription : IDisposable
  {
    private readonly Action _onDispose;
    private bool _disposed;

    public Subscription(Action onDispose)
    {
      _onDispose = onDispose;
    }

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
