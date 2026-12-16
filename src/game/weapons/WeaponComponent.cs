namespace Horror.Gameplay.Weapons;

using Godot;
using Horror.Framework;
using Horror.Framework.Components;
using Horror.Gameplay.Combat;
using Horror.Logic.Combat;

/// <summary>
/// Player weapon: drives <see cref="WeaponLogic"/> from input, traces shots from
/// the camera and applies damage through <see cref="IDamageable"/>. The hit test
/// only knows the damageable interface, so any new enemy or prop works unchanged.
/// </summary>
public sealed class WeaponComponent : Component
{
  /// <summary>Physics layers 1 (World) and 5 (Enemy).</summary>
  private const uint HIT_MASK = 1 | 16;

  private readonly Player _player;
  private WeaponDefinition? _definition;
  private Camera3D? _camera;
  private IWeaponRepo _repo = null!;
  private WeaponLogic _logic = null!;
  private WeaponLogic.IBinding _binding = null!;

  public WeaponComponent(Player player) : base(player)
  {
    _player = player;
  }

  // Ready() runs from the base constructor, before this class's fields are
  // assigned: the owner is read through Owner and everything else is set up here.
  protected override void Ready()
  {
    var player = GetOwner<Player>();
    _camera = player.Camera;

    if (_camera is null)
    {
      return;
    }

    Bootstrap.Instance.Services.TryGet<WeaponDefinition>(out _definition);
    _repo = Bootstrap.Instance.Services.Get<IWeaponRepo>();

    var magazine = _definition?.MagazineSize ?? 12;
    _repo.Configure(magazine, magazine, _definition?.ReserveAmmo ?? 36);

    _logic = new WeaponLogic();
    _binding = _logic.Bind();
    _binding
      .Handle((in WeaponLogic.Output.Fire output) => OnFire(output))
      .Handle((in WeaponLogic.Output.DryFire output) => PlaySfx("dry_fire", -16f))
      .Handle((in WeaponLogic.Output.ReloadStarted output) => PlaySfx("reload", -12f));

    _logic.Set(new WeaponLogic.Data
    {
      Damage = _definition?.Damage ?? 24,
      Range = _definition?.Range ?? 60f,
      FireInterval = _definition?.FireInterval ?? 0.22f,
      ReloadSeconds = _definition?.ReloadSeconds ?? 1.6d,
    });
    _logic.Set<IWeaponRepo>(_repo);
    _logic.Start();

    SetPhysicsProcess(true);
    SetUnhandledInput(true);
  }

  protected override void ExitTree()
  {
    if (_binding is null)
    {
      return;
    }

    _logic.Stop();
    _binding.Dispose();
  }

  protected override void PhysicsProcess(double delta)
    => _logic.Input(new WeaponLogic.Input.Tick(delta));

  protected override void UnhandledInput(InputEvent @event)
  {
    if (!_player.InputEnabled)
    {
      return;
    }

    if (@event.IsActionPressed("attack"))
    {
      _logic.Input(new WeaponLogic.Input.TriggerDown());
    }
    else if (@event.IsActionPressed("reload"))
    {
      _logic.Input(new WeaponLogic.Input.Reload());
    }
  }

  private void OnFire(in WeaponLogic.Output.Fire output)
  {
    PlaySfx("gunshot", -6f);

    var camera = _camera;
    var space = camera?.GetWorld3D()?.DirectSpaceState;
    if (camera is null || space is null)
    {
      return;
    }

    var from = camera.GlobalPosition;
    var to = from - camera.GlobalTransform.Basis.Z.Normalized() * output.Range;

    var query = PhysicsRayQueryParameters3D.Create(from, to, HIT_MASK);
    query.Exclude = new Godot.Collections.Array<Rid> { _player.GetRid() };

    var result = space.IntersectRay(query);
    if (result.Count == 0)
    {
      return;
    }

    var damageable = DamageTargets.Find(result["collider"].As<GodotObject>() as Node);
    if (damageable is null || !damageable.IsAlive)
    {
      return;
    }

    var point = (Vector3)result["position"];
    damageable.ApplyDamage(new DamageInfo(output.Damage, "player", point));
  }

  private static void PlaySfx(string name, float volumeDb)
    => Bootstrap.Instance.AudioRepo.PlaySfx(name, volumeDb);
}
