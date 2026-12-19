namespace Horror.Gameplay.Combat;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Logic.Combat;

/// <summary>Aggregated result of one shot or swing, for feedback and events.</summary>
public readonly record struct ShotOutcome(
  bool HitFlesh,
  bool Critical,
  bool Killed,
  bool HitWorld,
  bool AnyImpact,
  Vector3 Point,
  Vector3 Normal);

/// <summary>
/// Turns a combat output into hits: a traced shot with its pellet spread, or a
/// sweeping melee arc. It only uses <see cref="IDamageable"/> and
/// <see cref="Hitbox"/>, so any new damageable thing works without touching this
/// file, and all the maths it applies comes from <see cref="Ballistics"/>.
/// </summary>
public sealed class HitscanResolver
{
  /// <summary>Physics layer 6, where every <see cref="Hitbox"/> lives.</summary>
  public const uint HitboxLayer = 32;

  /// <summary>
  /// Physics layers 1 (World) and 6 (Hitbox). Bullets deliberately ignore the
  /// enemy body capsule: hit resolution goes through <see cref="Hitbox"/> nodes so
  /// zones are exact, and an entity without hitboxes gets a body hitbox added at
  /// spawn.
  /// </summary>
  public const uint HitMask = 1 | HitboxLayer;

  private readonly Dictionary<ulong, MeleeCandidate> _targets = new();
  private readonly Random _random;
  private readonly ImpactEffects? _effects;

  public HitscanResolver(ImpactEffects? effects = null, int? seed = null)
  {
    _effects = effects;
    _random = new Random(seed ?? 0);
  }

  /// <summary>Fires one shot of <paramref name="pellets"/> projectiles inside the cone.</summary>
  public ShotOutcome Fire(
    World3D? world,
    Vector3 origin,
    Basis basis,
    Rid exclude,
    in WeaponStats stats,
    float spreadDegrees,
    int pellets,
    string source)
  {
    var space = world?.DirectSpaceState;
    if (space is null)
    {
      return default;
    }

    var hitFlesh = false;
    var critical = false;
    var killed = false;
    var hitWorld = false;
    var any = false;
    var point = Vector3.Zero;
    var normal = Vector3.Up;

    for (var i = 0; i < Math.Max(pellets, 1); i++)
    {
      var direction = SpreadDirection(basis, spreadDegrees);
      using var hit = Trace(space, origin, origin + (direction * stats.Range), exclude);
      if (hit is null)
      {
        continue;
      }

      var value = hit;
      var collider = value["collider"].As<GodotObject>() as Node;
      var position = value["position"].AsVector3();
      var surface = value["normal"].AsVector3();
      var hitbox = collider as Hitbox;
      var target = hitbox?.ResolveTarget() ?? DamageTargets.Find(collider);

      if (!any)
      {
        any = true;
        point = position;
        normal = surface;
      }

      if (target is null || !target.IsAlive)
      {
        hitWorld = true;
        _effects?.Spawn(position, surface, ImpactKindOf(collider), direction);
        continue;
      }

      var zone = hitbox?.Zone ?? EHitZone.Body;
      var distance = origin.DistanceTo(position);
      var damage = Ballistics.DamageAt(stats, distance, zone);
      var impulse = Ballistics.Impulse(stats, zone) * (hitbox?.KnockbackMultiplier ?? 1f);

      target.ApplyDamage(new DamageInfo(
        damage,
        source,
        position,
        direction,
        impulse,
        zone,
        zone == EHitZone.Head
      ));

      hitFlesh = true;
      critical |= zone == EHitZone.Head;
      killed |= !target.IsAlive;

      _effects?.Spawn(position, surface, ImpactKind.Flesh, direction);
    }

    return new ShotOutcome(hitFlesh, critical, killed, hitWorld, any, point, normal);
  }

