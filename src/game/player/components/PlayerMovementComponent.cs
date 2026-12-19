namespace Horror.Gameplay.Components;

using Godot;
using Horror.Framework;
using Horror.Framework.Components;
using Horror.Logic.Player;

/// <summary>
/// Character movement: gravity, jumping, crouch speed and ground detection.
/// Reports grounded state back into <see cref="PlayerLogic"/>.
/// </summary>
public sealed class PlayerMovementComponent : Component
{
  private readonly Horror.Logic.Audio.IAudioRepo _audio;
  private readonly Player _player;

  public PlayerMovementComponent(Player player, Horror.Logic.Audio.IAudioRepo audio) : base(player)
  {
    _audio = audio;
    _player = player;
  }

  protected override void Ready() => SetPhysicsProcess(true);

  protected override void PhysicsProcess(double delta)
  {
    var player = _player;

    if (!player.InputEnabled)
    {
      if (DebugOutput.Verbose)
      {
        DebugOutput.Trace($"[DEBUG] PlayerMovementComponent: InputEnabled=false, skipping physics. Player pos={player.GlobalPosition}");
      }

      return;
    }

    var velocity = player.Velocity;
    var grounded = player.IsOnFloor();

    if (!grounded)
    {
      velocity.Y -= player.Gravity * (float)delta;
    }
    else if (player.WantsToJump)
    {
      velocity.Y = player.JumpVelocity;
      player.WantsToJump = false;
      _audio.PlaySfx("jump", -10f);
    }
    else if (velocity.Y < 0f)
    {
      velocity.Y = 0f;
    }

    var input = player.MoveInput;
    var direction = (player.GlobalTransform.Basis * new Vector3(input.X, 0f, input.Y)).LimitLength();

    var exhausted = player.Repo.Stamina.Value <= player.ExhaustedThreshold;
    var speed = player.WalkSpeed * player.SpeedMultiplier * (exhausted ? player.ExhaustedSpeedScale : 1f);

    velocity.X = direction.X * speed;
    velocity.Z = direction.Z * speed;
    player.Velocity = velocity;
    player.MoveAndSlide();

    if (DebugOutput.Verbose)
    {
      DebugOutput.Trace($"[DEBUG] PlayerMovement: input={input}, direction={direction}, speed={speed}, grounded={grounded}, vel={player.Velocity}");
    }

    player.Logic.Input(new PlayerLogic.Input.OnGrounded(player.IsOnFloor()));
  }
}
