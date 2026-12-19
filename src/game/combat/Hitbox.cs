namespace Horror.Gameplay.Combat;

using Godot;
using Horror.Logic.Combat;

/// <summary>
/// A weak point, limb or armoured patch on a damageable body. Bullet traces and
/// melee sweeps collide with hitboxes as well as with the body capsule, so a head
/// hit is a head hit — no guessing from hit height, and content can add a new zone
/// by placing one node.
/// </summary>
[GlobalClass]
public partial class Hitbox : Area3D
{
  /// <summary>Body zone this hitbox represents.</summary>
  [Export] public EHitZone Zone { get; set; } = EHitZone.Body;

  /// <summary>Scales the push applied by a hit (heavy parts move less).</summary>
  [Export] public float KnockbackMultiplier { get; set; } = 1f;

  /// <summary>Hit reaction length multiplier (a head hit rings the bell longer).</summary>
  [Export] public float StaggerMultiplier { get; set; } = 1f;

  /// <summary>The damageable body this hitbox belongs to, if any.</summary>
  public IDamageable? ResolveTarget() => DamageTargets.Find(GetParent());

  /// <summary>
  /// Centre of the hitbox shape in world space. The area node itself sits at the
  /// body's feet, so a melee sweep needs the shape's place in the body to know
  /// whether a swing reached the chest or the head.
  /// </summary>
  public Vector3 WorldCenter
  {
    get
    {
      var children = GetChildren();
      using var childrenStorage = (Godot.Collections.Array)children;
      foreach (var child in children)
      {
        if (child is CollisionShape3D shape)
        {
          return shape.GlobalPosition;
        }
      }

      return GlobalPosition;
    }
  }
}
