namespace Horror.Gameplay.Components;

using Godot;
using Horror.Framework;
using Horror.Framework.Components;

/// <summary>
/// Mouse look: yaw rotates the body, pitch rotates the head. Sensitivity comes
/// from the options repo so it updates live.
/// </summary>
public sealed class MouseLookComponent : Component
{
  private const float MaxPitch = 1.45f;

  private readonly Player _player;

  public MouseLookComponent(Player player) : base(player)
  {
    _player = player;
  }

  protected override void Ready() => SetInput(true);

  protected override void Input(InputEvent @event)
  {
    if (@event is not InputEventMouseMotion motion)
    {
      return;
    }

    if (Godot.Input.MouseMode != Godot.Input.MouseModeEnum.Captured)
    {
      return;
    }

    var sensitivity = 0.0022f * Bootstrap.Instance.Options.MouseSensitivity.Value;

    _player.Yaw -= motion.Relative.X * sensitivity;
    _player.Pitch = Mathf.Clamp(
      _player.Pitch - motion.Relative.Y * sensitivity,
      -MaxPitch,
      MaxPitch
    );

    _player.Rotation = new Vector3(0f, _player.Yaw, 0f);
    _player.Head.Rotation = new Vector3(_player.Pitch, 0f, 0f);
  }
}
