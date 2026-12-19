namespace Horror.Logic.Combat;

using System;
using Chickensoft.LogicBlocks;

public partial class CombatLogic
{
  /// <summary>
  /// Root state. It owns the tick bookkeeping (trigger edges, stamina snapshot)
  /// and the reactions every living state shares: hit reactions, weapon switches
  /// and death.
  /// </summary>
  public partial record State : StateLogic<State>,
    IGet<Input.Tick>,
    IGet<Input.LightAttack>,
    IGet<Input.HeavyAttack>,
    IGet<Input.Reload>,
    IGet<Input.Aim>,
    IGet<Input.Block>,
    IGet<Input.Stagger>,
    IGet<Input.Equipped>,
    IGet<Input.Die>
  {
    /// <summary>Armed, idle and able to start any action.</summary>
    public partial record Idle : State
    {
      protected override Transition OnTick(in Input.Tick input, bool risingTrigger)
      {
        if (!risingTrigger)
        {
          return ToSelf();
        }

        var data = Get<Data>();
        var slot = Get<ICombatRepo>().Current;

        if (slot is null || !slot.Stats.Ranged)
        {
          return ToSelf();
        }

        if (data.AutoReload && slot.Ammo.Ammo.Value <= 0 && slot.Ammo.Reserve.Value > 0)
        {
          return To<Reloading>();
        }

        return TryFire() switch
        {
          FireResult.Fired => To<Firing>(),
          FireResult.Jammed => To<Jammed>(),
          _ => ToSelf()
        };
      }

      public override Transition On(in Input.Reload input) => TryReload();

      public override Transition On(in Input.LightAttack input) => StartMelee(EMeleeAttack.Light);

      public override Transition On(in Input.HeavyAttack input) => StartMelee(EMeleeAttack.Heavy);

      public override Transition On(in Input.Block input) => TryBlock(input.Held);
    }

    /// <summary>
    /// Shots are leaving the barrel. Automatic weapons keep firing while the
    /// trigger is held; a burst finishes its count regardless.
    /// </summary>
    public partial record Firing : State
    {
      private double _elapsed;
      private int _shotsLeft;
      private bool _freshPress;

      public Firing()
      {
        this.OnEnter(() =>
        {
          _elapsed = 0d;
          _freshPress = false;
          var stats = Get<ICombatRepo>().Current?.Stats;
          _shotsLeft = stats is { Mode: EFireMode.Burst } ? Math.Max(stats.BurstCount - 1, 0) : 0;
        });
      }

      protected override Transition OnTick(in Input.Tick input, bool risingTrigger)
      {
        if (risingTrigger)
        {
          // A press that lands during the cooldown is remembered: a click must
          // never be swallowed just because the weapon was still recovering.
          _freshPress = true;
        }

        _elapsed += input.Delta;

        var stats = Get<ICombatRepo>().Current?.Stats;
        if (stats is null || !stats.Ranged)
        {
          return To<Idle>();
        }

        if (_elapsed < Math.Max(stats.FireInterval, 0.01f))
        {
          return ToSelf();
        }

        _elapsed = 0d;

        if (_shotsLeft > 0)
        {
          _freshPress = false;

          var result = TryFire();
          if (result == FireResult.Jammed)
          {
            _shotsLeft = 0;
            return To<Jammed>();
          }
          if (result == FireResult.Dry)
          {
            _shotsLeft = 0;
            return WhenDry();
          }

          _shotsLeft--;
          return ToSelf();
        }

        var wantsShot = _freshPress || (stats.Mode == EFireMode.Auto && input.TriggerHeld);

        if (!wantsShot)
        {
          return To<Idle>();
        }

        _freshPress = false;
        var shotResult = TryFire();
        return shotResult switch
        {
          FireResult.Fired => ToSelf(),
          FireResult.Jammed => To<Jammed>(),
          _ => WhenDry()
        };
      }

      public override Transition On(in Input.Reload input) => TryReload();

      public override Transition On(in Input.LightAttack input) => StartMelee(EMeleeAttack.Light);

      public override Transition On(in Input.HeavyAttack input) => StartMelee(EMeleeAttack.Heavy);
    }

    /// <summary>Swapping magazines. Melee cancels it, which keeps melee responsive.</summary>
    public partial record Reloading : State
    {
      private double _elapsed;

      public Reloading()
      {
        this.OnEnter(() =>
        {
          _elapsed = 0d;
          Output(new Output.ReloadStarted(ReloadSeconds()));
        });
      }

      protected override Transition OnTick(in Input.Tick input, bool risingTrigger)
      {
        _elapsed += input.Delta;

        if (_elapsed < ReloadSeconds())
        {
          return ToSelf();
        }

        Get<ICombatRepo>().Current?.Ammo.Reload();
        Output(new Output.ReloadFinished());
        return To<Idle>();
      }

      public override Transition On(in Input.LightAttack input) => StartMelee(EMeleeAttack.Light);

      public override Transition On(in Input.HeavyAttack input) => StartMelee(EMeleeAttack.Heavy);

      public override Transition On(in Input.Reload input) => ToSelf();

      private double ReloadSeconds()
        => Get<ICombatRepo>().Current?.Stats.ReloadSeconds ?? 1.6d;
    }

    /// <summary>Weapon is jammed: cycling the action is required to fire again.</summary>
    public partial record Jammed : State
    {
      private double _elapsed;

      public Jammed()
      {
        this.OnEnter(() =>
        {
          _elapsed = 0d;
          Output(new Output.Jammed());
        });
      }

      protected override Transition OnTick(in Input.Tick input, bool risingTrigger)
      {
        return ToSelf();
      }

      public override Transition On(in Input.ClearJam input)
      {
        _elapsed = 0d;
        return To<ClearingJam>();
      }

      public override Transition On(in Input.Inspect input) => ToSelf();

      public override Transition On(in Input.Reload input) => ToSelf();

      public override Transition On(in Input.LightAttack input) => ToSelf();

      public override Transition On(in Input.HeavyAttack input) => ToSelf();

      public override Transition On(in Input.Block input) => ToSelf();

      public override Transition On(in Input.Aim input) => ToSelf();
    }

    /// <summary>Clearing the jam: cycling the action, timer-based.</summary>
    public partial record ClearingJam : State
    {
      private double _elapsed;

      public ClearingJam()
      {
        this.OnEnter(() => _elapsed = 0d);
      }

      protected override Transition OnTick(in Input.Tick input, bool risingTrigger)
      {
        var stats = Get<ICombatRepo>().Current?.Stats;
        var seconds = stats?.InspectSeconds ?? 1.2d;

        _elapsed += input.Delta;
        if (_elapsed >= seconds)
        {
          Output(new Output.JamCleared());
          return To<Idle>();
        }

        return ToSelf();
      }

      public override Transition On(in Input.ClearJam input) => ToSelf();

      public override Transition On(in Input.Inspect input) => ToSelf();

      public override Transition On(in Input.Reload input) => ToSelf();

      public override Transition On(in Input.LightAttack input) => ToSelf();

      public override Transition On(in Input.HeavyAttack input) => ToSelf();

      public override Transition On(in Input.Block input) => ToSelf();

      public override Transition On(in Input.Aim input) => ToSelf();
    }

    /// <summary>Guard raised: blocks frontal hits, and a bash is still available.</summary>
    public partial record Blocking : State
    {
      public Blocking()
      {
        this.OnEnter(() =>
        {
          Get<ICombatRepo>().SetBlocking(true);
          Output(new Output.BlockChanged(true));
        });

        this.OnExit(() =>
        {
          Get<ICombatRepo>().SetBlocking(false);
          Output(new Output.BlockChanged(false));
        });
      }

      protected override Transition OnTick(in Input.Tick input, bool risingTrigger)
      {
        Get<Data>().ComboStep = 0;
        return ToSelf();
      }

      public override Transition On(in Input.Block input) => input.Held ? ToSelf() : To<Idle>();

      public override Transition On(in Input.Aim input) => input.Held ? ToSelf() : To<Idle>();

      public override Transition On(in Input.LightAttack input) => StartMelee(EMeleeAttack.Light);

      public override Transition On(in Input.HeavyAttack input) => StartMelee(EMeleeAttack.Heavy);
    }

    /// <summary>Knocked about by a hit: no action until it wears off.</summary>
    public partial record Staggered : State
    {
      private double _remaining;

      public Staggered()
      {
        this.OnEnter(() =>
        {
          _remaining = Math.Max(Get<Data>().StaggerSeconds, 0d);
          Get<Data>().ComboStep = 0;
          Output(new Output.Staggered());
        });
      }

      protected override Transition OnTick(in Input.Tick input, bool risingTrigger)
      {
        _remaining -= input.Delta;
        return _remaining <= 0d ? To<Idle>() : ToSelf();
      }
    }

    /// <summary>Dead: combat is over, no input restarts it.</summary>
    public partial record Dead : State
    {
      public Dead()
      {
        this.OnEnter(() =>
        {
          var repo = Get<ICombatRepo>();
          repo.SetAiming(false);
          repo.SetBlocking(false);
          Output(new Output.Died());
        });
      }

      protected override Transition OnTick(in Input.Tick input, bool risingTrigger) => ToSelf();
    }

    // ---------------------------------------------------------------- handling

    public Transition On(in Input.Tick input) => OnTick(input, TakeTick(input));

    /// <summary>State-specific reaction to a tick; the default is "stay put".</summary>
    protected virtual Transition OnTick(in Input.Tick input, bool risingTrigger) => ToSelf();

    public virtual Transition On(in Input.LightAttack input) => ToSelf();

    public virtual Transition On(in Input.HeavyAttack input) => ToSelf();

    public virtual Transition On(in Input.Reload input) => ToSelf();

    /// <summary>
    /// Aiming is a stance rather than a state: it only changes the spread, the FOV
    /// and the viewmodel pose, so any state may toggle it.
    /// </summary>
    public virtual Transition On(in Input.Aim input)
    {
      var repo = Get<ICombatRepo>();
      repo.SetAiming(input.Held && repo.Ranged && this is not (Dead or Staggered));
      return ToSelf();
    }

    public virtual Transition On(in Input.Block input) => TryBlock(input.Held);

    public Transition On(in Input.Stagger input)
    {
      if (this is Dead)
      {
        return ToSelf();
      }

      Get<Data>().StaggerSeconds = input.Seconds;
      return To<Staggered>();
    }

    /// <summary>
    /// A weapon switch cancels whatever combat action was running: the timings of
    /// the new weapon are simply not those of the old one.
    /// </summary>
    public virtual Transition On(in Input.Equipped input)
    {
      Output(new Output.WeaponEquipped(Get<ICombatRepo>().CurrentId.Value));

      return this is Dead or Staggered or Idle ? ToSelf() : To<Idle>();
    }

    public virtual Transition On(in Input.ClearJam input) => ToSelf();

    public virtual Transition On(in Input.Inspect input) => ToSelf();

    public virtual Transition On(in Input.Die input) => this is Dead ? ToSelf() : To<Dead>();

    // ------------------------------------------------------------------ helpers

    /// <summary>Records the tick snapshot and reports a fresh trigger pull.</summary>
    private bool TakeTick(in Input.Tick input)
    {
      var data = Get<Data>();
      data.Stamina = input.Stamina;

      var rising = input.TriggerHeld && !data.TriggerHeld;
      data.TriggerHeld = input.TriggerHeld;
      return rising;
    }

    /// <summary>Result of attempting to fire.</summary>
    protected enum FireResult { Fired, Dry, Jammed }

    /// <summary>Takes one round out of the magazine and announces the shot.</summary>
    protected FireResult TryFire()
    {
      var repo = Get<ICombatRepo>();
      var slot = repo.Current;

      if (slot is null || !slot.Stats.Ranged)
      {
        return FireResult.Jammed;
      }

      if (!slot.Ammo.ConsumeShot())
      {
        Output(new Output.DryFire());
        return FireResult.Dry;
      }

      var stats = slot.Stats;

      // Horror weapons are unreliable: roll for a jam on every shot.
      if (stats.JamChance > 0f && Get<Data>().Random.NextDouble() < stats.JamChance)
      {
        Output(new Output.Jammed());
        return FireResult.Jammed;
      }

      var spread = Ballistics.SpreadDegrees(stats, repo.Bloom.Value, repo.Aiming.Value);
      repo.SetBloom(Ballistics.AddBloom(stats, repo.Bloom.Value));

      Output(new Output.Fire(spread, stats.Pellets, stats.Recoil));
      return FireResult.Fired;
    }

    /// <summary>Reacts to a magazine that ran dry mid-burst.</summary>
    protected Transition WhenDry()
    {
      var slot = Get<ICombatRepo>().Current;
      var canReload = slot is not null && slot.Ammo.Reserve.Value > 0;

      return Get<Data>().AutoReload && canReload ? To<Reloading>() : To<Idle>();
    }

    /// <summary>Starts a reload when there is something to reload with.</summary>
    protected Transition TryReload()
    {
      var slot = Get<ICombatRepo>().Current;

      if (slot is null || !slot.Stats.Ranged)
      {
        return ToSelf();
      }

      var full = slot.Ammo.Ammo.Value >= slot.Ammo.MagazineSize.Value;
      if (full || slot.Ammo.Reserve.Value <= 0)
      {
        return ToSelf();
      }

      return To<Reloading>();
    }

    /// <summary>Raises the guard — only a melee-ready weapon can block.</summary>
    protected Transition TryBlock(bool held)
    {
      if (!held || Get<ICombatRepo>().Ranged)
      {
        return ToSelf();
      }

      return To<Blocking>();
    }

    /// <summary>Begins a melee attack, if the player has the stamina for it.</summary>
    protected Transition StartMelee(EMeleeAttack attack)
    {
      var data = Get<Data>();
      var melee = Get<ICombatRepo>().Melee;

      if (data.Stamina < Ballistics.MeleeStaminaCost(melee, attack))
      {
        Output(new Output.StaminaDenied());
        return ToSelf();
      }

      data.PendingAttack = attack;
      Output(new Output.MeleeStarted(attack));

      return To<Meleeing.Windup>();
    }
  }
}
