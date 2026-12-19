namespace Horror.Gameplay;

using Godot;
using Horror.Framework;
using Horror.Gameplay.Combat;
using Horror.Logic.Combat;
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
  internal Horror.Logic.Session.RunRules Rules { get; set; } = new();
  internal int SpawnIndex { get; set; }
  private System.Random _patrol = null!;
  private float _damageScale;
  private float _speedScale;

  /// <summary>How long a heavy hit knocks the enemy's AI out.</summary>
  private const double HIT_REACTION_SECONDS = 0.32d;

  /// <summary>How fast a knockback impulse bleeds off, in m/s².</summary>
  private const float KNOCKBACK_DECAY = 26f;

  [Export] public string Kind { get; set; } = "default";
  [Export] public int MaxHealth { get; set; } = 100;
  [Export] public float MoveSpeed { get; set; } = 2.6f;
  [Export] public float DetectRange { get; set; } = 18f;
  [Export] public float AttackRange { get; set; } = 1.6f;
  [Export] public int BaseDamage { get; set; } = 12;
  [Export] public float AttackInterval { get; set; } = 1.1f;
  [Export] public float Gravity { get; set; } = 14f;
  [Export] public float PatrolRadius { get; set; } = 8f;

  /// <summary>
  /// How far the enemy traces for the player. 0 means twice its detect range, so an
  /// enemy that already noticed the player keeps seeing it a little further out
  /// instead of losing it exactly on the detect radius.
  /// </summary>
  [Export] public float SightRange { get; set; }

  /// <summary>Seconds between sight samples. Sight is not traced every frame.</summary>
  [Export] public float SightSampleInterval { get; set; } = 0.15f;

  private readonly EnemyRepo _repo = new();
  private readonly EnemyLogic _logic = new();

  private EnemyLogic.IBinding _binding = null!;
  private Player? _target;
  private MeshInstance3D? _mesh;
  private PerceptionCadence _perception = new();
  private float _sightRange;
  private Vector3 _home;
  private Vector3 _moveTarget;
  private Vector3 _knockback;
  private float _moveSpeed;
  private bool _moving;

  public IEnemyRepo Repo => _repo;

  public bool IsAlive => _repo.IsAlive;

  public override void _Ready()
  {
    AddToGroup("enemy");
    _home = GlobalPosition;
    _mesh = GetNodeOrNull<MeshInstance3D>("Mesh");
    EnsureHitboxes();

    var rules = Rules;
    _patrol = new System.Random(rules.StreamSeed(100 + SpawnIndex));
    _damageScale = rules.Profile.EnemyDamageMul;
    _speedScale = rules.Setup.Difficulty switch
    {
      Horror.Logic.Menu.Difficulty.Normal => 1f,
      Horror.Logic.Menu.Difficulty.Story => 0.8f,
      Horror.Logic.Menu.Difficulty.Nightmare => 1.25f,
      _ => 1f,
    };
    _sightRange = SightRange > 0f ? SightRange : Mathf.Max(DetectRange * 2f, DetectRange + 6f);
    _sightRange *= rules.Profile.EnemySightMul;
    // Staggered by instance, so a group of enemies does not trace its rays on the
    // same frame.
    _perception = new PerceptionCadence(SightSampleInterval, SpawnIndex * 37 % 100 / 100d);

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
      ApplyKnockback(ref velocity, delta);

      var speed = _moveSpeed * _speedScale;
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

  /// <summary>
  /// Takes a hit, reacts to it and keeps fighting: the impulse becomes knockback,
  /// a heavy or critical hit staggers the AI, and every hit plays a flinch. The
  /// amount and the zone were decided by <c>Ballistics</c> before it got here.
  /// </summary>
  public void ApplyDamage(in DamageInfo info)
  {
    if (!_repo.IsAlive)
    {
      return;
    }

    _repo.Damage(info.Amount);

    if (!_repo.IsAlive)
    {
      return;
    }

    if (info.Impulse > 0f && !info.Direction.IsZeroApprox())
    {
      _knockback += info.Direction.Normalized() * info.Impulse;
    }

    Flinch(info.Zone);

    if (info.IsHeavy)
    {
      _logic.Input(new EnemyLogic.Input.Stagger(
        info.Zone == EHitZone.Head
          ? HIT_REACTION_SECONDS * 1.8
          : HIT_REACTION_SECONDS
      ));
    }
  }

  /// <summary>Carries the knockback impulse and bleeds it off.</summary>
  private void ApplyKnockback(ref Vector3 velocity, double delta)
  {
    if (_knockback.LengthSquared() <= 0.0001f)
    {
      return;
    }

    velocity += _knockback;

    var decay = KNOCKBACK_DECAY * (float)delta;
    _knockback = _knockback.Length() <= decay ? Vector3.Zero : _knockback - (_knockback.Normalized() * decay);
  }

  /// <summary>A short squash so a hit reads even when the enemy does not flinch.</summary>
  private void Flinch(EHitZone zone)
  {
    PlaySfx(zone == EHitZone.Head ? "enemy_head_hit" : "enemy_hurt", -9f);

    if (_mesh is null)
    {
      return;
    }

    var strength = zone == EHitZone.Head ? 0.22f : 0.12f;
    var tween = CreateTween();
    tween.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    tween.TweenProperty(_mesh, "scale", new Vector3(1f + strength, 1f - strength, 1f + strength), 0.05f);
    tween.TweenProperty(_mesh, "scale", Vector3.One, 0.2f);
  }

  /// <summary>
  /// Bullets resolve against <see cref="Hitbox"/> nodes, which the enemy scene
  /// provides. A scene without any still has to be hurtable, so a body hitbox
  /// mirroring the collision shape is added here.
  /// </summary>
  private void EnsureHitboxes()
  {
    var children = GetChildren();
    using var childrenStorage = (Godot.Collections.Array)children;
    foreach (var child in children)
    {
      if (child is Hitbox)
      {
        return;
      }
    }

    var collision = GetNodeOrNull<CollisionShape3D>("Collision");
    if (collision?.Shape is null)
    {
      return;
    }

    var hitbox = new Hitbox
    {
      Name = "HitboxBody",
      Zone = EHitZone.Body,
      CollisionLayer = HitscanResolver.HitboxLayer,
      CollisionMask = 0,
    };

    hitbox.AddChild(new CollisionShape3D
    {
      Name = "Shape",
      Shape = (Shape3D)collision.Shape.Duplicate(),
      Transform = collision.Transform,
    });

    AddChild(hitbox);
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

    // Collapse instead of vanishing: the fight needs to read as finished.
    if (_mesh is null)
    {
      QueueFree();
      return;
    }

    var tween = CreateTween();
    tween.SetParallel(true);
    tween.TweenProperty(_mesh, "rotation_degrees:z", 86f, 0.45f);
    tween.TweenProperty(_mesh, "position:y", 0.22f, 0.45f);
    tween.TweenProperty(_mesh, "scale", new Vector3(1.1f, 0.3f, 1.1f), 0.45f);
    tween.SetParallel(false);
    tween.TweenInterval(1.1f);
    tween.TweenCallback(Callable.From(QueueFree));
  }

  private void FeedPerception(double delta)
  {
    _target = ResolveTarget();

    var distance = _target is not null ? FlatDistance(_target.GlobalPosition) : float.MaxValue;
    var playerX = _target?.GlobalPosition.X ?? 0f;
    var playerZ = _target?.GlobalPosition.Z ?? 0f;

    // The clock runs every frame; the ray does not. Distance is nearly free and is
    // reported every frame (the AI needs it for its ranges), while sight is sampled
    // on the cadence — and only for a player close enough to be seen at all.
    var sampleDue = _perception.Advance(delta);

    if (_target is null)
    {
      _perception.Forget();
    }
    else if (sampleDue)
    {
      _perception.Sample(distance <= _sightRange && HasLineOfSight(_target));
    }

    _logic.Input(new EnemyLogic.Input.Perception(_perception.Visible, distance, playerX, playerZ));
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

    var from = GlobalPosition + (Vector3.Up * 1.4f);
    var to = target.GlobalPosition + (Vector3.Up * 1.2f);

    var excluded = new Godot.Collections.Array<Rid> { GetRid() };
    using var excludedStorage = (Godot.Collections.Array)excluded;
    using var query = PhysicsRayQueryParameters3D.Create(from, to, WORLD_MASK, excluded);

    using var result = space.IntersectRay(query);
    return result.Count == 0;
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
    var angle = _patrol.NextDouble() * System.Math.Tau;
    var radius = PatrolRadius * (0.35d + (0.65d * _patrol.NextDouble()));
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

    if (GlobalPosition.DistanceTo(target.GlobalPosition) > AttackRange || !HasLineOfSight(target))
    {
      return;
    }

    var amount = (int)(damage * _damageScale);
    target.ApplyDamage(new DamageInfo(amount, Kind, GlobalPosition));
  }

  private static void PlaySfx(string name, float volumeDb)
    => Bootstrap.Instance.AudioRepo.PlaySfx(name, volumeDb);
}
