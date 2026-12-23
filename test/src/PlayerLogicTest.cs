namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Game;
using Horror.Logic.Player;
using Shouldly;

/// <summary>Verifies player locomotion states and stamina rules.</summary>
public sealed class PlayerLogicTest : TestClass, System.IDisposable
{
  private PlayerRepo _playerRepo = null!;
  private GameRepo _gameRepo = null!;
  private PlayerLogic _logic = null!;

  public PlayerLogicTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    _playerRepo = new PlayerRepo();
    _gameRepo = new GameRepo();
    _logic = new PlayerLogic();

    _logic.Set(new PlayerLogic.Data());
    _logic.Set<IPlayerRepo>(_playerRepo);
    _logic.Set<IGameRepo>(_gameRepo);
    _logic.Start();
  }

  [Cleanup]
  public void Dispose()
  {
    _logic.Stop();
    _playerRepo.Dispose();
    _gameRepo.Dispose();
  }

  [Test]
  public void HealthSyncReplaysOnceAndUnsubscribes()
  {
    var calls = 0;
    void observe(int value) => calls++;
    _playerRepo.Health.Sync += observe;
    calls.ShouldBe(1);
    _playerRepo.SetHealth(_playerRepo.Health.Value);
    calls.ShouldBe(1);
    _playerRepo.SetHealth(17);
    calls.ShouldBe(2);
    _playerRepo.Health.Sync -= observe;
    _playerRepo.SetHealth(18);
    calls.ShouldBe(2);
  }

  [Test]
  public void InvalidCostsCannotCreateResources()
  {
    _playerRepo.DrainStamina(20);
    _playerRepo.DrainStamina(-10);
    _playerRepo.RestoreStamina(float.NaN);
    _playerRepo.Stamina.Value.ShouldBe(80);
    _playerRepo.DrainBattery(-10);
    _playerRepo.ChargeBattery(float.PositiveInfinity);
    _playerRepo.Battery.Value.ShouldBe(100);
  }

  [Test]
  public void StartsDisabled()
    => _logic.Value.ShouldBeOfType<PlayerLogic.State.Disabled>();

  [Test]
  public void EnableStartsIdleWhenGrounded()
  {
    _logic.Input(new PlayerLogic.Input.Enable());
    _logic.Input(new PlayerLogic.Input.OnGrounded(true));

    _logic.Value.ShouldBeOfType<PlayerLogic.State.Enabled.Idle>();
  }

  [Test]
  public void MovingOnGroundWalks()
  {
    _logic.Input(new PlayerLogic.Input.Enable());
    _logic.Input(new PlayerLogic.Input.OnGrounded(true));
    _logic.Input(new PlayerLogic.Input.Move(1f, 0f));

    _logic.Value.ShouldBeOfType<PlayerLogic.State.Enabled.Walking>();

    _logic.Input(new PlayerLogic.Input.Move(0f, 0f));

    _logic.Value.ShouldBeOfType<PlayerLogic.State.Enabled.Idle>();
  }

  [Test]
  public void LeavingGroundGoesAirborne()
  {
    _logic.Input(new PlayerLogic.Input.Enable());
    _logic.Input(new PlayerLogic.Input.OnGrounded(false));

    _logic.Value.ShouldBeOfType<PlayerLogic.State.Enabled.Airborne>();
  }

  [Test]
  public void SprintingDrainsStamina()
  {
    _logic.Input(new PlayerLogic.Input.Enable());
    _logic.Input(new PlayerLogic.Input.OnGrounded(true));
    _logic.Input(new PlayerLogic.Input.Move(1f, 0f));
    _logic.Input(new PlayerLogic.Input.Sprint(true));

    var before = _playerRepo.Stamina.Value;
    _logic.Input(new PlayerLogic.Input.PhysicsTick(0.5));

    _playerRepo.Stamina.Value.ShouldBeLessThan(before);
  }

  [Test]
  public void ChangesGaitWithoutReleasingMovement()
  {
    using var binding = _logic.Bind();
    var multiplier = 0f;
    var updates = 0;
    binding.Handle((in PlayerLogic.Output.SetSpeedMultiplier output) =>
    {
      multiplier = output.Multiplier;
      updates++;
    });
    _logic.Input(new PlayerLogic.Input.Enable());
    _logic.Input(new PlayerLogic.Input.OnGrounded(true));
    _logic.Input(new PlayerLogic.Input.Move(0f, -1f));
    multiplier.ShouldBe(1f);

    _logic.Input(new PlayerLogic.Input.Sprint(true));
    multiplier.ShouldBe(1.7f);
    var sprintUpdates = updates;
    _logic.Input(new PlayerLogic.Input.Sprint(true));
    updates.ShouldBe(sprintUpdates);

    _logic.Input(new PlayerLogic.Input.Crouch(true));
    multiplier.ShouldBe(0.45f);
    _logic.Input(new PlayerLogic.Input.Sprint(false));
    multiplier.ShouldBe(0.45f);
    _logic.Input(new PlayerLogic.Input.Crouch(false));
    multiplier.ShouldBe(1f);
  }

  [Test]
  public void RunningOutOfHealthKillsThePlayer()
  {
    _logic.Input(new PlayerLogic.Input.Enable());

    _playerRepo.Damage(_playerRepo.MaxHealth.Value);

    _logic.Value.ShouldBeOfType<PlayerLogic.State.Dead>();
  }

  [Test]
  public void WalkingEmitsFootstepsAndStaysWalking()
  {
    var footsteps = 0;
    using var binding = _logic.Bind();
    binding.Handle((in PlayerLogic.Output.PlayFootstep _) => footsteps++);

    _logic.Input(new PlayerLogic.Input.Enable());
    _logic.Input(new PlayerLogic.Input.OnGrounded(true));
    _logic.Input(new PlayerLogic.Input.Move(1f, 0f));

    for (var i = 0; i < 12; i++)
    {
      _logic.Input(new PlayerLogic.Input.Move(1f, 0f));
      _logic.Input(new PlayerLogic.Input.OnGrounded(true));
      _logic.Input(new PlayerLogic.Input.PhysicsTick(0.1));
    }

    footsteps.ShouldBeGreaterThan(0);
    _logic.Value.ShouldBeOfType<PlayerLogic.State.Enabled.Walking>();
  }
}
