namespace Horror.Logic.Enemies;

using System;
using Chickensoft.LogicBlocks;

public partial class EnemyLogic
{
  public partial record State
  {
    public partial record Alive
    {
      /// <summary>
      /// Hit reaction: the enemy is knocked about and stops acting for a moment.
      /// Heavy melee hits and close-range shots send it here, which is what makes
      /// landing them feel like it matters.
      /// </summary>
      public partial record Staggered : Alive
      {
        private double _remaining;

        public Staggered()
        {
          this.OnEnter(() =>
          {
            _remaining = Math.Max(Get<Data>().StaggerSeconds, 0d);
            Output(new Output.Stop());
          });
        }

        public override Transition On(in Input.Tick input)
        {
          _remaining -= input.Delta;

          if (_remaining > 0d)
          {
            return ToSelf();
          }

          // Resume the fight if the player is still in sight, otherwise fall back
          // to patrolling.
          return Get<Data>().PlayerVisible ? To<Chase>() : To<Idle>();
        }
      }
    }
  }
}
