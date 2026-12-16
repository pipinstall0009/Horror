namespace Horror.Logic.Enemies;

using Chickensoft.LogicBlocks;

public partial class EnemyLogic
{
  /// <summary>
  /// Root state: subscribes to the enemy repository so damage makes the enemy
  /// aware and zero health transitions to <see cref="Dead"/>.
  /// </summary>
  public partial record State : StateLogic<State>, IGet<Input.OnDied>
  {
    public State()
    {
      OnAttach(() =>
      {
        var enemy = Get<IEnemyRepo>();
        enemy.Damaged += OnRepoDamaged;
        enemy.Died += OnRepoDied;
      });

      OnDetach(() =>
      {
        var enemy = Get<IEnemyRepo>();
        enemy.Damaged -= OnRepoDamaged;
        enemy.Died -= OnRepoDied;
      });
    }

    private void OnRepoDamaged(int amount) => Input(new Input.Aggro());

    private void OnRepoDied() => Input(new Input.OnDied());

    public Transition On(in Input.OnDied input) => this is Dead ? ToSelf() : To<Dead>();
  }

  public partial record State
  {
    /// <summary>Shared behaviour of every living state.</summary>
    public partial record Alive : State,
      IGet<Input.Tick>,
      IGet<Input.Perception>,
      IGet<Input.PatrolTarget>,
      IGet<Input.Aggro>,
      IGet<Input.Stagger>
    {
      /// <summary>Patrolling is deliberately slower than chasing.</summary>
      protected const float PatrolSpeedFactor = 0.5f;

      public virtual Transition On(in Input.Tick input) => ToSelf();

      public virtual Transition On(in Input.Perception input)
      {
        var data = Get<Data>();
        data.PlayerVisible = input.PlayerVisible;
        data.PlayerDistance = input.Distance;

        if (input.PlayerVisible)
        {
          data.LastKnownX = input.PlayerX;
          data.LastKnownZ = input.PlayerZ;
          data.HasLastKnown = true;
        }

        return ToSelf();
      }

      public virtual Transition On(in Input.PatrolTarget input)
      {
        var data = Get<Data>();
        data.PatrolX = input.X;
        data.PatrolZ = input.Z;
        data.HasPatrolTarget = true;

        if (this is Idle)
        {
          Output(new Output.MoveTo(input.X, input.Z, data.MoveSpeed * PatrolSpeedFactor));
        }

        return ToSelf();
      }

      public virtual Transition On(in Input.Aggro input)
        => this is Chase or Attack ? ToSelf() : To<Chase>();

      /// <summary>Taking a heavy hit interrupts whatever the enemy was doing.</summary>
      public virtual Transition On(in Input.Stagger input)
      {
        Get<Data>().StaggerSeconds = input.Seconds;
        return this is Staggered ? ToSelf() : To<Staggered>();
      }
    }
  }
}
