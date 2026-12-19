namespace Horror.Gameplay.Components;

using System;
using Godot;
using Horror.Framework;
using Horror.Framework.Components;
using Horror.Logic.Combat;

/// <summary>
/// Applies player camera options live: field of view, head bob while walking,
/// screen shake on damage and the recoil punch that firing adds. Keeps the
/// camera's base local position intact so the effects never drift.
/// </summary>
public sealed class CameraEffectsComponent : Component
{
  private readonly Player _player;
  private Camera3D _camera = null!;
  private ICombatRepo? _combat;
  private Vector3 _basePosition;
  private Vector2 _recoil;

  private double _bobPhase;
  private double _shakeTime;

  public CameraEffectsComponent(Player player) : base(player)
  {
    _player = player;
  }

  // Ready() and ExitTree() are driven by the ComponentManager and run from the
  // base constructor, i.e. before the fields below are assigned: read the owner
  // through Owner instead of the cached field.
  protected override void Ready()
  {
    var player = GetOwner<Player>();

    // A damaged player scene may have no camera: skip the effects instead of
    // throwing inside Player._Ready.
    if (player.Camera is null)
    {
      return;
    }

    _camera = player.Camera;
    _basePosition = _camera.Position;
    player.Repo.Damaged += OnDamaged;

    // Optional: aiming narrows the field of view, which is a combat fact rather
    // than a camera option.
    Bootstrap.Instance.Services.TryGet<ICombatRepo>(out _combat);

    SetProcess(true);
  }

  protected override void ExitTree()
  {
    if (_camera is null)
    {
      return;
    }

    GetOwner<Player>().Repo.Damaged -= OnDamaged;
  }

  /// <summary>Adds a recoil kick to the view; <paramref name="amount"/> is in degrees.</summary>
  public void Recoil(float amount)
  {
    if (_camera is null || amount <= 0f)
    {
      return;
    }

    _recoil.X += Mathf.Clamp(amount, 0f, 9f);
    _recoil.Y += (float)GD.RandRange(-amount, amount) * 0.35f;
  }

  protected override void Process(double delta)
  {
    var options = Bootstrap.Instance.Options;
    var step = (float)delta;

    // Aims down the sights: narrow the field of view towards the weapon's scale.
    var targetFov = options.FieldOfView.Value;
    if (_combat?.Aiming.Value == true && _combat.Current?.Stats is { } stats)
    {
      targetFov *= stats.AimFovScale;
    }

    _camera.Fov = Mathf.Lerp(_camera.Fov, targetFov, 1f - Mathf.Exp(-11f * step));

    // Recoil springs back to zero.
    _recoil = _recoil.Lerp(Vector2.Zero, 1f - Mathf.Exp(-9f * step));
    if (_recoil.LengthSquared() > 0.000001f)
    {
      _camera.RotationDegrees = new Vector3(_recoil.X, _recoil.Y, 0f);
    }

    var offset = Vector3.Zero;
    var moving = _player.InputEnabled
      && _player.MoveInput.LengthSquared() > 0.01f
      && _player.IsOnFloor();

    if (options.HeadBob.Value && moving)
    {
      _bobPhase += delta * 10.0;
      offset.Y += (float)Math.Sin(_bobPhase) * 0.035f;
      offset.X += (float)Math.Sin(_bobPhase * 0.5) * 0.02f;
    }
    else
    {
      _bobPhase = 0d;
    }

    if (_shakeTime > 0d)
    {
      _shakeTime -= delta;
      var amplitude = (float)Math.Max(_shakeTime, 0d) * 0.25f;
      offset += new Vector3(
        (float)GD.RandRange(-amplitude, amplitude),
        (float)GD.RandRange(-amplitude, amplitude),
        0f
      );
    }

    _camera.Position = _basePosition + offset;
  }

  private void OnDamaged()
  {
    if (Bootstrap.Instance.Options.ScreenShake.Value)
    {
      _shakeTime = 0.35d;
    }
  }
}
