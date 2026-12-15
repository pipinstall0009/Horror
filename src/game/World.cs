namespace Horror.Gameplay;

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
/// <see cref="PlayerProvider"/>.
/// </summary>
public partial class World : Node3D, IStateInfo
{
  private readonly WorldRepo _worldRepo = new();
  private readonly WorldLogic _logic = new();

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
  }

  public override void _ExitTree()
  {
    _logic.Stop();
    _binding.Dispose();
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

    var scene = GD.Load<PackedScene>(path);
    _level = scene.Instantiate<Node3D>();
    _level.Name = levelName;
    AddChild(_level);

    CurrentLevelName = levelName;
    Bootstrap.Instance.Logger.Log($"Уровень '{levelName}' загружен.");

    _provider.PendingEntrypoint = entrypoint;
    _provider.Spawn(_level);

    CallDeferred(MethodName.NotifyTransitioned);
  }

  private void NotifyTransitioned()
    => _logic.Input(new WorldLogic.Input.OnTransitioned(null));

  private static string ResolveLevelPath(string levelName)
    => levelName.StartsWith("res://", System.StringComparison.Ordinal)
      ? levelName
      : $"res://src/game/level/{levelName}.tscn";
}
