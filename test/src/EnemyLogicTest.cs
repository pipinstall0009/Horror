namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Enemies;
using Shouldly;

/// <summary>Verifies the enemy behaviour state machine.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "GoDotTest invokes Cleanup after each test, including failed cases.")]
public class EnemyLogicTest : TestClass
{
  private EnemyRepo _repo = null!;
  private EnemyLogic _logic = null!;

  public EnemyLogicTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    _repo = new EnemyRepo();
    _logic = new EnemyLogic();
    _logic.Set(new EnemyLogic.Data());
    _logic.Set<IEnemyRepo>(_repo);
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
    => _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Idle>();

  [Test]
  public void SeesPlayerAndAlerts()
  {
    _logic.Input(new EnemyLogic.Input.Perception(true, 5f, 1f, 2f));

    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Alert>();
  }

  [Test]
  public void HeavyHitStaggersThenResumesTheChase()
  {
    // The enemy is in a chase when it takes a heavy blow.
    _logic.Input(new EnemyLogic.Input.Perception(true, 5f, 1f, 2f));
    _logic.Input(new EnemyLogic.Input.Tick(0.5));
    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Chase>();

    _logic.Input(new EnemyLogic.Input.Stagger(0.3));
    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Staggered>();

    // While staggered it does nothing: no movement, no attack.
    _logic.Input(new EnemyLogic.Input.Perception(true, 1f, 1f, 2f));
    _logic.Input(new EnemyLogic.Input.Tick(0.1));
    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Staggered>();

    // Once the reaction is over it comes back for the player.
    _logic.Input(new EnemyLogic.Input.Perception(true, 1f, 1f, 2f));
    _logic.Input(new EnemyLogic.Input.Tick(0.3));
    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Chase>();

    _logic.Input(new EnemyLogic.Input.Perception(true, 1f, 1f, 2f));

    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Attack>();
  }

  [Test]
  public void StaggeredEnemyWithoutASightingGoesBackToPatrolling()
  {
    _logic.Input(new EnemyLogic.Input.Stagger(0.2));
    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Staggered>();

    _logic.Input(new EnemyLogic.Input.Tick(0.3));

    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Idle>();
  }

  [Test]
  public void StaggerEmitsAStopSoTheViewDropsItsMovement()
  {
    var stops = 0;
    using var binding = _logic.Bind();
    binding.Handle((in EnemyLogic.Output.Stop output) => stops++);

    _logic.Input(new EnemyLogic.Input.Stagger(0.2));

    stops.ShouldBeGreaterThan(0);
  }

  [Test]
  public void AlertBecomesChaseAfterBeat()
  {
    _logic.Input(new EnemyLogic.Input.Perception(true, 5f, 1f, 2f));
    _logic.Input(new EnemyLogic.Input.Tick(0.5));

    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Chase>();
  }

  [Test]
  public void ChaseAttacksWhenInRange()
  {
    _logic.Input(new EnemyLogic.Input.Perception(true, 5f, 1f, 2f));
    _logic.Input(new EnemyLogic.Input.Tick(0.5));
    _logic.Input(new EnemyLogic.Input.Perception(true, 1f, 1f, 2f));

    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Attack>();
  }

  [Test]
  public void AttackEmitsDamageOnCooldown()
  {
    var damages = new System.Collections.Generic.List<int>();
    using var binding = _logic.Bind();
    binding.Handle((in EnemyLogic.Output.Attack output) => damages.Add(output.Damage));

    _logic.Input(new EnemyLogic.Input.Perception(true, 1f, 0f, 0f));
    _logic.Input(new EnemyLogic.Input.Tick(0.5));
    _logic.Input(new EnemyLogic.Input.Perception(true, 1f, 0f, 0f));

    damages.Count.ShouldBe(0);

    _logic.Input(new EnemyLogic.Input.Tick(0.1));
    damages.Count.ShouldBe(1);

    // Still on cooldown: no second hit until the interval elapses.
    _logic.Input(new EnemyLogic.Input.Tick(0.1));
    damages.Count.ShouldBe(1);

    _logic.Input(new EnemyLogic.Input.Tick(2.0));
    damages.Count.ShouldBe(2);
  }

  [Test]
  public void LosingSightStartsSearch()
  {
    _logic.Input(new EnemyLogic.Input.Perception(true, 5f, 1f, 2f));
    _logic.Input(new EnemyLogic.Input.Tick(0.5));
    _logic.Input(new EnemyLogic.Input.Perception(false, 9f, 0f, 0f));

    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Search>();
  }

  [Test]
  public void SearchGivesUpAndReturnsToPatrol()
  {
    _logic.Input(new EnemyLogic.Input.Perception(true, 5f, 1f, 2f));
    _logic.Input(new EnemyLogic.Input.Tick(0.5));
    _logic.Input(new EnemyLogic.Input.Perception(false, 9f, 0f, 0f));
    _logic.Input(new EnemyLogic.Input.Tick(6.0));

    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Idle>();
  }

  [Test]
  public void TakingDamageTriggersChase()
  {
    _repo.Damage(5);

    _logic.Value.ShouldBeOfType<EnemyLogic.State.Alive.Chase>();
  }

  [Test]
  public void ZeroHealthDies()
  {
    _repo.Damage(1000);

    _logic.Value.ShouldBeOfType<EnemyLogic.State.Dead>();
  }

  [Test]
  public void PatrolTargetMovesIdleEnemy()
  {
    var moves = new System.Collections.Generic.List<(float X, float Z)>();
    using var binding = _logic.Bind();
    binding.Handle((in EnemyLogic.Output.MoveTo output) => moves.Add((output.X, output.Z)));

    _logic.Input(new EnemyLogic.Input.PatrolTarget(4f, 5f));

    moves.Count.ShouldBe(1);
    moves[0].ShouldBe((4f, 5f));
  }

  [Test]
  public void DeadIgnoresFurtherInput()
  {
    _repo.Damage(1000);

    _logic.Input(new EnemyLogic.Input.Perception(true, 1f, 0f, 0f));
    _logic.Input(new EnemyLogic.Input.Tick(1.0));

    _logic.Value.ShouldBeOfType<EnemyLogic.State.Dead>();
  }
}
