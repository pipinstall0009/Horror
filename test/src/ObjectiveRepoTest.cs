namespace Horror.Tests;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Events;
using Horror.Logic.Objectives;
using Horror.Logic.Session;
using Shouldly;

/// <summary>Verifies objective rules, event-driven completion and flag storage.</summary>
public sealed class ObjectiveRepoTest : TestClass, System.IDisposable
{
  private sealed class FakeFlags : ISessionFlags
  {
    private readonly HashSet<string> _flags = new();

    public IReadOnlyCollection<string> All => _flags;

    public bool Has(string flag) => _flags.Contains(flag);

    public void Set(string flag) => _flags.Add(flag);

    public void Clear() => _flags.Clear();
  }

  private EventBus _bus = null!;
  private FakeFlags _flags = null!;
  private ObjectiveRepo _objectives = null!;
  private static readonly string[] KeycardObjectives = ["find_keycard"];
  private static readonly string[] activeIds = new[] { "clear_area" };

  public ObjectiveRepoTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    _bus = new EventBus();
    _flags = new FakeFlags();
    _objectives = new ObjectiveRepo(_bus, _flags);

    _objectives.Register(new ObjectiveInfo(
      "find_keycard", "Найти ключ-карту", "Найти.", EObjectiveState.Inactive, RequiredItemId: "keycard"));
    _objectives.Register(new ObjectiveInfo(
      "clear_area", "Зачистить", "Убить.", EObjectiveState.Inactive, RequiredEnemyKind: "default"));
    _objectives.Register(new ObjectiveInfo(
      "open_door", "Открыть дверь", "Открыть.", EObjectiveState.Inactive, RequiredFlag: "door_opened"));
  }

  [Cleanup]
  public void Dispose()
  {
    _objectives.Dispose();
    _bus.Dispose();
  }

  [Test]
  public void RestoreDoesNotInheritCompletedObjectives()
  {
    _objectives.Restore([], KeycardObjectives);
    _objectives.Restore([], []);
    _objectives.CompletedIds.ShouldBeEmpty();
  }

  [Test]
  public void RegistrationStartsInactive()
    => _objectives.Objectives.Count.ShouldBe(3);

  [Test]
  public void PickingUpTheItemCompletesTheObjective()
  {
    _objectives.Activate("find_keycard");

    _bus.Publish(new GameEvents.ItemPickedUp("keycard", 1));

    _objectives.CompletedIds.ShouldContain("find_keycard");
  }

  [Test]
  public void InactiveObjectivesAreNotCompleted()
  {
    _bus.Publish(new GameEvents.ItemPickedUp("keycard", 1));

    _objectives.CompletedIds.ShouldBeEmpty();
  }

  [Test]
  public void KillingAnEnemyCompletesTheObjective()
  {
    _objectives.Activate("clear_area");

    _bus.Publish(new GameEvents.EnemyDied("default", 0f, 0f, 0f));

    _objectives.CompletedIds.ShouldContain("clear_area");
  }

  [Test]
  public void SettingTheFlagCompletesTheObjective()
  {
    _objectives.Activate("open_door");

    _objectives.SetFlag("door_opened");

    _objectives.HasFlag("door_opened").ShouldBeTrue();
    _objectives.CompletedIds.ShouldContain("open_door");
  }

  [Test]
  public void CompletionRaisesChanged()
  {
    var notifications = new List<string>();
    _objectives.Changed += objective => notifications.Add(objective.Id);

    _objectives.Activate("find_keycard");
    _bus.Publish(new GameEvents.ItemPickedUp("keycard", 1));

    notifications.ShouldContain("find_keycard");
  }

  [Test]
  public void ResetClearsFlagsAndReactivatesAutoObjectives()
  {
    _objectives.Register(new ObjectiveInfo(
      "always", "Всегда", "", EObjectiveState.Inactive, RequiredFlag: "x", AutoActivate: true));

    _objectives.Activate("find_keycard");
    _objectives.SetFlag("door_opened");
    _bus.Publish(new GameEvents.ItemPickedUp("keycard", 1));

    _objectives.ResetAll();

    _objectives.HasFlag("door_opened").ShouldBeFalse();
    _objectives.CompletedIds.ShouldBeEmpty();
    _objectives.ActiveIds.ShouldContain("always");
  }

  [Test]
  public void RestoreAppliesSavedStates()
  {
    _objectives.Restore(activeIds, KeycardObjectives);

    _objectives.ActiveIds.ShouldContain("clear_area");
    _objectives.CompletedIds.ShouldContain("find_keycard");
  }
}