  /// <summary>Sweeps a melee arc and hits every living target inside it once.</summary>
  public ShotOutcome Sweep(
    World3D? world,
    Vector3 origin,
    Basis basis,
    Rid exclude,
    in MeleeStats melee,
    EMeleeAttack attack,
    int comboStep,
    string source)
  {
    var space = world?.DirectSpaceState;
    if (space is null)
    {
      return default;
    }

    var forward = -basis.Z.Normalized();
    var reach = MathF.Max(melee.Range, 0.5f);
    var excluded = new Godot.Collections.Array<Rid> { exclude };
    using var excludedStorage = (Godot.Collections.Array)excluded;
    using var shape = new SphereShape3D { Radius = reach * 0.5f };
    using var parameters = new PhysicsShapeQueryParameters3D
    {
      Shape = shape,
      Transform = new Transform3D(Basis.Identity, origin + (forward * (reach * 0.5f))),
      CollisionMask = HitMask,
      CollideWithAreas = true,
      Exclude = excluded,
    };

    var capacity = 32;
    var hits = space.IntersectShape(parameters, capacity);
    while (hits.Count == capacity && capacity < 4096)
    {
      ((Godot.Collections.Array)hits).Dispose();
      capacity *= 2;
      hits = space.IntersectShape(parameters, capacity);
    }

    using var hitsStorage = (Godot.Collections.Array)hits;
    if (hits.Count == 0)
    {
      return default;
    }

    var arcCosine = Ballistics.ArcCosine(melee.ArcDegrees);
    var targets = _targets;
    targets.Clear();
    var hitWorld = false;
    var any = false;
    var point = Vector3.Zero;
    var normal = Vector3.Up;

    using var visibility = PhysicsRayQueryParameters3D.Create(origin, origin + (forward * reach), 1, excluded);
    using var surfaceHit = space.IntersectRay(visibility);
    if (surfaceHit.Count > 0 && surfaceHit["collider"].As<GodotObject>() is Node surfaceNode &&
        DamageTargets.Find(surfaceNode) is null)
    {
      hitWorld = true;
      any = true;
      point = surfaceHit["position"].AsVector3();
      normal = surfaceHit["normal"].AsVector3();
      _effects?.Spawn(point, normal, ImpactKindOf(surfaceNode), forward);
    }

    foreach (var entry in hits)
    {
      using var hit = entry;
      var collider = hit["collider"].As<GodotObject>() as Node;
      var hitbox = collider as Hitbox;
      var target = hitbox?.ResolveTarget() ?? DamageTargets.Find(collider);

      if (target is null || target is not Node3D body || !target.IsAlive)
      {
        continue;
      }

      // Where the hitbox actually sits in the body decides both the cone test and
      // which hitbox of the target counts: a swing at chest height is a body hit
      // even when the sweep volume also brushed the head.
      var contact = hitbox?.WorldCenter ?? (body.GlobalPosition + (Vector3.Up * 1.1f));
      var offset = contact - origin;

      if (offset.IsZeroApprox())
      {
        continue;
      }

      var alignment = forward.Dot(offset.Normalized());
      if (alignment < arcCosine)
      {
        continue;
      }

      visibility.To = contact;
      using var blocker = space.IntersectRay(visibility);
      if (blocker.Count != 0 && !ReferenceEquals(DamageTargets.Find(blocker["collider"].As<GodotObject>() as Node), target))
      {
        continue;
      }

      var zone = hitbox?.Zone ?? EHitZone.Body;
      var id = body.GetInstanceId();

      if (targets.TryGetValue(id, out var existing) && !IsBetterHit(melee, alignment, zone, existing))
      {
        continue;
      }

      targets[id] = new MeleeCandidate(target, zone, hitbox, alignment, contact);
    }

    var hitFlesh = false;
    var critical = false;
    var killed = false;

    foreach (var entry in targets.Values)
    {
      var direction = (entry.Point - origin).Normalized();
      var damage = Ballistics.MeleeDamage(melee, attack, comboStep, entry.Zone);
      var impulse = Ballistics.MeleeImpulse(melee, attack) * (entry.Box?.KnockbackMultiplier ?? 1f);

      entry.Target.ApplyDamage(new DamageInfo(
        damage,
        source,
        entry.Point,
        direction,
        impulse,
        entry.Zone,
        entry.Zone == EHitZone.Head
      ));

      hitFlesh = true;
      critical |= entry.Zone == EHitZone.Head;
      killed |= !entry.Target.IsAlive;

      _effects?.Spawn(entry.Point, -direction, ImpactKind.Flesh, direction);

      if (!any)
      {
        any = true;
        point = entry.Point;
        normal = -direction;
      }
    }

    targets.Clear();
    return new ShotOutcome(hitFlesh, critical, killed, hitWorld, any, point, normal);
  }

  /// <summary>One target hit by a swing, with the hitbox that counted for it.</summary>
  private readonly record struct MeleeCandidate(
    IDamageable Target,
    EHitZone Zone,
    Hitbox? Box,
    float Alignment,
    Vector3 Point);

  /// <summary>
  /// Picks the hitbox that counts when a swing touches several. The surface most
  /// along the swing direction wins, so a chest-height stab to the chest is a body
  /// hit even though the sweep volume also brushed the head; the more vulnerable
  /// zone only breaks a near-tie.
  /// </summary>
  private static bool IsBetterHit(in MeleeStats melee, float alignment, EHitZone zone, in MeleeCandidate existing)
  {
    const float tie = 0.02f;

    if (alignment > existing.Alignment + tie)
    {
      return true;
    }

    if (MathF.Abs(alignment - existing.Alignment) > tie)
    {
      return false;
    }

    return Ballistics.ZoneMultiplier(melee, zone) > Ballistics.ZoneMultiplier(melee, existing.Zone);
  }

  private static Godot.Collections.Dictionary? Trace(
    PhysicsDirectSpaceState3D space,
    Vector3 from,
    Vector3 to,
    Rid exclude)
  {
    var excluded = new Godot.Collections.Array<Rid> { exclude };
    using var excludedStorage = (Godot.Collections.Array)excluded;
    using var query = PhysicsRayQueryParameters3D.Create(from, to, HitMask, excluded);
    query.CollideWithAreas = true;

    var result = space.IntersectRay(query);
    if (result.Count > 0)
    {
      return result;
    }

    result.Dispose();
    return null;
  }

  /// <summary>Spreads one projectile inside the cone, in the weapon's own basis.</summary>
  private Vector3 SpreadDirection(Basis basis, float spreadDegrees)
  {
    var (yaw, pitch) = Ballistics.SampleSpread(spreadDegrees, _random);
    var rotated = basis.Rotated(basis.Y, yaw).Rotated(basis.X, pitch);
    return -rotated.Z.Normalized();
  }

  private static ImpactKind ImpactKindOf(Node? collider)
    => collider is not null && collider.IsInGroup("metal") ? ImpactKind.Metal : ImpactKind.World;
}
