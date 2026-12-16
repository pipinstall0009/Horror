namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Events;
using Shouldly;

/// <summary>Verifies the publish/subscribe hub used to decouple systems.</summary>
public class EventBusTest : TestClass
{
  private EventBus _bus = null!;

  public EventBusTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup() => _bus = new EventBus();

  [Cleanup]
  public void Cleanup() => _bus.Dispose();

  [Test]
  public void PublishReachesSubscribers()
  {
    var received = 0;
    using var subscription = _bus.Subscribe<GameEvents.LevelLoaded>(@event =>
    {
      @event.LevelName.ShouldBe("Level_01");
      received++;
    });

    _bus.Publish(new GameEvents.LevelLoaded("Level_01"));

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

    void Handler(GameEvents.FlagSet _) => received++;

    _bus.Subscribe<GameEvents.FlagSet>(Handler);
    _bus.Publish(new GameEvents.FlagSet("a"));

    _bus.Unsubscribe<GameEvents.FlagSet>(Handler);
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
}
