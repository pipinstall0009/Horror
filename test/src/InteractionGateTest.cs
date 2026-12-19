namespace Horror.Tests;

using System;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Gameplay.Save;
using Horror.Logic.Events;
using Horror.Logic.Interaction;
using Horror.Logic.Items;
using Horror.Logic.Objectives;
using Horror.Logic.Save;
using Shouldly;

public sealed class InteractionGateTest : TestClass
{
  public InteractionGateTest(Node scene) : base(scene) { }

  [Test]
  public void LockedDoorRequiresCardAndStaysOpenAfterRestore()
  {
    using var bus = new EventBus();
    using var inventory = new InventoryRepo(bus);
    var session = new SessionChunkProvider();
    using var objectives = new ObjectiveRepo(bus, session);
    var door = new InteractionGate(inventory, objectives, "opened", "keycard");
    door.State.ShouldBe(InteractionState.Locked);
    door.TryUse().ShouldBeFalse();
    objectives.HasFlag("opened").ShouldBeFalse();
    inventory.Add("keycard");
    door.TryUse().ShouldBeTrue();
    door.TryUse().ShouldBeFalse();
    inventory.Has("keycard").ShouldBeTrue();

    var save = new SaveDocument();
    session.Capture(save);
    session.ResetForNewGame();
    session.Restore(save);
    new InteractionGate(inventory, objectives, "opened", "keycard").State
      .ShouldBe(InteractionState.Completed);
  }

  [Test]
  public void RejectedOrReentrantPickupCannotDuplicateOrConsumeTheItem()
  {
    using var bus = new EventBus();
    using var inventory = new InventoryRepo(bus, 1);
    using var objectives = new ObjectiveRepo(bus, new SessionChunkProvider());
    var item = new InteractionGate(inventory, objectives, "collected");
    inventory.Add("battery", int.MaxValue);
    inventory.Add("battery").ShouldBeFalse();
    item.TryCollect("keycard", 1).ShouldBeFalse();
    objectives.HasFlag("collected").ShouldBeFalse();
    inventory.Clear();
    inventory.Changed += _ => item.TryCollect("keycard", 1);
    item.TryCollect("keycard", 1).ShouldBeTrue();
    inventory.Count("keycard").ShouldBe(1);
    new InteractionGate(inventory, objectives, "collected").TryCollect("keycard", 1).ShouldBeFalse();
  }

  [Test]
  public void ProgressionSurvivesRandomOrderAndSceneReentry()
  {
    using var bus = new EventBus();
    using var inventory = new InventoryRepo(bus);
    var session = new SessionChunkProvider();
    using var objectives = new ObjectiveRepo(bus, session);
    for (var seed = 0; seed < 2000; seed++)
    {
      var random = new Random(seed);
      inventory.Clear();
      session.ResetForNewGame();
      for (var step = 0; step < 16; step++)
      {
        if (random.Next(2) == 0)
        {
          new InteractionGate(inventory, objectives, "picked").TryCollect("keycard", 1);
        }
        else
        {
          new InteractionGate(inventory, objectives, "opened", "keycard").TryUse();
        }

        if (objectives.HasFlag("opened") && !inventory.Has("keycard"))
        {
          throw new InvalidOperationException($"Early unlock at seed {seed}, step {step}");
        }
      }

      new InteractionGate(inventory, objectives, "picked").TryCollect("keycard", 1);
      new InteractionGate(inventory, objectives, "opened", "keycard").TryUse();
      inventory.Count("keycard").ShouldBe(1, $"Seed {seed}");
      objectives.HasFlag("opened").ShouldBeTrue($"Seed {seed}");
    }
  }
}
