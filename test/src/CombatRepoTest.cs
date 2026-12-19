namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Combat;
using Shouldly;

/// <summary>
/// The player's loadout: slots, per-weapon ammo, spread bookkeeping and the guard
/// timer. The tricky part this pins down is restoring a save that was read before
/// the player existed.
/// </summary>
public sealed class CombatRepoTest : TestClass, System.IDisposable
{
  private CombatRepo _repo = null!;

  public CombatRepoTest(Node testScene) : base(testScene) { }

  private static WeaponStats Gun(string id, int magazine = 6, int reserve = 12) => new()
  {
    Id = id,
    DisplayName = id,
    Mode = EFireMode.Semi,
    MagazineSize = magazine,
    ReserveAmmo = reserve,
    Damage = 10,
  };

  private static WeaponStats Knife => new()
  {
    Id = "knife",
    DisplayName = "Нож",
    Mode = EFireMode.None,
  };

  [Setup]
  public void Setup()
  {
    _repo = new CombatRepo();
    _repo.Configure(new[] { Gun("pistol"), Knife }, "pistol");
  }

  [Cleanup]
  public void Dispose() => _repo.Dispose();

  [Test]
  public void ReconfiguringSameIdWithNewStatsReplacesStaleSlots()
  {
    _repo.Configure([Gun("pistol", 9), Knife], "pistol");
    _repo.Current!.Stats.MagazineSize.ShouldBe(9);
    _repo.Current.Ammo.Ammo.Value.ShouldBe(9);
  }

  [Test]
  public void StartsOnTheConfiguredWeapon()
  {
    _repo.CurrentId.Value.ShouldBe("pistol");
    _repo.CurrentSlot.Value.ShouldBe(0);
    _repo.Current!.Stats.Id.ShouldBe("pistol");
    _repo.Ranged.ShouldBeTrue();
  }

  [Test]
  public void EachSlotOwnsItsAmmo()
  {
    _repo.Current!.Ammo.ConsumeShot();
    _repo.Current.Ammo.ConsumeShot();

    _repo.Current.Ammo.Ammo.Value.ShouldBe(4);

    _repo.EquipSlot(1).ShouldBeTrue();
    _repo.Current!.Stats.Id.ShouldBe("knife");

    _repo.Equip("pistol");
    _repo.Current!.Ammo.Ammo.Value.ShouldBe(4);
  }

  [Test]
  public void UnknownWeaponCannotBeEquipped()
    => _repo.Equip("rocket_launcher").ShouldBeFalse();

  [Test]
  public void NextSlotCyclesThroughTheLoadout()
  {
    _repo.NextSlot().ShouldBeTrue();
    _repo.CurrentId.Value.ShouldBe("knife");

    _repo.NextSlot().ShouldBeTrue();
    _repo.CurrentId.Value.ShouldBe("pistol");
  }

  [Test]
  public void EquippingTheCurrentSlotIsANoOp()
    => _repo.EquipSlot(0).ShouldBeFalse();

  [Test]
  public void SwitchingWeaponClearsTheStance()
  {
    _repo.SetBloom(5f);
    _repo.SetAiming(true);

    _repo.Equip("knife");

    _repo.Bloom.Value.ShouldBe(0f);
    _repo.Aiming.Value.ShouldBeFalse();
  }

  [Test]
  public void BlockingStartsTheGuardTimerOver()
  {
    _repo.SetBlocking(true);
    _repo.Tick(0.5);
    _repo.BlockSeconds.ShouldBe(0.5d, 0.0001d);

    _repo.SetBlocking(false);
    _repo.BlockSeconds.ShouldBe(0d, 0.0001d);

    _repo.SetBlocking(true);
    _repo.Tick(1.0);
    _repo.BlockSeconds.ShouldBe(1.0d, 0.0001d);
  }

  [Test]
  public void ResetRefillsEverySlot()
  {
    _repo.Current!.Ammo.Restore(1, 0);
    _repo.Equip("knife");
    _repo.Reset();

    _repo.Equip("pistol");
    _repo.Current!.Ammo.Ammo.Value.ShouldBe(6);
    _repo.Current.Ammo.Reserve.Value.ShouldBe(12);
  }

  [Test]
  public void AmmoRoundTripsThroughASnapshot()
  {
    _repo.Current!.Ammo.Restore(3, 4);

    var snapshot = _repo.SnapshotAmmo();
    snapshot.Count.ShouldBe(2);
    snapshot[0].Id.ShouldBe("pistol");
    snapshot[0].Ammo.ShouldBe(3);
    snapshot[0].Reserve.ShouldBe(4);

    _repo.Reset();
    _repo.RestoreAmmo("pistol", snapshot);

    _repo.Current!.Ammo.Ammo.Value.ShouldBe(3);
    _repo.Current.Ammo.Reserve.Value.ShouldBe(4);
  }

  [Test]
  public void AmmoRestoredBeforeTheLoadoutIsKnownIsAppliedLater()
  {
    // A save is read before the level spawns a player, so the repo has no slots yet.
    var fresh = new CombatRepo();
    fresh.RestoreAmmo("pistol", new[] { new WeaponAmmoState("pistol", 2, 7) });
    fresh.Current.ShouldBeNull();

    fresh.Configure(new[] { Gun("pistol") }, "pistol");

    fresh.Current!.Ammo.Ammo.Value.ShouldBe(2);
    fresh.Current.Ammo.Reserve.Value.ShouldBe(7);
    fresh.Dispose();
  }

  [Test]
  public void ReconfiguringTheSameLoadoutKeepsTheLiveAmmo()
  {
    _repo.Current!.Ammo.Restore(1, 1);

    // What a level reload or a respawn does: the same loadout, configured again.
    _repo.Configure(new[] { Gun("pistol"), Knife }, "pistol");

    _repo.Current!.Ammo.Ammo.Value.ShouldBe(1);
    _repo.Current.Ammo.Reserve.Value.ShouldBe(1);
  }

  [Test]
  public void ANewLoadoutReplacesTheOldSlots()
  {
    _repo.Configure(new[] { Gun("smg") }, "smg");

    _repo.Slots.Count.ShouldBe(1);
    _repo.Current!.Stats.Id.ShouldBe("smg");
    _repo.Current.Ammo.Ammo.Value.ShouldBe(6);
  }

  [Test]
  public void DisposeWithoutALoadoutIsSafe()
  {
    var empty = new CombatRepo();

    empty.Dispose();
  }
}
