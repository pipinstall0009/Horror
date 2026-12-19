namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Events;
using Horror.Logic.Items;
using Shouldly;

/// <summary>Verifies inventory stacking rules and event publication.</summary>
public sealed class InventoryRepoTest : TestClass, System.IDisposable
{
  private EventBus _bus = null!;
  private InventoryRepo _inventory = null!;

  public InventoryRepoTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    _bus = new EventBus();
    _inventory = new InventoryRepo(_bus, capacity: 2);
  }

  [Cleanup]
  public void Dispose()
  {
    _inventory.Dispose();
    _bus.Dispose();
  }

  [Test]
  public void InvalidStacksAreRejectedBeforeMutation()
  {
    using var inventory = new InventoryRepo(_bus, 2, _ => 2);
    inventory.Add("a", 2).ShouldBeTrue();
    inventory.Add("a").ShouldBeFalse();
    inventory.Remove("a", 3).ShouldBeFalse();
    Should.Throw<System.IO.InvalidDataException>(() => inventory.Restore([new("b", 3)]));
    Should.Throw<System.IO.InvalidDataException>(() => inventory.Restore([new("b", 1), new("b", 1)]));
    Should.Throw<System.IO.InvalidDataException>(() => inventory.Restore([new("b", 1), new("c", 1), new("d", 1)]));
    inventory.Count("a").ShouldBe(2);
  }

  [Test]
  public void StartsEmpty()
  {
    _inventory.Items.Count.ShouldBe(0);
    _inventory.Has("battery").ShouldBeFalse();
  }

  [Test]
  public void AddingCreatesAStack()
  {
    _inventory.Add("battery", 2).ShouldBeTrue();

    _inventory.Count("battery").ShouldBe(2);
    _inventory.Items.Count.ShouldBe(1);
  }

  [Test]
  public void AddingTheSameItemStacks()
  {
    _inventory.Add("battery", 1);
    _inventory.Add("battery", 2);

    _inventory.Count("battery").ShouldBe(3);
    _inventory.Items.Count.ShouldBe(1);
  }

  [Test]
  public void CapacityLimitsDistinctStacks()
  {
    _inventory.Add("battery", 1).ShouldBeTrue();
    _inventory.Add("keycard", 1).ShouldBeTrue();
    _inventory.Add("medkit", 1).ShouldBeFalse();

    _inventory.Items.Count.ShouldBe(2);
  }

  [Test]
  public void RemovingEmptiesTheStack()
  {
    _inventory.Add("battery", 2);

    _inventory.Remove("battery", 1).ShouldBeTrue();
    _inventory.Count("battery").ShouldBe(1);

    _inventory.Remove("battery", 1).ShouldBeTrue();
    _inventory.Has("battery").ShouldBeFalse();
    _inventory.Items.Count.ShouldBe(0);
  }

  [Test]
  public void RemovingWhatIsNotThereFails()
    => _inventory.Remove("battery", 1).ShouldBeFalse();

  [Test]
  public void AddingPublishesItemPickedUp()
  {
    var received = 0;
    using var subscription = _bus.Subscribe<GameEvents.ItemPickedUp>(@event =>
    {
      received++;
      @event.ItemId.ShouldBe("battery");
    });

    _inventory.Add("battery", 3);

    received.ShouldBe(1);
  }

  [Test]
  public void RestoreReplacesContents()
  {
    _inventory.Add("battery", 1);

    _inventory.Restore(new[] { new ItemStack("keycard", 4) });

    _inventory.Items.Count.ShouldBe(1);
    _inventory.Count("keycard").ShouldBe(4);
    _inventory.Has("battery").ShouldBeFalse();
  }
}
