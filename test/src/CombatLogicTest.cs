namespace Horror.Tests;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Combat;
using Shouldly;

/// <summary>
/// Combat rules: fire modes, reloading, melee combos, blocking and hit reactions.
/// The whole fight is driven through the logic block's inputs, so every rule is
/// verified without a scene, a physics server or a weapon asset.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "GoDotTest invokes Cleanup after each test, including failed cases.")]
public class CombatLogicTest : TestClass
{
  private CombatRepo _repo = null!;
  private CombatLogic _logic = null!;
  private readonly List<CombatLogic.Output.Fire> _shots = new();
  private readonly List<CombatLogic.Output.MeleeSwing> _swings = new();
  private readonly List<CombatLogic.Output.StaminaSpent> _spent = new();
  private int _dryFires;
  private int _denied;
  private int _reloadsStarted;
  private int _reloadsFinished;
  private int _staggered;
  private readonly List<string> _equipped = new();
  private readonly List<bool> _blockStates = new();

  public CombatLogicTest(Node testScene) : base(testScene) { }

  private static MeleeStats Whip => new()
  {
    Id = "test_whip",
    LightDamage = 10,
    HeavyDamage = 25,
    Range = 2f,
    ArcDegrees = 90f,
    LightWindup = 0.1f,
    LightRecovery = 0.2f,
    HeavyWindup = 0.3f,
    HeavyRecovery = 0.4f,
    ComboWindow = 0.5f,
    ComboSteps = 3,
    ComboFinisherMultiplier = 2f,
    StaminaLight = 5f,
    StaminaHeavy = 20f,
    ParrySeconds = 0.2f,
    StaggerSeconds = 0.4f,
  };

  private static readonly bool[] BlockCycle = [true, false];
  private static readonly bool[] expected = new[] { true };

  private static WeaponStats Firearm(EFireMode mode) => new()
  {
    Id = "test_gun",
    DisplayName = "Тестовый пистолет",
    Mode = mode,
    BurstCount = 3,
    Damage = 20,
    Range = 50f,
    FireInterval = 0.25f,
    ReloadSeconds = 1.0d,
    MagazineSize = 5,
    ReserveAmmo = 10,
    SpreadHip = 3f,
    SpreadAim = 1f,
    SpreadPerShot = 1.5f,
    SpreadMax = 9f,
    SpreadRecovery = 6f,
    Pellets = 1,
    Melee = Whip,
  };

  private static WeaponStats MeleeWeapon() => new()
  {
    Id = "test_knife",
    DisplayName = "Тестовый нож",
    Mode = EFireMode.None,
    Melee = Whip,
  };

  [Setup]
  public void Setup()
  {
    _shots.Clear();
    _swings.Clear();
    _spent.Clear();
    _equipped.Clear();
    _blockStates.Clear();
    _dryFires = 0;
    _denied = 0;
    _reloadsStarted = 0;
    _reloadsFinished = 0;
    _staggered = 0;

    _repo = new CombatRepo();
    _repo.Configure(new[] { Firearm(EFireMode.Semi), MeleeWeapon() }, "test_gun");

    _logic = new CombatLogic();
    _logic.Set(new CombatLogic.Data());
    _logic.Set<ICombatRepo>(_repo);
    _logic.Start();

    var binding = _logic.Bind();
    binding
      .Handle((in CombatLogic.Output.Fire output) => _shots.Add(output))
      .Handle((in CombatLogic.Output.MeleeSwing output) => _swings.Add(output))
      .Handle((in CombatLogic.Output.StaminaSpent output) => _spent.Add(output))
      .Handle((in CombatLogic.Output.DryFire output) => _dryFires++)
      .Handle((in CombatLogic.Output.StaminaDenied output) => _denied++)
      .Handle((in CombatLogic.Output.ReloadStarted output) => _reloadsStarted++)
      .Handle((in CombatLogic.Output.ReloadFinished output) => _reloadsFinished++)
      .Handle((in CombatLogic.Output.Staggered output) => _staggered++)
      .Handle((in CombatLogic.Output.WeaponEquipped output) => _equipped.Add(output.Id))
      .Handle((in CombatLogic.Output.BlockChanged output) => _blockStates.Add(output.Blocking));
  }

  [Cleanup]
  public void Cleanup()
  {
    _logic.Stop();
    _repo.Dispose();
  }

  private void Tick(double delta = 0.05, bool trigger = false, float stamina = 100f)
    => _logic.Input(new CombatLogic.Input.Tick(delta, trigger, stamina));

  // ------------------------------------------------------------ fire modes

  [Test]
  public void StartsIdle()
    => _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();

