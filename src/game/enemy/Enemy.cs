namespace Horror.Gameplay;

using Godot;
using Horror.Framework;
using Horror.Gameplay.Combat;
using Horror.Logic.Enemies;
using Horror.Logic.Events;

/// <summary>
/// Enemy shell: feeds perception into <see cref="EnemyLogic"/>, turns its outputs
/// into movement, sounds and damage, and exposes itself as an
/// <see cref="IDamageable"/>. Every decision lives in the (unit-tested) logic
/// block; this node only moves and talks to the engine.
/// </summary>
public partial class Enemy : CharacterBody3D, IDamageable
{
  private const uint WORLD_MASK = 1;

  [Export] public string Kind { get; set; } = "default";
  [Export] public int MaxHealth { get; set; } = 100;
  [Export] public float MoveSpeed { get; set; } = 2.6f;
  [Export] public float DetectRange { get; set; } = 18f;
  [Export] public float AttackRange { get; set; } = 1.6f;
  [Export] public int BaseDamage { get; set; } = 12;
  [Export] public float AttackInterval { get; set; } = 1.1f;
  [Export] public float Gravity { get; set; } = 14f;
  [Export] public float PatrolRadius { get; set; } = 8f;

  private readonly EnemyRepo _repo = new();
  private readonly EnemyLogic _logic = new();

  private EnemyLogic.IBinding _binding = null!;
  private Player? _target;
  private Vector3 _home;
  private Vector3 _moveTarget;
  private float _moveSpeed;
  private bool _moving;

  public IEnemyRepo Repo => _repo;

  public bool IsAlive => _repo.IsAlive;

  public override void _Ready()
  {
    AddToGroup("enemy");
    _home = GlobalPosition;

    _binding = _logic.Bind();
    _binding
      .Handle((in EnemyLogic.Output.MoveTo output) => OnMoveTo(output))
      .Handle((in EnemyLogic.Output.Stop output) => _moving = false)
      .Handle((in EnemyLogic.Output.FaceTo output) => FaceTowards(output.X, output.Z))
      .Handle((in EnemyLogic.Output.Attack output) => OnAttack(output.Damage))
      .Handle((in EnemyLogic.Output.Alerted output) => PlaySfx("alert", -14f))
      .Handle((in EnemyLogic.Output.LostPlayer output) => PlaySfx("lost", -18f))
      .Handle((in EnemyLogic.Output.RequestPatrolTarget output) => RequestPatrolTarget())
      .Handle((in EnemyLogic.Output.Died output) => OnDied());

    _logic.Set(new EnemyLogic.Data
    {
      MoveSpeed = MoveSpeed,
      DetectRange = DetectRange,
      AttackRange = AttackRange,
      AttackInterval = AttackInterval,
      BaseDamage = BaseDamage,
    });
    _logic.Set<IEnemyRepo>(_repo);
    _logic.Start();

    _repo.SetMaxHealth(MaxHealth);
  }

  public override void _ExitTree()
  {
    _logic.Stop();
    _binding.Dispose();
    _repo.Dispose();
  }

  public override void _PhysicsProcess(double delta)
  {
    var velocity = Velocity;

    if (!IsOnFloor())
    {
      velocity.Y -= Gravity * (float)delta;
    }
    else if (velocity.Y < 0f)
    {
      velocity.Y = 0f;
    }

    if (_repo.IsAlive)
    {
      FeedPerception(delta);

      var speed = _moveSpeed * DifficultySpeedMultiplier();
      var toTarget = _moveTarget - GlobalPosition;
      toTarget.Y = 0f;

      if (_moving && toTarget.LengthSquared() > 0.09f)
      {
        var direction = toTarget.Normalized();
        velocity.X = direction.X * speed;
        velocity.Z = direction.Z * speed;
      }
      else
      {
        velocity.X = 0f;
        velocity.Z = 0f;
      }
    }
    else
    {
      velocity.X = 0f;
      velocity.Z = 0f;
    }

    Velocity = velocity;
    MoveAndSlide();
  }

  public void ApplyDamage(in DamageInfo info)
  {
    if (!_repo.IsAlive)
    {
      return;
    }

    _repo.Damage(info.Amount);
  }

