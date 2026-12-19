namespace Horror.Gameplay.Weapons;

using Godot;
using Horror.Framework;
using Horror.Framework.Components;
using Horror.Gameplay.Combat;
using Horror.Logic.Combat;
using Horror.Logic.Events;
using Horror.Logic.Player;

/// <summary>
/// Drives the player's weapons: turns input into <see cref="CombatLogic"/> inputs
/// and turns its outputs into shots, swings, sounds and viewmodel animation.
/// <para>
/// Firing and melee both resolve through <see cref="HitscanResolver"/>, which only
/// knows <see cref="IDamageable"/> and <see cref="Hitbox"/>, so a new enemy, prop
/// or weapon needs no change here. The loadout itself comes from the
/// <see cref="WeaponCatalog"/> content resource.
/// </para>
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "The scene tree owns these child nodes and their attached resources.")]
public sealed class WeaponComponent : Component
{
  private const string SOURCE = "player";

  private readonly Player _player;

  private ICombatRepo _repo = null!;
  private IPlayerRepo _playerRepo = null!;
  private IEventBus _events = null!;
  private CombatLogic _logic = null!;
  private CombatLogic.IBinding _binding = null!;
  private HitscanResolver _resolver = null!;
  private ImpactEffects _effects = null!;
  private WeaponView _view = null!;
  private Camera3D? _camera;
  private float _lastYaw;
  private float _lastPitch;

  public WeaponComponent(Player player) : base(player)
  {
    _player = player;
  }

  // Ready() runs from the base constructor, before this class's fields are
  // assigned: the owner is read through Owner and everything else is set up here.
  protected override void Ready()
  {
    var player = GetOwner<Player>();
    var camera = player.Camera;

    if (camera is null)
    {
      return;
    }

    _camera = camera;

    var services = Bootstrap.Instance.Services;
    _repo = services.Get<ICombatRepo>();
    _playerRepo = services.Get<IPlayerRepo>();
    _events = Bootstrap.Instance.Events;

    services.TryGet<WeaponCatalog>(out var catalog);
    _repo.Configure(
      catalog?.ToStats() ?? System.Array.Empty<WeaponStats>(),
      catalog is not null ? catalog.StartingWeaponId : "sidearm"
    );

    // Impact feedback lives on the player so it dies with the level, but it is
    // top-level in the tree so effects stay where the hits landed.
    _effects = new ImpactEffects { Name = "CombatFx" };
    player.AddChild(_effects);

    _view = new WeaponView { Name = "WeaponView" };
    camera.AddChild(_view);

    _resolver = new HitscanResolver(_effects);

    _logic = new CombatLogic();
    _binding = _logic.Bind();
    _binding
      .Handle((in CombatLogic.Output.Fire output) => OnFire(output))
      .Handle((in CombatLogic.Output.DryFire output) => PlaySfx("dry_fire", -12f))
      .Handle((in CombatLogic.Output.ReloadStarted output) => OnReloadStarted(output))
      .Handle((in CombatLogic.Output.ReloadFinished output) => OnReloadFinished())
      .Handle((in CombatLogic.Output.MeleeStarted output) => OnMeleeStarted(output))
      .Handle((in CombatLogic.Output.MeleeSwing output) => OnMeleeSwing(output))
      .Handle((in CombatLogic.Output.BlockChanged output) => OnBlockChanged(output))
      .Handle((in CombatLogic.Output.StaminaSpent output) => _playerRepo.DrainStamina(output.Amount))
      .Handle((in CombatLogic.Output.StaminaDenied output) => PlaySfx("no_stamina", -16f))
      .Handle((in CombatLogic.Output.WeaponEquipped output) => OnWeaponEquipped())
      .Handle((in CombatLogic.Output.Staggered output) => { })
      .Handle((in CombatLogic.Output.Died output) => { })
      .Handle((in CombatLogic.Output.Jammed output) => OnJammed())
      .Handle((in CombatLogic.Output.JamCleared output) => OnJamCleared());

    _logic.Set(new CombatLogic.Data());
    _logic.Set<ICombatRepo>(_repo);
    _logic.Start();
    _logic.Input(new CombatLogic.Input.Equipped());

    _lastYaw = player.Yaw;
    _lastPitch = player.Pitch;

    SetProcess(true);
    SetPhysicsProcess(true);
    SetUnhandledInput(true);
  }

