namespace Horror.Logic.Enemies;

using Chickensoft.LogicBlocks;

public partial class EnemyLogic
{
  public partial record State
  {
    public partial record Alive
    {
      /// <summary>Walks toward the last known player position at full speed.</summary>
      public partial record Chase : Alive
      {
        public override Transition On(in Input.Perception input)
        {
          base.On(in input);
          var data = Get<Data>();

          if (!data.PlayerVisible)
          {
            return To<Search>();
          }

          if (data.PlayerDistance <= data.AttackRange)
          {
            return To<Attack>();
          }

          Output(new Output.MoveTo(data.LastKnownX, data.LastKnownZ, data.MoveSpeed));
          Output(new Output.FaceTo(data.LastKnownX, data.LastKnownZ));
          return ToSelf();
        }
      }
    }
  }
}
