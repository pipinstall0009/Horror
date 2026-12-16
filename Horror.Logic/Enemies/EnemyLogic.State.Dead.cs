namespace Horror.Logic.Enemies;

using Chickensoft.LogicBlocks;

public partial class EnemyLogic
{
  public partial record State
  {
    /// <summary>Terminal state: the enemy stopped and is being removed.</summary>
    public partial record Dead : State,
      IGet<Input.Tick>,
      IGet<Input.Perception>,
      IGet<Input.PatrolTarget>,
      IGet<Input.Aggro>
    {
      public Dead()
      {
        this.OnEnter(() =>
        {
          Output(new Output.Stop());
          Output(new Output.Died());
        });
      }

      public Transition On(in Input.Tick input) => ToSelf();

      public Transition On(in Input.Perception input) => ToSelf();

      public Transition On(in Input.PatrolTarget input) => ToSelf();

      public Transition On(in Input.Aggro input) => ToSelf();
    }
  }
}