  [Test]
  public void SemiFiresOncePerPress()
  {
    Tick(0.05, true);
    Tick(0.05, true);
    Tick(0.05, true);

    // Holding the trigger does not repeat a single-shot weapon.
    _shots.Count.ShouldBe(1);

    Tick(0.3, false);
    Tick(0.05, true);

    _shots.Count.ShouldBe(2);
    _repo.Current!.Ammo.Ammo.Value.ShouldBe(3);
  }

  [Test]
  public void APressDuringTheCooldownIsNotSwallowed()
  {
    Tick(0.05, true);
    Tick(0.05, false);

    // Pressed again while the weapon is still recovering from the last shot.
    Tick(0.05, true);
    _shots.Count.ShouldBe(1);

    Tick(0.3, false);

    // The buffered press goes off as soon as the weapon is ready.
    _shots.Count.ShouldBe(2);
  }

  [Test]
  public void AutomaticKeepsFiringWhileHeld()
  {
    _repo.Configure(new[] { Firearm(EFireMode.Auto) }, "test_gun");

    Tick(0.25, true);
    Tick(0.25, true);
    Tick(0.25, true);

    _shots.Count.ShouldBe(3);

    Tick(0.25, false);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();
  }

  [Test]
  public void BurstFinishesItsCountAfterOnePress()
  {
    _repo.Configure(new[] { Firearm(EFireMode.Burst) }, "test_gun");

    Tick(0.25, true);
    _shots.Count.ShouldBe(1);

    Tick(0.25, false);
    Tick(0.25, false);

    // A burst keeps firing even with the trigger released.
    _shots.Count.ShouldBe(3);

    Tick(0.25, false);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();
  }

  [Test]
  public void SpreadIsTighterWhenAiming()
  {
    Tick(0.05, true);
    var hip = _shots[0].SpreadDegrees;

    Tick(0.3, false);
    _logic.Input(new CombatLogic.Input.Aim(true));
    Tick(0.05, true);

    _shots.Count.ShouldBe(2);
    _shots[1].SpreadDegrees.ShouldBeLessThan(hip);
  }

  [Test]
  public void BloomGrowsWithEachShotAndRecovers()
  {
    Tick(0.05, true);
    var afterFirst = _repo.Bloom.Value;

    Tick(0.3, false);
    Tick(0.05, true);
    var afterSecond = _repo.Bloom.Value;

    afterSecond.ShouldBeGreaterThan(afterFirst);

    _repo.SetBloom(Ballistics.RecoverBloom(_repo.Current!.Stats, _repo.Bloom.Value, 2.0d));

    _repo.Bloom.Value.ShouldBe(0f);
  }

  // --------------------------------------------------------------- reloading

  [Test]
  public void ReloadRefillsTheMagazineFromTheReserve()
  {
    Tick(0.05, true);
    Tick(0.3, false);
    Tick(0.05, true);
    _repo.Current!.Ammo.Ammo.Value.ShouldBe(3);

    _logic.Input(new CombatLogic.Input.Reload());
    _reloadsStarted.ShouldBe(1);

    Tick(1.5);

    _reloadsFinished.ShouldBe(1);
    _repo.Current.Ammo.Ammo.Value.ShouldBe(5);
    _repo.Current.Ammo.Reserve.Value.ShouldBe(8);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();
  }

  [Test]
  public void FiringTheLastRoundStartsAnAutomaticReload()
  {
    _repo.Current!.Ammo.Restore(1, 10);

    Tick(0.05, true);
    Tick(0.3, false);

    // Out of rounds with a reserve in the pouch: reload instead of clicking.
    Tick(0.05, true);

    _logic.Value.ShouldBeOfType<CombatLogic.State.Reloading>();
    _dryFires.ShouldBe(0);
  }

  [Test]
  public void DryFireWhenThereIsNothingLeft()
  {
    _repo.Current!.Ammo.Restore(0, 0);

    Tick(0.05, true);

    _dryFires.ShouldBe(1);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();
  }

  [Test]
  public void MeleeCancelsAReload()
  {
    Tick(0.05, true);
    Tick(0.3, false);

    _logic.Input(new CombatLogic.Input.Reload());
    _logic.Value.ShouldBeOfType<CombatLogic.State.Reloading>();

    _logic.Input(new CombatLogic.Input.LightAttack());

    _logic.Value.ShouldBeOfType<CombatLogic.State.Meleeing.Windup>();
  }

  // ---------------------------------------------------------------- melee

  [Test]
  public void LightAttackLandsAfterTheWindupAndCostsStamina()
  {
    _logic.Input(new CombatLogic.Input.LightAttack());

    _swings.Count.ShouldBe(0);
    Tick(0.15);

    _swings.Count.ShouldBe(1);
    _swings[0].Attack.ShouldBe(EMeleeAttack.Light);
    _swings[0].ComboStep.ShouldBe(0);
    _spent[0].Amount.ShouldBe(5f);
  }

