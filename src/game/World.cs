namespace Horror.Gameplay;

using System;
using Godot;
using Horror.Framework;
using Horror.Gameplay.Enemies;
using Horror.Gameplay.Levels;
using Horror.Gameplay.Save;
using Horror.Logic;
using Horror.Logic.Events;
using Horror.Logic.Game;
using Horror.Logic.Save;
using Horror.Logic.World;

/// <summary>
/// Physical game world: streams levels in and out and turns the world logic
/// block outputs into node instantiation. Player spawning lives in
/// <see cref="PlayerProvider"/>; enemies are spawned by <see cref="SpawnDirector"/>
/// from <c>enemy_spawn</c> markers, and level paths come from the
/// <see cref="LevelCatalog"/>.
/// </summary>
public partial class World : Node3D, IStateInfo, IEnemySpawnController
{
  private const string FALLBACK_ENEMY_SCENE_PATH = "uid://o3ohecaqji4p";

  private readonly WorldRepo _worldRepo = new();
  private readonly WorldLogic _logic = new();
  private readonly EnemyFactory _enemyFactory = new();

  private WorldLogic.IBinding _binding = null!;
  private Node3D? _level;
  private PlayerSaveChunk? _spawn;
  private int _transition;
  private bool _failed;
  private IDisposable? _deathSubscription;
  public event Action? LoadFailed;
  public bool HasPlayer => _provider.Current is { IsAlive: true };

  public bool CanLoad(string levelName)
    => !string.IsNullOrWhiteSpace(levelName) && Catalog?.ResolvePath(levelName) is { } path && ResourceLoader.Exists(path);
  private PlayerProvider _provider = null!;
  private SpawnDirector _spawnDirector = null!;

  [Export]
  public string DefaultLevel { get; set; } = string.Empty;

  public bool ExplorationOnly => _provider.Current?.ExplorationOnly == true;

  /// <summary>Optional registry of levels; falls back to the path convention.</summary>
  [Export]
  public LevelCatalog? Catalog { get; set; }

  /// <summary>Scene used for the default enemy kind. Also registered for <c>enemy_type</c>.</summary>
  [Export]
  public PackedScene? EnemyScene { get; set; }

  public string CurrentLevelName { get; private set; } = string.Empty;

  public string StateLabel { get; private set; } = nameof(WorldLogic.State.OutOfWorld);

  public override void _EnterTree()
  {
    Bootstrap.Instance.Services.Register<IWorldRepo>(_worldRepo);
    Bootstrap.Instance.Services.Register<IEnemySpawnController>(this);
    Bootstrap.Instance.Services.Register<IEnemyFactory>(_enemyFactory);
  }

  public override void _Ready()
  {
    Catalog?.Validate();
    if (Catalog is not null && string.IsNullOrEmpty(DefaultLevel))
    {
      DefaultLevel = Catalog.DefaultLevelId;
    }
    else if (Catalog is not null && Catalog.ResolvePath(DefaultLevel) is null)
    {
      Bootstrap.Instance.Logger.Warn($"World.DefaultLevel '{DefaultLevel}' не найден, выбран {Catalog.DefaultLevelId}.");
      DefaultLevel = Catalog.DefaultLevelId;
    }

    AddToGroup("state");

    // The level state is this node's to save, so this node publishes the chunk that
    // saves it: Game collects the published providers and never has to name this one.
    Bootstrap.Instance.Services.Contribute<ISaveChunkProvider>(new WorldChunkProvider(this));

    _provider = new PlayerProvider { Name = "PlayerProvider" };
    AddChild(_provider);

    _spawnDirector = new SpawnDirector { Name = "SpawnDirector", Factory = _enemyFactory };
    AddChild(_spawnDirector);

    RegisterDefaultEnemy();
    var objectives = Bootstrap.Instance.Services.Get<Horror.Logic.Objectives.IObjectiveRepo>();
    _deathSubscription = Bootstrap.Instance.Events.Subscribe<GameEvents.EnemyDied>(_ =>
    {
      if (_spawnDirector.Count > 0 && !_spawnDirector.HasSurvivors)
      {
        objectives.SetFlag($"cleared:{CurrentLevelName}");
      }
    });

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
    _transition++;
    _deathSubscription?.Dispose();
    _logic.Stop();
    _binding.Dispose();
  }

  /// <summary>
  /// Registers the scene used when a spawn marker does not name an enemy kind.
  /// Falls back to the conventional path so a level without explicit setup works.
  /// </summary>
  private void RegisterDefaultEnemy()
  {
    var scene = EnemyScene ?? GD.Load<PackedScene>(FALLBACK_ENEMY_SCENE_PATH);
    if (scene is null)
    {
      Bootstrap.Instance.Logger.Error($"Сцена врага не найдена: {FALLBACK_ENEMY_SCENE_PATH}");
      return;
    }

    _enemyFactory.Register(EnemyFactory.DefaultKind, scene);
  }

