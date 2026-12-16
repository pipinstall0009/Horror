namespace Horror.Logic.Enemies;

using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

public interface IEnemyLogic : ILogicBlock<EnemyLogic.State>;

/// <summary>
/// Enemy behaviour as a testable state machine: patrol while unaware, alert,
/// chase, search the last known position, attack in range, and die. The node
/// shell only feeds perception in and turns the outputs into movement and
/// damage, so the whole decision tree can be unit tested without the engine.
/// </summary>
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class EnemyLogic : LogicBlock<EnemyLogic.State>, IEnemyLogic
{
  public override Transition GetInitialState() => To<State.Alive.Idle>();

  public class Data
  {
    public float MoveSpeed { get; set; } = 2.6f;
    public float DetectRange { get; set; } = 18f;
    public float AttackRange { get; set; } = 1.6f;
    public float AttackInterval { get; set; } = 1.1f;
    public int BaseDamage { get; set; } = 12;

    /// <summary>How long the enemy stays alert before committing to a chase.</summary>
    public double AlertSeconds { get; set; } = 0.35d;

    /// <summary>How long it keeps searching after losing sight of the player.</summary>
    public double SearchSeconds { get; set; } = 5d;

    /// <summary>How long it waits at a patrol point before asking for the next.</summary>
    public double PatrolWaitSeconds { get; set; } = 5d;

    /// <summary>Lockout of the most recent hit reaction, set by <c>Input.Stagger</c>.</summary>
    public double StaggerSeconds { get; set; } = 0.3d;

    public bool HasPatrolTarget { get; set; }
    public float PatrolX { get; set; }
    public float PatrolZ { get; set; }

    public float LastKnownX { get; set; }
    public float LastKnownZ { get; set; }

    /// <summary>True once the player has been seen at least once.</summary>
    public bool HasLastKnown { get; set; }

    public bool PlayerVisible { get; set; }
    public float PlayerDistance { get; set; }
  }
}
