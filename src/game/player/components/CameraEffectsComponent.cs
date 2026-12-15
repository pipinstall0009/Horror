namespace Horror.Gameplay.Components;

using System;
using Godot;
using Horror.Framework;
using Horror.Framework.Components;

/// <summary>
/// Applies player camera options live: field of view, head bob while walking
/// and screen shake on damage. Keeps the camera's base local position intact so
/// the effects never drift.
/// </summary>
public sealed class CameraEffectsComponent : Component
{
  private readonly Player _player;
  private Camera3D _camera = null!;
  private Vector3 _basePosition;

  private double _bobPhase;
  private double _shakeTime;

  public CameraEffectsComponent(Player player) : base(player)
  {
    _player = player;
  }

  protected override void Ready()
  {
    _camera = _player.Camera;
    _basePosition = _camera.Position;
    _player.Repo.Damaged += OnDamaged;
    SetProcess(true);
  }

  protected override void ExitTree()
  {
    _player.Repo.Damaged -= OnDamaged;
  }

  protected override void Process(double delta)
  {
    var options = Bootstrap.Instance.Options;
    _camera.Fov = options.FieldOfView.Value;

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
