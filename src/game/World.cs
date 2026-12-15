namespace Horror.Gameplay;

using Chickensoft.LogicBlocks;
using Godot;
using Horror.Framework;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Save;
using Horror.Logic.World;

/// <summary>
/// Physical game world: streams levels in and out, spawns the player and turns
/// the world logic block outputs into node instantiation.
/// </summary>
public partial class World : Node3D, IStateInfo
{
  private const string PLAYER_SCENE_PATH = "res://src/game/player/Player.tscn";

  private readonly WorldRepo _worldRepo = new();
  private readonly WorldLogic _logic = new();

  private WorldLogic.IBinding _binding = null!;
  private Node3D? _level;
  private Player? _player;
  private SaveData? _pendingSave;

  [Export]
  public string DefaultLevel { get; set; } = "Level_01";

  public string CurrentLevelName { get; private set; } = string.Empty;

  public string StateLabel { get; private set; } = nameof(WorldLogic.State.OutOfWorld);

  public override void _EnterTree()
  {
    Bootstrap.Instance.Services.Register<IWorldRepo>(_worldRepo);
  }

  public override void _Ready()
  {
    AddToGroup("state");

    _binding = _logic.Bind();
    _binding
      .Handle((in WorldLogic.Output.TransitionLevel output) => TransitionLevel(output.LevelName))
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
  }

  public override void _ExitTree()
  {
    _logic.Stop();
    _binding.Dispose();
  }

  /// <summary>Loads a level by short name (e.g. <c>Level_01</c>).</summary>
  public void LoadLevel(string levelName) => _worldRepo.Transition(levelName);

  /// <summary>Restores a level and the player transform from save data.</summary>
  public void LoadFromSave(SaveData data)
  {
    _pendingSave = data;
    _worldRepo.Transition(data.LevelName);
  }

  public SaveData CaptureSaveData()
  {
    var data = new SaveData { LevelName = CurrentLevelName };
    if (_player is not null)
    {
      var position = _player.GlobalPosition;
      data.PlayerX = position.X;
      data.PlayerY = position.Y;
      data.PlayerZ = position.Z;
      data.PlayerYaw = _player.Yaw;
    }

    return data;
  }

  public void UnloadAll()
  {
    // Remove before queue-free so the node name is released immediately;
    // otherwise the next level would spawn a "Player2" and break name lookups.
    if (_player is not null)
    {
      RemoveChild(_player);
      _player.QueueFree();
      _player = null;
    }

    if (_level is not null)
    {
      RemoveChild(_level);
      _level.QueueFree();
      _level = null;
    }

    CurrentLevelName = string.Empty;
  }

  private void TransitionLevel(string levelName)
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

    var scene = GD.Load<PackedScene>(path);
    _level = scene.Instantiate<Node3D>();
    _level.Name = levelName;
    AddChild(_level);

    CurrentLevelName = levelName;
    Bootstrap.Instance.Logger.Log($"Уровень '{levelName}' загружен.");

    var save = _pendingSave;
    _pendingSave = null;
    SpawnPlayer(save);

    CallDeferred(MethodName.NotifyTransitioned);
  }

  private void SpawnPlayer(SaveData? save)
  {
    var scene = GD.Load<PackedScene>(PLAYER_SCENE_PATH);
    _player = scene.Instantiate<Player>();
    _player.Name = "Player";
    AddChild(_player);

    if (save is not null)
    {
      _player.GlobalPosition = new Vector3(save.PlayerX, save.PlayerY, save.PlayerZ);
      _player.Yaw = save.PlayerYaw;
      _player.Rotation = new Vector3(0f, save.PlayerYaw, 0f);
      return;
    }

    var spawn = _level?.GetNodeOrNull<Marker3D>("PlayerSpawn");
    if (spawn is not null)
    {
      _player.GlobalPosition = spawn.GlobalPosition;
      _player.Yaw = spawn.Rotation.Y;
      _player.Rotation = new Vector3(0f, spawn.Rotation.Y, 0f);
    }
  }

  private void NotifyTransitioned()
    => _logic.Input(new WorldLogic.Input.OnTransitioned(null));

  private static string ResolveLevelPath(string levelName)
    => levelName.StartsWith("res://", System.StringComparison.Ordinal)
      ? levelName
      : $"res://src/game/level/{levelName}.tscn";
}
