namespace Horror.Gameplay;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.LogicBlocks;
using Godot;
using Horror.Framework;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Save;
using Horror.Logic.World;

/// <summary>
/// Physical game world: streams levels in and out and turns the world logic
/// block outputs into node instantiation. Player spawning lives in
/// <see cref="PlayerProvider"/>; test enemies are spawned from markers in the
/// "enemy_spawn" group.
/// </summary>
public partial class World : Node3D, IStateInfo, IEnemySpawnController
{
  private const string ENEMY_SCENE_PATH = "res://src/game/enemy/Enemy.tscn";

  private readonly WorldRepo _worldRepo = new();
  private readonly WorldLogic _logic = new();
  private readonly List<Enemy> _enemies = new();

  private WorldLogic.IBinding _binding = null!;
  private Node3D? _level;
  private PlayerProvider _provider = null!;

  [Export]
  public string DefaultLevel { get; set; } = "Level_01";

  public string CurrentLevelName { get; private set; } = string.Empty;

  public string StateLabel { get; private set; } = nameof(WorldLogic.State.OutOfWorld);

  public override void _EnterTree()
  {
    Bootstrap.Instance.Services.Register<IWorldRepo>(_worldRepo);
    Bootstrap.Instance.Services.Register<IEnemySpawnController>(this);
  }

  public override void _Ready()
  {
    AddToGroup("state");

    _provider = new PlayerProvider { Name = "PlayerProvider" };
    AddChild(_provider);

    _binding = _logic.Bind();
    _binding
      .Handle((in WorldLogic.Output.TransitionLevel output) =>
        TransitionLevel(output.LevelName, output.Entrypoint))
      .Handle((in WorldLogic.Output.Clear output) => UnloadAll());

    _binding.When<WorldLogic.State>(state =>
    {
      StateLabel = state.GetType().Name;
      Bootstrap.Instance.Logger.Log($"Состояние мира: {StateLabel}");
    });

    _logic.Set(new WorldLogic.Data { DefaultLevel = DefaultLevel });
    _logic.Set<IWorldRepo>(_worldRepo);
    _logic.Set<IGameRepo>(Bootstrap.Instance.Services.Get<IGameRepo>());
    _logic.Set<IAppRepo>(Bootstrap.Instance.Services.Get<IAppRepo>());
    _logic.Start();

    Bootstrap.Instance.Options.Changed += OnOptionsChanged;
  }

  public override void _ExitTree()
  {
    Bootstrap.Instance.Options.Changed -= OnOptionsChanged;
    _logic.Stop();
    _binding.Dispose();
  }

  private void OnOptionsChanged()
  {
    // Live toggle of test enemy spawning from the options menu.
    var enabled = Bootstrap.Instance.Options.SpawnEnemies.Value;
    if (enabled == _enemies.Count > 0)
    {
      return;
    }

    if (enabled)
    {
      SpawnEnemies();
    }
    else
    {
      ClearEnemies();
    }
  }

  public void SetEnemiesEnabled(bool enabled)
  {
    Bootstrap.Instance.Options.SetSpawnEnemies(enabled);
  }

  /// <summary>Spawns test enemies at every "enemy_spawn" marker of the level.</summary>
  public void SpawnEnemies()
  {
    ClearEnemies();

    if (!Bootstrap.Instance.Options.SpawnEnemies.Value || _level is null)
    {
      return;
    }

    var scene = GD.Load<PackedScene>(ENEMY_SCENE_PATH);
    if (scene is null)
    {
      Bootstrap.Instance.Logger.Error($"Сцена врага не найдена: {ENEMY_SCENE_PATH}");
      return;
    }

    var markers = GetTree()
      .GetNodesInGroup("enemy_spawn")
      .OfType<Marker3D>()
      .Where(marker => _level.IsAncestorOf(marker) || marker == _level);

    foreach (var marker in markers)
    {
      try
      {
        var enemy = scene.Instantiate<Enemy>();
        enemy.Name = $"Enemy_{_enemies.Count + 1}";
        AddChild(enemy);
        enemy.GlobalPosition = marker.GlobalPosition;
        _enemies.Add(enemy);
      }
      catch (System.Exception exception)
      {
        // One broken marker must not abort the level load.
        Bootstrap.Instance.Logger.Error(exception, "Не удалось заспавнить врага.");
      }
    }

    if (_enemies.Count > 0)
    {
      Bootstrap.Instance.Logger.Log($"Заспавнено врагов: {_enemies.Count}.");
    }
  }

