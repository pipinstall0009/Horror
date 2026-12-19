namespace Horror.Gameplay.Enemies;

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Horror.Framework;

/// <summary>
/// Spawns enemies at the <c>enemy_spawn</c> markers of a level. A marker may set
/// the meta <c>enemy_type</c> to pick a kind from the <see cref="IEnemyFactory"/>;
/// otherwise the default kind is used. One broken marker never aborts a load.
/// </summary>
public partial class SpawnDirector : Node3D
{
  private readonly List<Enemy> _enemies = new();

  public IEnemyFactory Factory { get; set; } = new EnemyFactory();

  public int Count => _enemies.Count;
  public bool HasSurvivors => _enemies.Exists(enemy => IsInstanceValid(enemy) && enemy.IsAlive);

  public bool Enabled { get; set; }

  public void SpawnInto(Node3D level)
  {
    Clear();

    if (!Enabled)
    {
      return;
    }

    var rules = Bootstrap.Instance.Services.Get<Horror.Logic.Session.RunRules>();
    var group = GetTree().GetNodesInGroup("enemy_spawn");
    using var groupStorage = (Godot.Collections.Array)group;
    var markers = group
      .OfType<Marker3D>()
      .Where(marker => level.IsAncestorOf(marker) || marker == level);

    foreach (var marker in markers)
    {
      var kind = marker.GetMeta("enemy_type", EnemyFactory.DefaultKind).AsString();
      var scene = Factory.Resolve(kind);
      if (scene is null)
      {
        Bootstrap.Instance.Logger.Warn($"Нет сцены для врага вида '{kind}' — маркер пропущен.");
        continue;
      }

      try
      {
        var enemy = scene.Instantiate<Enemy>();
        enemy.Name = $"Enemy_{_enemies.Count + 1}";
        enemy.Kind = kind;
        enemy.Rules = rules;
        enemy.SpawnIndex = _enemies.Count;
        enemy.Position = ToLocal(marker.GlobalPosition);
        AddChild(enemy);
        _enemies.Add(enemy);
      }
      catch (Exception exception)
      {
        Bootstrap.Instance.Logger.Error(exception, "Не удалось заспавнить врага.");
      }
    }

    if (_enemies.Count > 0)
    {
      Bootstrap.Instance.Logger.Log($"Заспавнено врагов: {_enemies.Count}.");
    }
  }

  public void Clear()
  {
    foreach (var enemy in _enemies)
    {
      if (enemy is null || !IsInstanceValid(enemy))
      {
        continue;
      }

      RemoveChild(enemy);
      enemy.QueueFree();
    }

    _enemies.Clear();
  }
}