  protected override void ExitTree()
  {
    if (_logic is null)
    {
      return;
    }

    _logic.Stop();
    _binding.Dispose();
  }

  /// <summary>
  /// Called by the player when it takes a hit: a heavy blow interrupts reloading
  /// and swinging, which is what makes being hit feel like it matters.
  /// </summary>
  public void OnOwnerHit(in DamageInfo info)
  {
    if (_logic is null || !info.IsHeavy)
    {
      return;
    }

    _logic.Input(new CombatLogic.Input.Stagger(_repo.Melee.StaggerSeconds));
  }

  protected override void PhysicsProcess(double delta)
  {
    var player = GetOwner<Player>();

    var trigger = player.InputEnabled && Godot.Input.IsActionPressed("attack");
    _logic.Input(new CombatLogic.Input.Tick(delta, trigger, _playerRepo.Stamina.Value));
    _repo.Tick(delta);

    // Spread recovers while the trigger is not pulled.
    if (_repo.Current?.Stats is { } stats)
    {
      _repo.SetBloom(Ballistics.RecoverBloom(stats, _repo.Bloom.Value, delta));
    }
  }

  protected override void Process(double delta)
  {
    var player = GetOwner<Player>();

    _view.SetAiming(_repo.Aiming.Value);
    _view.SetBlocking(_repo.Blocking.Value);

    var flatSpeed = new Vector2(player.Velocity.X, player.Velocity.Z).Length();
    _view.SetMovement(flatSpeed / Mathf.Max(player.WalkSpeed * 1.8f, 0.1f));

    var yawDelta = Mathf.RadToDeg(player.Yaw - _lastYaw);
    var pitchDelta = Mathf.RadToDeg(player.Pitch - _lastPitch);

    if (Mathf.Abs(yawDelta) > 0.01f || Mathf.Abs(pitchDelta) > 0.01f)
    {
      _view.AddSway(new Vector2(yawDelta, pitchDelta));
    }

    _lastYaw = player.Yaw;
    _lastPitch = player.Pitch;
  }

  protected override void UnhandledInput(InputEvent @event)
  {
    var player = GetOwner<Player>();
    if (!player.InputEnabled)
    {
      return;
    }

    if (@event.IsActionPressed("melee"))
    {
      _logic.Input(new CombatLogic.Input.LightAttack());
    }
    else if (@event.IsActionPressed("heavy"))
    {
      _logic.Input(new CombatLogic.Input.HeavyAttack());
    }
    else if (@event.IsActionPressed("reload"))
    {
      // When jammed, reload cycles the action to clear the jam.
      if (_logic.Value is CombatLogic.State.Jammed)
      {
        _logic.Input(new CombatLogic.Input.ClearJam());
      }
      else
      {
        _logic.Input(new CombatLogic.Input.Reload());
      }
    }
    else if (@event.IsActionPressed("secondary"))
    {
      OnSecondary(true);
    }
    else if (@event.IsActionReleased("secondary"))
    {
      OnSecondary(false);
      return;
    }
    else if (@event.IsActionPressed("weapon_next"))
    {
      if (_repo.NextSlot())
      {
        OnWeaponSwitched();
      }
    }
    else if (@event.IsActionPressed("weapon_1") || @event.IsActionPressed("weapon_2") || @event.IsActionPressed("weapon_3"))
    {
      var slot = @event.IsActionPressed("weapon_1") ? 0 : @event.IsActionPressed("weapon_2") ? 1 : 2;
      if (_repo.EquipSlot(slot))
      {
        OnWeaponSwitched();
      }
    }
    else if (@event.IsActionPressed("flashlight"))
    {
      _view.ToggleFlashlight();
    }
    else
    {
      return;
    }

    player.GetViewport()?.SetInputAsHandled();
  }

  /// <summary>
  /// One button, two meanings: with a firearm it aims down the sights, with a
  /// melee weapon it raises the guard. That keeps the control scheme small.
  /// </summary>
  private void OnSecondary(bool held)
  {
    if (_repo.Ranged)
    {
      _logic.Input(new CombatLogic.Input.Aim(held));
    }
    else
    {
      _logic.Input(new CombatLogic.Input.Block(held));
    }
  }