  public void ClearEnemies()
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

  /// <summary>Loads a level by short name (e.g. <c>Level_01</c>).</summary>
  public void LoadLevel(string levelName, string? entrypoint = null)
    => _worldRepo.Transition(levelName, entrypoint);

  /// <summary>Restores a level and the player transform from a save document.</summary>
  public void LoadFromSave(SaveDocument document)
  {
    var worldChunk = document.GetChunk<WorldSaveChunk>("world");
    _provider.PendingSave = document;
    _provider.PendingEntrypoint = worldChunk?.Entrypoint;
    _worldRepo.Transition(worldChunk?.LevelName ?? DefaultLevel, worldChunk?.Entrypoint);
  }

  /// <summary>
  /// Captures the current world state. The player chunk is filled by the caller
  /// (Game) because it owns the player repository.
  /// </summary>
  public SaveDocument CaptureSaveData()
  {
    var document = new SaveDocument();
    document.SetChunk("world", new WorldSaveChunk { LevelName = CurrentLevelName });
    return document;
  }

  /// <summary>
  /// Reads the live player transform, or reports false when no player exists.
  /// </summary>
  public bool TryGetPlayerTransform(out Vector3 position, out float yaw)
  {
    var player = _provider.Current;
    if (player is null)
    {
      position = Vector3.Zero;
      yaw = 0f;
      return false;
    }

    position = player.GlobalPosition;
    yaw = player.Yaw;
    return true;
  }

  public void UnloadAll()
  {
    // Remove before queue-free so the node name is released immediately;
    // otherwise the next level would spawn a "Player2" and break name lookups.
    ClearEnemies();
    _provider.Despawn();

    if (_level is not null)
    {
      RemoveChild(_level);
      _level.QueueFree();
      _level = null;
    }

    CurrentLevelName = string.Empty;
  }

  private void TransitionLevel(string levelName, string? entrypoint)
  {
    var path = ResolveLevelPath(levelName);
    if (!ResourceLoader.Exists(path))
    {
      // Never leave the logic block stuck in Transitioning: report and finish
      // the transition so the game stays responsive.
      Bootstrap.Instance.Logger.Error($"Уровень не найден: {path}");
      CallDeferred(MethodName.NotifyTransitioned);
      return;
    }

    UnloadAll();

    try
    {
      var scene = GD.Load<PackedScene>(path);
      if (scene is null)
      {
        Bootstrap.Instance.Logger.Error($"Не удалось загрузить сцену уровня: {path}");
        CallDeferred(MethodName.NotifyTransitioned);
        return;
      }

      _level = scene.Instantiate<Node3D>();
      _level.Name = levelName;
      AddChild(_level);

      CurrentLevelName = levelName;
      Bootstrap.Instance.Logger.Log($"Уровень '{levelName}' загружен.");

      _provider.PendingEntrypoint = entrypoint;
      _provider.Spawn(_level);
      DebugOutput.Log($"[DEBUG] World.TransitionLevel: spawned player into level '{levelName}', entrypoint={entrypoint ?? "null"}");
      SpawnEnemies();
    }
    catch (System.Exception exception)
    {
      // A broken level must not leave the game frozen in Loading: log it and
      // finish the transition anyway.
      Bootstrap.Instance.Logger.Error(exception, $"Не удалось собрать уровень '{levelName}'.");
    }

    CallDeferred(MethodName.NotifyTransitioned);
  }

  private void NotifyTransitioned()
    => _logic.Input(new WorldLogic.Input.OnTransitioned(null));

  private static string ResolveLevelPath(string levelName)
    => levelName.StartsWith("res://", System.StringComparison.Ordinal)
      ? levelName
      : $"res://src/game/level/{levelName}.tscn";
}