  private void OnOptionsChanged()
  {
    // Live toggle of test enemy spawning from the options menu.
    var enabled = Bootstrap.Instance.Options.SpawnEnemies.Value;
    if (enabled == (_spawnDirector.Count > 0))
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
    => Bootstrap.Instance.Options.SetSpawnEnemies(enabled);

  /// <summary>Spawns enemies at every "enemy_spawn" marker of the current level.</summary>
  public void SpawnEnemies()
  {
    if (_level is null)
    {
      _spawnDirector.Clear();
      return;
    }

    _spawnDirector.Enabled = Bootstrap.Instance.Options.SpawnEnemies.Value;
    _spawnDirector.SpawnInto(_level);
  }

  public void ClearEnemies() => _spawnDirector.Clear();

  /// <summary>Loads a level by short name (e.g. <c>FamilyHome</c>).</summary>
  public void LoadLevel(string levelName, string? entrypoint = null)
    => _worldRepo.Transition(levelName, entrypoint);

  /// <summary>Restores a level and the player transform from a save document.</summary>
  public void LoadFromSave(SaveDocument document)
  {
    var worldChunk = document.GetChunk<WorldSaveChunk>("world");
    if (worldChunk is null || !CanLoad(worldChunk.LevelName))
    {
      throw new System.IO.InvalidDataException("Unknown level in save");
    }

    _restoring = true;
    _spawn = document.GetChunk<PlayerSaveChunk>("player");
    try
    {
      _worldRepo.Transition(worldChunk.LevelName, worldChunk.Entrypoint);
      if (_failed)
      {
        throw new System.IO.InvalidDataException(worldChunk.LevelName);
      }
    }
    finally
    {
      _restoring = false;
      _spawn = null;
    }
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
    _transition++;
    // Remove before queue-free so the node name is released immediately;
    // otherwise the next level would spawn a "Player2" and break name lookups.
    Bootstrap.Instance.Audio.StopEffects();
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

  private bool _restoring;

  private void TransitionLevel(string levelName, string? entrypoint)
    => _ = TransitionAsync(levelName, entrypoint, _restoring);

  private async System.Threading.Tasks.Task TransitionAsync(string levelName, string? entrypoint, bool restoring)
  {
    _failed = false;
    try
    {
      var generation = ++_transition;
      var path = (CanLoad(levelName) ? Catalog!.ResolvePath(levelName) : null)
        ?? throw new System.IO.InvalidDataException($"Unknown level: {levelName}");

      // Restore must fail inside the save transaction so providers can roll back.
      PackedScene? scene;
      if (restoring)
      {
        scene = GD.Load<PackedScene>(path);
      }
      else
      {
        if (ResourceLoader.LoadThreadedRequest(path, "PackedScene", false, ResourceLoader.CacheMode.Reuse) != Error.Ok)
        {
          throw new System.IO.InvalidDataException(path);
        }

        var tree = GetTree();
        while (ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InProgress)
        {
          await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        scene = ResourceLoader.LoadThreadedGet(path) as PackedScene;
        if (generation != _transition || !IsInstanceValid(this) || !IsInsideTree())
        {
          return;
        }
      }

      if (scene is null)
      {
        throw new System.IO.InvalidDataException(path);
      }

      var candidate = scene.Instantiate();
      if (candidate is not Node3D level)
      {
        candidate?.QueueFree();
        throw new System.IO.InvalidDataException($"Invalid level root: {levelName}");
      }

      UnloadAll();
      _level = level;
      _level.Name = levelName;
      AddChild(_level);
      CurrentLevelName = levelName;
      _provider.Spawn(_level, entrypoint, _spawn);
      SpawnEnemies();
      var token = _transition;
      Callable.From(() => FinishTransition(token, levelName, entrypoint)).CallDeferred();
    }
    catch (Exception exception)
    {
      _failed = true;
      Bootstrap.Instance.Logger.Warn($"Не удалось собрать уровень '{levelName}': {exception.Message}");
      _logic.Input(new WorldLogic.Input.Exit());
      LoadFailed?.Invoke();
    }
  }

  private void FinishTransition(int token, string levelName, string? entrypoint)
  {
    if (token != _transition || !IsInstanceValid(this) || !IsInsideTree())
    {
      return;
    }

    Bootstrap.Instance.Events.Publish(new GameEvents.LevelLoaded(levelName));
    _logic.Input(new WorldLogic.Input.OnTransitioned(entrypoint));
  }
}
