namespace Horror.Ui.Combat;

using System;
using Godot;
using Horror.Framework;
using Horror.Logic.Events;

/// <summary>
/// Shows which side a hit came from: a marker on a ring around the centre that
/// fades out over about a second. It listens to <see cref="GameEvents.PlayerDamaged"/>,
/// so every damage source — a bite, a bullet, a scripted trap — gets the same
/// feedback for free.
/// </summary>
public partial class DamageIndicator : Control
{
  private const float RADIUS = 118f;
  private const float FADE_SECONDS = 1.1f;
  private const float MARKER_LONG = 28f;
  private const float MARKER_THICK = 5f;

  private readonly ColorRect[] _markers = new ColorRect[4];
  private readonly float[] _strength = new float[4];
  private IDisposable? _subscription;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    MouseFilter = MouseFilterEnum.Ignore;

    _subscription = Bootstrap.Instance.Events.Subscribe<GameEvents.PlayerDamaged>(OnDamaged);

    for (var i = 0; i < _markers.Length; i++)
    {
      var horizontal = i % 2 == 0;
      _markers[i] = new ColorRect
      {
        Color = new Color(0.85f, 0.16f, 0.12f, 0f),
        Size = horizontal ? new Vector2(MARKER_LONG, MARKER_THICK) : new Vector2(MARKER_THICK, MARKER_LONG),
        MouseFilter = MouseFilterEnum.Ignore,
      };

      AddChild(_markers[i]);
    }

    SetProcess(true);
  }

  public override void _ExitTree()
  {
    _subscription?.Dispose();
    _subscription = null;
  }

  public override void _Process(double delta)
  {
    var centre = Size * 0.5f;
    var decay = (float)delta / FADE_SECONDS;

    for (var i = 0; i < _markers.Length; i++)
    {
      if (_strength[i] <= 0f)
      {
        continue;
      }

      _strength[i] = Mathf.Max(_strength[i] - decay, 0f);

      var marker = _markers[i];
      var offset = i switch
      {
        0 => new Vector2(0f, -RADIUS),
        1 => new Vector2(RADIUS, 0f),
        2 => new Vector2(0f, RADIUS),
        _ => new Vector2(-RADIUS, 0f),
      };

      marker.Position = centre + offset - (marker.Size * 0.5f);
      marker.Color = new Color(0.85f, 0.16f, 0.12f, _strength[i] * 0.85f);
    }
  }

  private void OnDamaged(GameEvents.PlayerDamaged damage)
  {
    if (GetTree().GetFirstNodeInGroup("player") is not Node3D player)
    {
      return;
    }

    var toAttacker = new Vector2(
      damage.OriginX - player.GlobalPosition.X,
      damage.OriginZ - player.GlobalPosition.Z
    );

    if (toAttacker.LengthSquared() < 0.0001f)
    {
      _strength[0] = 1f;
      return;
    }

    // Compare against the player's facing to get a front/right/back/left bucket.
    var yaw = player.Rotation.Y;
    var forward = new Vector2(-Mathf.Sin(yaw), -Mathf.Cos(yaw));
    var right = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));
    var local = new Vector2(toAttacker.Dot(right), toAttacker.Dot(forward));
    var angle = Mathf.Atan2(local.X, local.Y);

    _strength[Mathf.PosMod(Mathf.RoundToInt(angle / (Mathf.Pi * 0.5f)), 4)] = 1f;
  }
}
