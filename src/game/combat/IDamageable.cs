namespace Horror.Gameplay.Combat;

using Godot;

/// <summary>Damage payload passed to anything that can be hurt.</summary>
public readonly record struct DamageInfo(int Amount, string Source, Vector3 Origin);

/// <summary>
/// Implemented by anything that can receive damage (player, enemies, breakable
/// props). Weapons and enemies only need this interface, so new damageable
/// entities require no changes to the systems that hurt them.
/// </summary>
public interface IDamageable
{
  bool IsAlive { get; }

  void ApplyDamage(in DamageInfo info);
}

/// <summary>Helpers for finding an <see cref="IDamageable"/> from a hit node.</summary>
public static class DamageTargets
{
  /// <summary>Walks up the tree from a collider to the nearest damageable node.</summary>
  public static IDamageable? Find(Node? node)
  {
    while (node is not null)
    {
      if (node is IDamageable damageable)
      {
        return damageable;
      }

      node = node.GetParent();
    }

    return null;
  }
}
