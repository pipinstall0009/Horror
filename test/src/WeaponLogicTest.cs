namespace Horror.Tests;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Combat;
using Shouldly;

/// <summary>Verifies weapon timing, ammo and reload rules.</summary>
public sealed class WeaponLogicTest : TestClass, System.IDisposable
{
  private CombatRepo _combat = null!;
  private IWeaponRepo Ammo => _combat.Current!.Ammo;
  private CombatLogic _logic = null!;

  public WeaponLogicTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    _combat = new CombatRepo();
    _combat.Configure([new WeaponStats { Id = "sidearm", Mode = EFireMode.Semi, FireInterval = 0.25f, MagazineSize = 12, ReserveAmmo = 36 }], "sidearm");
    _logic = new CombatLogic();
    _logic.Set(new CombatLogic.Data());
    _logic.Set<ICombatRepo>(_combat);
    _logic.Start();
  }

  [Cleanup]
  public void Dispose()
  {
    _logic.Stop();
    _combat.Dispose();
  }

  [Test]
  public void StartsIdle()
    => _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();

  [Test]
  public void FiringConsumesAmmoAndCoolsDown()
  {
    var shots = new List<int>();
    using var binding = _logic.Bind();
    binding.Handle((in CombatLogic.Output.Fire output) => shots.Add(output.Pellets));

    _logic.Input(new CombatLogic.Input.Tick(0, true, 100));

    shots.Count.ShouldBe(1);
    Ammo.Ammo.Value.ShouldBe(11);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Firing>();
  }

  [Test]
  public void CooldownBlocksASecondShot()
  {
    _logic.Input(new CombatLogic.Input.Tick(0, true, 100));
    _logic.Input(new CombatLogic.Input.Tick(0, true, 100));

    Ammo.Ammo.Value.ShouldBe(11);

    _logic.Input(new CombatLogic.Input.Tick(0.3, false, 100));
    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();

    _logic.Input(new CombatLogic.Input.Tick(0, true, 100));
    Ammo.Ammo.Value.ShouldBe(10);
  }

  [Test]
  public void ReloadMovesRoundsFromReserve()
  {
    _logic.Input(new CombatLogic.Input.Tick(0, true, 100));
    _logic.Input(new CombatLogic.Input.Tick(0.3, false, 100));
    _logic.Input(new CombatLogic.Input.Tick(0, true, 100));

    Ammo.Ammo.Value.ShouldBe(10);
    Ammo.Reserve.Value.ShouldBe(36);

    _logic.Input(new CombatLogic.Input.Reload());
    _logic.Value.ShouldBeOfType<CombatLogic.State.Reloading>();

    _logic.Input(new CombatLogic.Input.Tick(2.0, false, 100));

    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();
    Ammo.Ammo.Value.ShouldBe(12);
    Ammo.Reserve.Value.ShouldBe(34);
  }

  [Test]
  public void EmptyWeaponRemainsIdleWithoutConsumingRounds()
  {
    Ammo.Restore(0, 0);

    _logic.Input(new CombatLogic.Input.Tick(0, true, 100));

    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();
    Ammo.Reserve.Value.ShouldBe(0);
    Ammo.Ammo.Value.ShouldBe(0);
  }

  [Test]
  public void EmptyEmitsDryFire()
  {
    Ammo.Restore(0, 0);

    var dryFires = 0;
    using var binding = _logic.Bind();
    binding.Handle((in CombatLogic.Output.DryFire output) => dryFires++);

    _logic.Input(new CombatLogic.Input.Tick(0, true, 100));

    dryFires.ShouldBeGreaterThan(0);
  }

  [Test]
  public void ResetRefillsMagazineAndReserve()
  {
    _logic.Input(new CombatLogic.Input.Tick(0, true, 100));
    Ammo.Ammo.Value.ShouldBe(11);

    Ammo.Reset();

    Ammo.Ammo.Value.ShouldBe(12);
    Ammo.Reserve.Value.ShouldBe(36);
  }
}
