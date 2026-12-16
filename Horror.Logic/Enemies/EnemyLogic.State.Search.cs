namespace Horror.Logic.Enemies;

using Chickensoft.LogicBlocks;

public partial class EnemyLogic
{
  public partial record State
  {
    public partial record Alive
    {
      /// <summary>
      /// Lost sight of the player: walks to the last known position, then gives up
      /// and returns to patrolling.
      /// </summary>
      public partial record Search : Alive
      {
        private double _elapsed;

        public Search()
        {
          this.OnEnter(() => Output(new Output.LostPlayer()));
        }

        public override Transition On(in Input.Perception input)
        {
          base.On(in input);
          return Get<Data>().PlayerVisible ? To<Chase>() : ToSelf();
        }

        public override Transition On(in Input.Tick input)
        {
          var data = Get<Data>();
          _elapsed += input.Delta;

          if (data.HasLastKnown)
          {
            Output(new Output.MoveTo(data.LastKnownX, data.LastKnownZ, data.MoveSpeed));
          }

          if (_elapsed >= data.SearchSeconds)
          {
            Output(new Output.Stop());
            Output(new Output.RequestPatrolTarget());
            return To<Idle>();
          }

          return ToSelf();
        }
      }
    }
  }
}
