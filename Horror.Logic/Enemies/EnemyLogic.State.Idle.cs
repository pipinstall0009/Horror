namespace Horror.Logic.Enemies;

using Chickensoft.LogicBlocks;

public partial class EnemyLogic
{
  public partial record State
  {
    public partial record Alive
    {
      /// <summary>Unaware: patrols between points and asks for the next one on a timer.</summary>
      public partial record Idle : Alive
      {
        private double _wait;

        public Idle()
        {
          this.OnEnter(() =>
          {
            Output(new Output.Stop());

            if (!Get<Data>().HasPatrolTarget)
            {
              Output(new Output.RequestPatrolTarget());
            }
          });
        }

        public override Transition On(in Input.Perception input)
        {
          base.On(in input);
          var data = Get<Data>();

          return data.PlayerVisible && data.PlayerDistance <= data.DetectRange
            ? To<Alert>()
            : ToSelf();
        }

        public override Transition On(in Input.Tick input)
        {
          var data = Get<Data>();
          _wait += input.Delta;

          if (_wait >= data.PatrolWaitSeconds)
          {
            _wait = 0d;
            Output(new Output.RequestPatrolTarget());
          }

          return ToSelf();
        }
      }
    }
  }
}