  private void OnWeaponSwitched()
  {
    // Drop the old stance and tell the logic block to re-read the new weapon.
    _logic.Input(new CombatLogic.Input.Aim(false));
    _logic.Input(new CombatLogic.Input.Block(false));
    _logic.Input(new CombatLogic.Input.Equipped());
  }

  private void OnFire(in CombatLogic.Output.Fire output)
  {
    var camera = _camera;
    var stats = _repo.Current?.Stats;

    if (camera is null || stats is null)
    {
      return;
    }

    var outcome = _resolver.Fire(
      camera.GetWorld3D(),
      camera.GlobalPosition,
      camera.GlobalTransform.Basis,
      _player.GetRid(),
      stats,
      output.SpreadDegrees,
      output.Pellets,
      SOURCE
    );

    PlaySfx(stats.Pellets > 1 ? "shotgun" : "gunshot", -5f);
    _view.Kick(output.Recoil);
    _player.CameraEffects?.Recoil(output.Recoil * 1.5f);

    if (outcome.AnyImpact)
    {
      _effects.Tracer(_view.MuzzlePosition, outcome.Point);
    }

    _events.Publish(new GameEvents.ShotFired(stats.Id, _repo.Current?.Ammo.Ammo.Value ?? 0));

    if (outcome.HitFlesh)
    {
      _events.Publish(new GameEvents.HitLanded(true, outcome.Critical, outcome.Killed, false));
    }
  }

  private void OnReloadStarted(in CombatLogic.Output.ReloadStarted output)
  {
    _view.PlayReload(output.Seconds);
    PlaySfx("reload", -10f);
    _events.Publish(new GameEvents.ReloadStarted(_repo.CurrentId.Value, output.Seconds));
  }

  private void OnReloadFinished()
  {
    PlaySfx("reload_end", -14f);
    _events.Publish(new GameEvents.ReloadFinished(_repo.CurrentId.Value));
  }

  private void OnMeleeStarted(in CombatLogic.Output.MeleeStarted output)
  {
    var melee = _repo.Melee;
    var duration = output.Attack == EMeleeAttack.Heavy
      ? melee.HeavyWindup + melee.HeavyRecovery
      : melee.LightWindup + melee.LightRecovery;

    _view.PlayMelee(output.Attack, duration);
    PlaySfx(output.Attack == EMeleeAttack.Heavy ? "melee_heavy_swing" : "melee_swing", -9f);
  }

  private void OnMeleeSwing(in CombatLogic.Output.MeleeSwing output)
  {
    var camera = _camera;
    if (camera is null)
    {
      return;
    }

    var melee = _repo.Melee;
    var outcome = _resolver.Sweep(
      camera.GetWorld3D(),
      camera.GlobalPosition,
      camera.GlobalTransform.Basis,
      _player.GetRid(),
      melee,
      output.Attack,
      output.ComboStep,
      SOURCE
    );

    if (!outcome.HitFlesh)
    {
      return;
    }

    PlaySfx("melee_hit", -5f);
    _player.CameraEffects?.Recoil(output.Attack == EMeleeAttack.Heavy ? 5.5f : 2.5f);
    _events.Publish(new GameEvents.HitLanded(true, outcome.Critical, outcome.Killed, true));
  }

  private static void OnBlockChanged(in CombatLogic.Output.BlockChanged output)
  {
    if (output.Blocking)
    {
      PlaySfx("block", -12f);
    }
  }

  private void OnWeaponEquipped()
  {
    var stats = _repo.Current?.Stats;
    if (stats is null)
    {
      return;
    }

    _view.SetWeapon(stats.Id, stats.Mode);
    _view.SetFlashlightAvailable(stats.HasFlashlight);
    _view.PlayEquip(stats.EquipSeconds);
    PlaySfx("weapon_switch", -12f);
    _events.Publish(new GameEvents.WeaponChanged(stats.Id));
  }

  private void OnJammed()
  {
    PlaySfx("weapon_jam", -8f);
    _view.PlayJam();
  }

  private void OnJamCleared()
  {
    PlaySfx("weapon_jam_clear", -8f);
    _view.PlayJamClear();
  }

  private static void PlaySfx(string name, float volumeDb)
    => Bootstrap.Instance.AudioRepo.PlaySfx(name, volumeDb);
}
