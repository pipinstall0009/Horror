namespace Horror.Logic.Combat;

using Chickensoft.LogicBlocks;

public partial class CombatLogic
{
  public partial record State
  {
    /// <summary>
    /// A melee attack: a windup that lands the hit, then a recovery that doubles as
    /// the combo window. The damage of the current step comes from
    /// <see cref="Ballistics.MeleeDamage"/>, so light chains, the finisher and
    /// heavy swings all run through the same code path.
    /// </summary>
    public partial record Meleeing : State
    {
      /// <summary>Emits the hit and moves into recovery.</summary>
      protected Transition Land()
      {
        var data = Get<Data>();
        var melee = Get<ICombatRepo>().Melee;
        var attack = data.PendingAttack;
        var step = attack == EMeleeAttack.Heavy ? 0 : data.ComboStep;

        Output(new Output.MeleeSwing(attack, step, melee.Range, melee.ArcDegrees));

        var cost = Ballistics.MeleeStaminaCost(melee, attack);
        if (cost > 0f)
        {
          Output(new Output.StaminaSpent(cost));
          data.Stamina = System.MathF.Max(data.Stamina - cost, 0f);
        }

        data.ComboStep = attack == EMeleeAttack.Light ? Ballistics.AdvanceCombo(step, melee) : 0;

        return To<Recovery>();
      }

      /// <summary>Windup: the attack is committed but has not landed yet.</summary>
      public partial record Windup : Meleeing
      {
        private double _elapsed;

        public Windup()
        {
          this.OnEnter(() => _elapsed = 0d);
        }

        protected override Transition OnTick(in Input.Tick input, bool risingTrigger)
        {
          _elapsed += input.Delta;
          return _elapsed >= WindupSeconds() ? Land() : ToSelf();
        }

        private double WindupSeconds()
        {
          var melee = Get<ICombatRepo>().Melee;
          return Get<Data>().PendingAttack == EMeleeAttack.Heavy ? melee.HeavyWindup : melee.LightWindup;
        }
      }

      /// <summary>
      /// Recovery after the hit. A light attack pressed inside the combo window
      /// chains straight into the next step instead of waiting the lockout out.
      /// </summary>
      public partial record Recovery : Meleeing
      {
        private double _elapsed;

        public Recovery()
        {
          this.OnEnter(() => _elapsed = 0d);
        }

        protected override Transition OnTick(in Input.Tick input, bool risingTrigger)
        {
          _elapsed += input.Delta;
          var melee = Get<ICombatRepo>().Melee;
          var recovery = Get<Data>().PendingAttack == EMeleeAttack.Heavy
            ? melee.HeavyRecovery
            : melee.LightRecovery;

          if (_elapsed < recovery)
          {
            return ToSelf();
          }

          Get<Data>().ComboStep = 0;
          return To<Idle>();
        }

        public override Transition On(in Input.LightAttack input)
          => _elapsed <= Get<ICombatRepo>().Melee.ComboWindow
            ? StartMelee(EMeleeAttack.Light)
            : ToSelf();
      }
    }
  }
}
