namespace Horror.Logic.Combat;

using Chickensoft.LogicBlocks;

public partial class WeaponLogic
{
  /// <summary>
  /// Base state. Every input is handled with a "do nothing" default so a state
  /// can never receive an unhandled input; individual states override what they
  /// care about.
  /// </summary>
  public partial record State : StateLogic<State>,
    IGet<Input.Tick>,
    IGet<Input.TriggerDown>,
    IGet<Input.Reload>
  {
    public virtual Transition On(in Input.Tick input) => ToSelf();

    public virtual Transition On(in Input.TriggerDown input) => ToSelf();

    public virtual Transition On(in Input.Reload input) => ToSelf();
  }

  public partial record State
  {
    /// <summary>Ready to fire.</summary>
    public partial record Idle : State
    {
      public override Transition On(in Input.Reload input)
      {
        Output(new Output.ReloadStarted());
        return To<Reloading>();
      }

      public override Transition On(in Input.TriggerDown input)
      {
        var weapon = Get<IWeaponRepo>();
        if (!weapon.ConsumeShot())
        {
          Output(new Output.DryFire());
          return To<Empty>();
        }

        var data = Get<Data>();
        Output(new Output.Fire(data.Damage, data.Range));
        return To<Cooldown>();
      }
    }

    /// <summary>Waiting out the fire rate between shots.</summary>
    public partial record Cooldown : State
    {
      private double _elapsed;

      public override Transition On(in Input.Tick input)
      {
        _elapsed += input.Delta;
        return _elapsed >= Get<Data>().FireInterval ? To<Idle>() : ToSelf();
      }

      public override Transition On(in Input.Reload input)
      {
        Output(new Output.ReloadStarted());
        return To<Reloading>();
      }
    }

    /// <summary>Swapping magazines; ignores the trigger until it finishes.</summary>
    public partial record Reloading : State
    {
      private double _elapsed;

      public override Transition On(in Input.Tick input)
      {
        _elapsed += input.Delta;
        if (_elapsed < Get<Data>().ReloadSeconds)
        {
          return ToSelf();
        }

        Get<IWeaponRepo>().Reload();
        Output(new Output.ReloadFinished());
        return To<Idle>();
      }
    }

    /// <summary>Out of ammo: only a reload (or a manual refill) gets out of here.</summary>
    public partial record Empty : State
    {
      public Empty()
      {
        this.OnEnter(() => Output(new Output.DryFire()));
      }

      public override Transition On(in Input.Tick input)
        => Get<IWeaponRepo>().CanFire ? To<Idle>() : ToSelf();

      public override Transition On(in Input.TriggerDown input) => ToSelf();

      public override Transition On(in Input.Reload input)
      {
        Output(new Output.ReloadStarted());
        return To<Reloading>();
      }
    }
  }
}
