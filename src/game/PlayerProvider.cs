namespace Horror.Gameplay;

using Godot;
using Horror.Framework;
using Horror.Logic.Save;
using Horror.Logic.World;

/// <summary>
/// Owns the player instance: spawns it into the current level on every world
/// transition, positions it at a named entrypoint (or the requested transform),
/// and despawns it when the level is cleared.
/// </summary>
public partial class PlayerProvider : Node3D
{
  private const string PLAYER_SCENE_PATH = "res://src/game/player/Player.tscn";

  private Player? _player;

  /// <summary>Spawn request prepared by the save system before a transition.</summary>
  public SaveDocument? PendingSave { get; set; }

  /// <summary>Entrypoint name requested for the next transition (may be null).</summary>
  public string? PendingEntrypoint { get; set; }

  public Player? Current => _player;

  /// <summary>
  /// Spawns the player into <paramref name="level"/>. Uses the pending save
  /// transform when present, otherwise the level's named entrypoint or the
  /// default "PlayerSpawn" marker.
  /// </summary>
  public void Spawn(Node3D level)
  {
    DebugOutput.Log($"[DEBUG] PlayerProvider.Spawn called. Level={level.Name}, PendingSave={(PendingSave is not null ? "yes" : "no")}, PendingEntrypoint={PendingEntrypoint ?? "null"}");

    Despawn();

    var scene = GD.Load<PackedScene>(PLAYER_SCENE_PATH);
    if (scene is null)
    {
      DebugOutput.LogErr("[DEBUG] PlayerProvider.Spawn: Failed to load Player.tscn!");
      return;
    }
    _player = scene.Instantiate<Player>();
    _player.Name = "Player";
    AddChild(_player);

    var position = ResolvePosition(level);
    var yaw = ResolveYaw();

    _player.GlobalPosition = position;
    _player.Yaw = yaw;
    _player.Rotation = new Vector3(0f, yaw, 0f);

    DebugOutput.Log($"[DEBUG] Player spawned at {position}, yaw={yaw}");
  }

  public void Despawn()
  {
    if (_player is null)
    {
      return;
    }

    RemoveChild(_player);
    _player.QueueFree();
    _player = null;
  }

  private Vector3 ResolvePosition(Node3D level)
  {
    var save = PendingSave;
    if (save?.GetChunk<Horror.Logic.Save.PlayerSaveChunk>("player") is { } playerChunk)
    {
      return new Vector3(playerChunk.X, playerChunk.Y, playerChunk.Z);
    }

    var entrypoint = FindEntrypoint(level, PendingEntrypoint);
    return entrypoint?.GlobalPosition ?? Vector3.Zero;
  }

  private float ResolveYaw()
  {
    if (PendingSave?.GetChunk<Horror.Logic.Save.PlayerSaveChunk>("player") is { } playerChunk)
    {
      return playerChunk.Yaw;
    }

    return 0f;
  }

  private static Marker3D? FindEntrypoint(Node3D level, string? name)
  {
    // Default marker keeps old levels working without an explicit entrypoint.
    var target = string.IsNullOrEmpty(name) ? "PlayerSpawn" : name;
    return level.GetNodeOrNull<Marker3D>(target);
  }
}
