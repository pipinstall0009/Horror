namespace Horror.Logic.Enemies;

using Chickensoft.LogicBlocks;

public partial class EnemyLogic
{
  public partial record State
  {
    public partial record Alive
    {
      /// <summary>In range: stands still and swipes on a cooldown.</summary>
      public partial record Attack : Alive
      {
        private double _cooldown;

        public Attack()
        {
          this.OnEnter(() =>
          {
            _cooldown = 0d;
            Output(new Output.Stop());
          });
        }

        public override Transition On(in Input.Perception input)
        {
          base.On(in input);
          var data = Get<Data>();

          if (!data.PlayerVisible)
          {
            return To<Search>();
          }

          // Small hysteresis so the enemy does not flip-flop on the range edge.
          if (data.PlayerDistance > data.AttackRange * 1.3f)
          {
            return To<Chase>();
          }

          Output(new Output.FaceTo(data.LastKnownX, data.LastKnownZ));
          return ToSelf();
        }

        public override Transition On(in Input.Tick input)
        {
          var data = Get<Data>();
          _cooldown -= input.Delta;

          if (_cooldown <= 0d)
          {
            Output(new Output.Attack(data.BaseDamage));
            _cooldown = data.AttackInterval;
          }

          return ToSelf();
        }
      }
    }
  }
}
