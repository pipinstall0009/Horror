namespace Horror.Logic.Enemies;

using Chickensoft.LogicBlocks;

public partial class EnemyLogic
{
  public partial record State
  {
    public partial record Alive
    {
      /// <summary>Brief reaction beat after noticing the player, then commits to the chase.</summary>
      public partial record Alert : Alive
      {
        private double _elapsed;

        public Alert()
        {
          this.OnEnter(() =>
          {
            var data = Get<Data>();
            Output(new Output.Alerted());
            Output(new Output.Stop());

            if (data.HasLastKnown)
            {
              Output(new Output.FaceTo(data.LastKnownX, data.LastKnownZ));
            }
          });
        }

        public override Transition On(in Input.Tick input)
        {
          _elapsed += input.Delta;
          return _elapsed >= Get<Data>().AlertSeconds ? To<Chase>() : ToSelf();
        }
      }
    }
  }
}
