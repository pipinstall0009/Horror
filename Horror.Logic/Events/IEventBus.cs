namespace Horror.Logic.Events;

using System;

/// <summary>
/// Typed publish/subscribe hub. Systems talk to each other through events instead
/// of reaching into each other's nodes, so adding a new listener never means
/// editing the publisher.
/// </summary>
public interface IEventBus : IDisposable
{
  void Publish<T>(in T @event) where T : struct;

  /// <summary>Subscribes and returns a handle that unsubscribes on dispose.</summary>
  IDisposable Subscribe<T>(Action<T> handler) where T : struct;

  void Unsubscribe<T>(Action<T> handler) where T : struct;
}
