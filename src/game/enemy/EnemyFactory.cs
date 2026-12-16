namespace Horror.Gameplay.Enemies;

using System.Collections.Generic;
using Godot;

/// <summary>
/// Maps an enemy kind id to a scene. Systems register their own kinds, so the
/// world no longer hardcodes a single enemy scene path.
/// </summary>
public interface IEnemyFactory
{
  IEnumerable<string> Kinds { get; }

  void Register(string kind, PackedScene scene);

  /// <summary>Resolves a kind, falling back to the default registration.</summary>
  PackedScene? Resolve(string kind);
}

public sealed class EnemyFactory : IEnemyFactory
{
  public const string DefaultKind = "default";

  private readonly Dictionary<string, PackedScene> _scenes = new();

  public IEnumerable<string> Kinds => _scenes.Keys;

  public void Register(string kind, PackedScene scene) => _scenes[kind] = scene;

  public PackedScene? Resolve(string kind)
  {
    if (_scenes.TryGetValue(kind, out var scene))
    {
      return scene;
    }

    return _scenes.TryGetValue(DefaultKind, out var fallback) ? fallback : null;
  }
}
