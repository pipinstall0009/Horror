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

  private readonly Horror.Logic.Options.IOptionsRepo _options;
  private readonly Player _player;

  public MouseLookComponent(Player player, Horror.Logic.Options.IOptionsRepo options) : base(player)
  {
    _options = options;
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
      if (DebugOutput.Verbose)
      {
        DebugOutput.Trace($"[DEBUG] MouseLookComponent: MouseMode={Godot.Input.MouseMode}, not captured, skipping");
      }

      return;
    }

    var options = _options;
    var sensitivity = _player.MouseRadiansPerPixel * options.MouseSensitivity.Value;
    var vertical = options.InvertYAxis.Value ? -motion.Relative.Y : motion.Relative.Y;

    _player.Yaw -= motion.Relative.X * sensitivity;
    _player.Pitch = Mathf.Clamp(
      _player.Pitch - (vertical * sensitivity),
      -MaxPitch,
      MaxPitch
    );

    _player.Rotation = new Vector3(0f, _player.Yaw, 0f);
    _player.Head.Rotation = new Vector3(_player.Pitch, 0f, 0f);

    if (DebugOutput.Verbose)
    {
      DebugOutput.Trace($"[DEBUG] MouseLook: yaw={_player.Yaw}, pitch={_player.Pitch}");
    }
  }
}
