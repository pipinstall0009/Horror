namespace Horror.Tests;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Combat;
using Shouldly;

/// <summary>Verifies weapon timing, ammo and reload rules.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "GoDotTest invokes Cleanup after each test, including failed cases.")]
public class WeaponLogicTest : TestClass
{
  private WeaponRepo _repo = null!;
  private WeaponLogic _logic = null!;

  public WeaponLogicTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    _repo = new WeaponRepo();
    _repo.Configure(12, 12, 36);

    _logic = new WeaponLogic();
    _logic.Set(new WeaponLogic.Data());
    _logic.Set<IWeaponRepo>(_repo);
    _logic.Start();
  }

  [Cleanup]
  public void Cleanup()
  {
    _logic.Stop();
    _repo.Dispose();
  }

  [Test]
  public void StartsIdle()
    => _logic.Value.ShouldBeOfType<WeaponLogic.State.Idle>();

  [Test]
  public void FiringConsumesAmmoAndCoolsDown()
  {
    var shots = new List<int>();
    using var binding = _logic.Bind();
    binding.Handle((in WeaponLogic.Output.Fire output) => shots.Add(output.Damage));

    _logic.Input(new WeaponLogic.Input.TriggerDown());

    shots.Count.ShouldBe(1);
    _repo.Ammo.Value.ShouldBe(11);
    _logic.Value.ShouldBeOfType<WeaponLogic.State.Cooldown>();
  }

  [Test]
  public void CooldownBlocksASecondShot()
  {
    _logic.Input(new WeaponLogic.Input.TriggerDown());
    _logic.Input(new WeaponLogic.Input.TriggerDown());

    _repo.Ammo.Value.ShouldBe(11);

    _logic.Input(new WeaponLogic.Input.Tick(0.3));
    _logic.Value.ShouldBeOfType<WeaponLogic.State.Idle>();

    _logic.Input(new WeaponLogic.Input.TriggerDown());
    _repo.Ammo.Value.ShouldBe(10);
  }

  [Test]
  public void ReloadMovesRoundsFromReserve()
  {
    _logic.Input(new WeaponLogic.Input.TriggerDown());
    _logic.Input(new WeaponLogic.Input.Tick(0.3));
    _logic.Input(new WeaponLogic.Input.TriggerDown());

    _repo.Ammo.Value.ShouldBe(10);
    _repo.Reserve.Value.ShouldBe(36);

    _logic.Input(new WeaponLogic.Input.Reload());
    _logic.Value.ShouldBeOfType<WeaponLogic.State.Reloading>();

    _logic.Input(new WeaponLogic.Input.Tick(2.0));

    _logic.Value.ShouldBeOfType<WeaponLogic.State.Idle>();
    _repo.Ammo.Value.ShouldBe(12);
    _repo.Reserve.Value.ShouldBe(34);
  }

  [Test]
  public void FiringWithNoAmmoGoesEmpty()
  {
    _repo.Restore(0, 0);

    _logic.Input(new WeaponLogic.Input.TriggerDown());

    _logic.Value.ShouldBeOfType<WeaponLogic.State.Empty>();
    _repo.Ammo.Value.ShouldBe(0);
  }

  [Test]
  public void EmptyEmitsDryFire()
  {
    _repo.Restore(0, 0);

    var dryFires = 0;
    using var binding = _logic.Bind();
    binding.Handle((in WeaponLogic.Output.DryFire output) => dryFires++);

    _logic.Input(new WeaponLogic.Input.TriggerDown());

    dryFires.ShouldBeGreaterThan(0);
  }

  [Test]
  public void ResetRefillsMagazineAndReserve()
  {
    _logic.Input(new WeaponLogic.Input.TriggerDown());
    _repo.Ammo.Value.ShouldBe(11);

    _repo.Reset();

    _repo.Ammo.Value.ShouldBe(12);
    _repo.Reserve.Value.ShouldBe(36);
  }
}