  private void FeedPerception(double delta)
  {
    _target = ResolveTarget();

    var visible = _target is not null && HasLineOfSight(_target);
    var distance = _target is not null ? FlatDistance(_target.GlobalPosition) : float.MaxValue;
    var playerX = _target?.GlobalPosition.X ?? 0f;
    var playerZ = _target?.GlobalPosition.Z ?? 0f;

    _logic.Input(new EnemyLogic.Input.Perception(visible, distance, playerX, playerZ));
    _logic.Input(new EnemyLogic.Input.Tick(delta));
  }

  private Player? ResolveTarget()
  {
    // Drop a stale reference: the player is freed on level unload.
    if (_target is not null && !IsInstanceValid(_target))
    {
      _target = null;
    }

    return _target ??= GetTree().GetFirstNodeInGroup("player") as Player;
  }

  private bool HasLineOfSight(Player target)
  {
    var space = GetWorld3D()?.DirectSpaceState;
    if (space is null)
    {
      return false;
    }

    var from = GlobalPosition + Vector3.Up * 1.4f;
    var to = target.GlobalPosition + Vector3.Up * 1.2f;

    var query = PhysicsRayQueryParameters3D.Create(from, to, WORLD_MASK);
    query.Exclude = new Godot.Collections.Array<Rid> { GetRid() };

    return space.IntersectRay(query).Count == 0;
  }

  private float FlatDistance(Vector3 other)
  {
    var delta = other - GlobalPosition;
    delta.Y = 0f;
    return delta.Length();
  }

  private void OnMoveTo(in EnemyLogic.Output.MoveTo output)
  {
    _moveTarget = new Vector3(output.X, GlobalPosition.Y, output.Z);
    _moveSpeed = output.Speed;
    _moving = true;
  }

  private void FaceTowards(float x, float z)
  {
    var flat = new Vector3(x, GlobalPosition.Y, z);
    if (GlobalPosition.DistanceSquaredTo(flat) > 0.01f)
    {
      LookAt(flat, Vector3.Up);
    }
  }

  /// <summary>
  /// Answers the logic block's patrol request on the next frame so the input is
  /// never queued while the block is still entering a state.
  /// </summary>
  private void RequestPatrolTarget()
  {
    var angle = GD.RandRange(0d, System.Math.Tau);
    var radius = GD.RandRange(PatrolRadius * 0.35d, PatrolRadius);
    var point = _home + new Vector3(
      (float)(System.Math.Cos(angle) * radius),
      0f,
      (float)(System.Math.Sin(angle) * radius)
    );

    CallDeferred(MethodName.OnPatrolTargetReady, point.X, point.Z);
  }

  private void OnPatrolTargetReady(float x, float z)
    => _logic.Input(new EnemyLogic.Input.PatrolTarget(x, z));

  private void OnAttack(int damage)
  {
    var target = ResolveTarget();
    if (target is null || !target.IsAlive)
    {
      return;
    }

    if (FlatDistance(target.GlobalPosition) > AttackRange + 0.75f)
    {
      return;
    }

    var amount = (int)(damage * DifficultyDamageMultiplier());
    target.ApplyDamage(new DamageInfo(amount, Kind, GlobalPosition));
  }

  private void OnDied()
  {
    Bootstrap.Instance.Events.Publish(new GameEvents.EnemyDied(
      Kind,
      GlobalPosition.X,
      GlobalPosition.Y,
      GlobalPosition.Z
    ));
    PlaySfx("enemy_death", -10f);

    CollisionLayer = 0;
    CollisionMask = 0;
    SetPhysicsProcess(false);
    _target = null;
    QueueFree();
  }

  private static void PlaySfx(string name, float volumeDb)
    => Bootstrap.Instance.AudioRepo.PlaySfx(name, volumeDb);

  private static float DifficultySpeedMultiplier()
    => Bootstrap.Instance.Options.Difficulty.Value switch
    {
      0 => 0.8f,
      2 => 1.25f,
      _ => 1f,
    };

  private static float DifficultyDamageMultiplier()
    => Bootstrap.Instance.Options.Difficulty.Value switch
    {
      0 => 0.6f,
      2 => 1.6f,
      _ => 1f,
    };
}