  [Test]
  public void ComboAdvancesOnChainedAttacksAndResets()
  {
    Attack();
    Attack();
    Attack();

    _swings.Count.ShouldBe(3);
    _swings[0].ComboStep.ShouldBe(0);
    _swings[1].ComboStep.ShouldBe(1);
    _swings[2].ComboStep.ShouldBe(2);

    // Let the recovery run out: the next swing starts the chain over.
    Tick(0.3);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();

    Attack();
    _swings[3].ComboStep.ShouldBe(0);
  }

  [Test]
  public void HeavyAttackIsSlowerAndCostlier()
  {
    _logic.Input(new CombatLogic.Input.HeavyAttack());

    Tick(0.15);
    _swings.Count.ShouldBe(0);

    Tick(0.2);
    _swings.Count.ShouldBe(1);
    _swings[0].Attack.ShouldBe(EMeleeAttack.Heavy);
    _spent[0].Amount.ShouldBe(20f);
  }

  [Test]
  public void AttackIsRefusedWithoutStamina()
  {
    Tick(0.05, false, 2f);

    _logic.Input(new CombatLogic.Input.LightAttack());

    _denied.ShouldBe(1);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();
  }

  // ------------------------------------------------------------- blocking

  [Test]
  public void OnlyAMeleeWeaponCanBlock()
  {
    _logic.Input(new CombatLogic.Input.Block(true));

    // A firearm aims instead of guarding.
    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();
    _repo.Blocking.Value.ShouldBeFalse();
  }

  [Test]
  public void BlockingRaisesTheGuardAndReleasesIt()
  {
    _repo.Equip("test_knife");
    _logic.Input(new CombatLogic.Input.Equipped());

    _logic.Input(new CombatLogic.Input.Block(true));
    _logic.Value.ShouldBeOfType<CombatLogic.State.Blocking>();
    _repo.Blocking.Value.ShouldBeTrue();
    _blockStates.ShouldBe(expected);

    _logic.Input(new CombatLogic.Input.Block(false));
    _repo.Blocking.Value.ShouldBeFalse();
    _blockStates.ShouldBe(BlockCycle);
  }

  [Test]
  public void GuardTimerCountsUpWhileBlocking()
  {
    _repo.Equip("test_knife");
    _logic.Input(new CombatLogic.Input.Equipped());
    _logic.Input(new CombatLogic.Input.Block(true));

    _repo.Tick(0.1);
    _repo.Tick(0.1);

    _repo.BlockSeconds.ShouldBe(0.2d, 0.0001d);
  }

  [Test]
  public void AimingOnlyWorksWithAFirearm()
  {
    _logic.Input(new CombatLogic.Input.Aim(true));
    _repo.Aiming.Value.ShouldBeTrue();

    _repo.Equip("test_knife");
    _logic.Input(new CombatLogic.Input.Equipped());
    _logic.Input(new CombatLogic.Input.Aim(true));

    _repo.Aiming.Value.ShouldBeFalse();
  }

  // ------------------------------------------------------- hit reactions

  [Test]
  public void StaggerInterruptsAReloadAndLocksCombatUp()
  {
    Tick(0.05, true);
    Tick(0.3, false);
    _logic.Input(new CombatLogic.Input.Reload());
    _logic.Value.ShouldBeOfType<CombatLogic.State.Reloading>();

    _logic.Input(new CombatLogic.Input.Stagger(0.4d));

    _staggered.ShouldBe(1);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Staggered>();

    var shotsBefore = _shots.Count;
    Tick(0.2, true);

    // Stunned: the trigger does nothing.
    _shots.Count.ShouldBe(shotsBefore);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Staggered>();

    Tick(0.3, true);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();
  }

  [Test]
  public void DeadEndsCombat()
  {
    _logic.Input(new CombatLogic.Input.Die());
    _logic.Value.ShouldBeOfType<CombatLogic.State.Dead>();

    Tick(0.5, true);
    _logic.Input(new CombatLogic.Input.LightAttack());

    _shots.Count.ShouldBe(0);
    _swings.Count.ShouldBe(0);
    _logic.Value.ShouldBeOfType<CombatLogic.State.Dead>();
  }

  [Test]
  public void SwitchingWeaponsCancelsTheCurrentAction()
  {
    _logic.Input(new CombatLogic.Input.Reload());
    _repo.Equip("test_knife");

    _logic.Input(new CombatLogic.Input.Equipped());

    _logic.Value.ShouldBeOfType<CombatLogic.State.Idle>();
    _equipped.ShouldContain("test_knife");
  }

  private void Attack()
  {
    _logic.Input(new CombatLogic.Input.LightAttack());
    Tick(0.15);
  }
}
