namespace Horror.Gameplay;

using Godot;
using Horror.Framework;
using Horror.Logic.Save;

/// <summary>
/// Owns the player instance: spawns it into the current level on every world
/// transition, positions it at a named entrypoint (or the requested transform),
/// and despawns it when the level is cleared.
/// </summary>
public partial class PlayerProvider : Node3D
{
  private const string PLAYER_SCENE_PATH = "res://src/game/player/Player.tscn";

  private Player? _player;

  public Player? Current => _player;

  public void Spawn(Node3D level, string? entrypoint, PlayerSaveChunk? saved)
  {
    var marker = string.IsNullOrEmpty(entrypoint) ? "PlayerSpawn" : entrypoint;
    var position = saved is null
      ? level.GetNodeOrNull<Marker3D>(marker)?.GlobalPosition
        ?? throw new System.IO.InvalidDataException($"Missing spawn: {marker}")
      : new Vector3(saved.X, saved.Y, saved.Z);
    var yaw = saved?.Yaw ?? 0f;
    var scene = GD.Load<PackedScene>(PLAYER_SCENE_PATH)
      ?? throw new System.IO.InvalidDataException(PLAYER_SCENE_PATH);
    Despawn();
    _player = scene.Instantiate<Player>();
    _player.Name = "Player";
    AddChild(_player);
    if (_player.Camera is null)
    {
      throw new System.IO.InvalidDataException("Player camera is missing");
    }

    _player.GlobalPosition = position;
    _player.Yaw = yaw;
    _player.Rotation = new Vector3(0f, yaw, 0f);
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
}
