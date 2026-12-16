namespace Horror.Gameplay;

using Godot;
using Horror.Framework;

/// <summary>
/// Simple test enemy: idles until the player is in range, then chases and
/// attacks on contact. Damage scales with the difficulty option.
/// </summary>
public partial class Enemy : CharacterBody3D
{
  [Export] public float MoveSpeed { get; set; } = 2.6f;
  [Export] public float DetectRange { get; set; } = 18f;
  [Export] public float AttackRange { get; set; } = 1.5f;
  [Export] public int BaseDamage { get; set; } = 12;
  [Export] public float AttackInterval { get; set; } = 1.1f;
  [Export] public float Gravity { get; set; } = 14f;

  private Player? _target;
  private float _attackTimer;

  public override void _Ready()
  {
    AddToGroup("enemy");
  }

  public override void _PhysicsProcess(double delta)
  {
    // Drop a stale target: the player is freed on level unload.
    if (_target is not null && !IsInstanceValid(_target))
    {
      _target = null;
    }

    _target ??= GetTree().GetFirstNodeInGroup("player") as Player;

    var velocity = Velocity;

    if (!IsOnFloor())
    {
      velocity.Y -= Gravity * (float)delta;
    }
    else if (velocity.Y < 0f)
    {
      velocity.Y = 0f;
    }

    var moving = false;
    if (_target is not null && _target.Repo is not null && _target.Repo.Health.Value > 0)
    {
      var toPlayer = _target.GlobalPosition - GlobalPosition;
      toPlayer.Y = 0f;
      var distance = toPlayer.Length();

      if (distance > 0.01f && distance < DetectRange)
      {
        var direction = toPlayer / distance;
        var speed = MoveSpeed * DifficultySpeedMultiplier();
        velocity.X = direction.X * speed;
        velocity.Z = direction.Z * speed;
        moving = true;

        var flatTarget = new Vector3(_target.GlobalPosition.X, GlobalPosition.Y, _target.GlobalPosition.Z);
        LookAt(flatTarget, Vector3.Up);

        _attackTimer -= (float)delta;
        if (distance <= AttackRange && _attackTimer <= 0f)
        {
          Attack();
          _attackTimer = AttackInterval;
        }
      }
    }

    if (!moving)
    {
      velocity.X = 0f;
      velocity.Z = 0f;
    }

    Velocity = velocity;
    MoveAndSlide();
  }

  private void Attack()
  {
    if (_target is null || _target.Repo is null)
    {
      return;
    }

    var difficulty = Bootstrap.Instance.Options.Difficulty.Value;
    var multiplier = difficulty switch
    {
      0 => 0.6f,
      2 => 1.6f,
      _ => 1f,
    };

    _target.Repo.Damage((int)(BaseDamage * multiplier));
  }

  private static float DifficultySpeedMultiplier()
    => Bootstrap.Instance.Options.Difficulty.Value switch
    {
      0 => 0.8f,
      2 => 1.25f,
      _ => 1f,
    };
}
