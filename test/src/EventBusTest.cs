namespace Horror.Tests;

using System;
using System.Collections.Generic;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Events;
using Shouldly;

/// <summary>Verifies the publish/subscribe hub used to decouple systems.</summary>
public sealed class EventBusTest : TestClass, System.IDisposable
{
  private EventBus _bus = null!;

  public EventBusTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup() => _bus = new EventBus();

  [Cleanup]
  public void Dispose() => _bus.Dispose();

  [Test]
  public void BrokenDiagnosticSinkCannotStopOtherSubscribers()
  {
    _bus.OnHandlerError = (_, _) => throw new InvalidOperationException("sink");
    var received = 0;
    using var broken = _bus.Subscribe<GameEvents.PlayerDied>(_ => throw new InvalidOperationException("handler"));
    using var healthy = _bus.Subscribe<GameEvents.PlayerDied>(_ => received++);
    _bus.Publish(new GameEvents.PlayerDied());
    received.ShouldBe(1);
    using var isolated = new EventBus();
    isolated.OnHandlerError.ShouldBeNull();
  }

  [Test]
  public void PublishReachesSubscribers()
  {
    var received = 0;
    using var subscription = _bus.Subscribe<GameEvents.LevelLoaded>(@event =>
    {
      @event.LevelName.ShouldBe("FamilyHome");
      received++;
    });

    _bus.Publish(new GameEvents.LevelLoaded("FamilyHome"));

    received.ShouldBe(1);
  }

  [Test]
  public void PublishingWithoutSubscribersIsHarmless()
    => Should.NotThrow(() => _bus.Publish(new GameEvents.PlayerDied()));

  [Test]
  public void DisposingTheSubscriptionStopsDelivery()
  {
    var received = 0;
    var subscription = _bus.Subscribe<GameEvents.ItemPickedUp>(_ => received++);

    _bus.Publish(new GameEvents.ItemPickedUp("battery", 1));
    subscription.Dispose();
    _bus.Publish(new GameEvents.ItemPickedUp("battery", 1));

    received.ShouldBe(1);
  }

  [Test]
  public void UnsubscribeRemovesTheHandler()
  {
    var received = 0;

    void countEvent(GameEvents.FlagSet _) => received++;

    _bus.Subscribe<GameEvents.FlagSet>(countEvent);
    _bus.Publish(new GameEvents.FlagSet("a"));

    _bus.Unsubscribe<GameEvents.FlagSet>(countEvent);
    _bus.Publish(new GameEvents.FlagSet("b"));

    received.ShouldBe(1);
  }

  [Test]
  public void DifferentEventTypesAreIndependent()
  {
    var items = 0;
    var kills = 0;

    using var first = _bus.Subscribe<GameEvents.ItemPickedUp>(_ => items++);
    using var second = _bus.Subscribe<GameEvents.EnemyDied>(_ => kills++);

    _bus.Publish(new GameEvents.ItemPickedUp("battery", 1));

    items.ShouldBe(1);
    kills.ShouldBe(0);
  }

  [Test]
  public void PublishingDoesNotAllocate()
  {
    using var subscription = _bus.Subscribe<GameEvents.FlagSet>(_ => { });

    var payload = new GameEvents.FlagSet("warmup");

    // Warm up: the first dispatches pay for JIT and for the generic cast.
    for (var index = 0; index < 64; index++)
    {
      _bus.Publish(payload);
    }

    var before = GC.GetAllocatedBytesForCurrentThread();
    for (var index = 0; index < 1024; index++)
    {
      _bus.Publish(payload);
    }

    var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

    // The handler list used to be copied per publish (list.ToArray()).
    allocated.ShouldBe(0, "publishing must not copy the subscriber list");
  }

  [Test]
  public void AFailingHandlerDoesNotStopTheOthers()
  {
    var previousSink = _bus.OnHandlerError;
    var reported = new List<Exception>();
    var received = 0;

    try
    {
      _bus.OnHandlerError = (exception, _) => reported.Add(exception);

      using var broken = _bus.Subscribe<GameEvents.PlayerDied>(
        _ => throw new InvalidOperationException("этот подписчик сломан"));
      using var healthy = _bus.Subscribe<GameEvents.PlayerDied>(_ => received++);

      Should.NotThrow(() => _bus.Publish(new GameEvents.PlayerDied()));
    }
    finally
    {
      _bus.OnHandlerError = previousSink;
    }

    received.ShouldBe(1, "a broken subscriber must not take the healthy one down with it");
    reported.Count.ShouldBe(1);
    reported[0].ShouldBeOfType<InvalidOperationException>();
  }

  [Test]
  public void ASubscriberMayUnsubscribeWhileAnEventIsDelivered()
  {
    var laterCalls = 0;
    IDisposable? second = null;

    using var first = _bus.Subscribe<GameEvents.FlagSet>(_ => second?.Dispose());
    second = _bus.Subscribe<GameEvents.FlagSet>(_ => laterCalls++);

    // The handler list is replaced rather than mutated, so this cannot throw.
    Should.NotThrow(() => _bus.Publish(new GameEvents.FlagSet("a")));

    var afterFirstEvent = laterCalls;
    _bus.Publish(new GameEvents.FlagSet("b"));

    laterCalls.ShouldBe(afterFirstEvent, "a removed handler must not see later events");
  }

  [Test]
  public void ASubscriberMaySubscribeWhileAnEventIsDelivered()
  {
    var lateCalls = 0;
    IDisposable? late = null;
    var subscribed = false;

    using var first = _bus.Subscribe<GameEvents.FlagSet>(_ =>
    {
      if (subscribed)
      {
        return;
      }

      subscribed = true;
      late = _bus.Subscribe<GameEvents.FlagSet>(_ => lateCalls++);
    });

    _bus.Publish(new GameEvents.FlagSet("a"));
    lateCalls.ShouldBe(0, "the in-flight event was already sampled");

    _bus.Publish(new GameEvents.FlagSet("b"));
    lateCalls.ShouldBe(1);

    late?.Dispose();
  }
}
