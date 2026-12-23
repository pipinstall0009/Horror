namespace Horror.Gameplay;

using System;
using Godot;
using Horror.Framework;
using Horror.Logic.Narrative;

/// <summary>Scene blocking follows narrative facts, including a restored visit.</summary>
public sealed partial class ConversationActor : Node3D
{
  [Export] public string[] Entries { get; set; } = [];
  [Export] public Node3D? Destination { get; set; }
  [Export] public string MoveFact { get; set; } = string.Empty;
  private static readonly StringName Idle = new("Idle");
  private static readonly StringName Talk = new("Talk");
  private static readonly StringName Listen = new("Listen");
  private static readonly StringName Uneasy = new("Uneasy");
  private static readonly StringName Nod = new("Nod");
  private static readonly StringName Walk = new("Walk");
  private AnimationPlayer _animation = null!;
  private NarrativeSession _story = null!;
  private IDisposable? _changes;
  private Node3D? _player;
  private Vector3 _start;
  private Vector3 _target;
  private float _speechRemaining;
  private StringName _response = Listen;
  private bool _talking;
  private bool _moving;

  public override void _Ready()
  {
    _animation = FindChild("AnimationPlayer", true, false) as AnimationPlayer
      ?? throw new InvalidOperationException($"{GetPath()} requires an AnimationPlayer.");
    foreach (var clip in new[] { Idle, Listen, Walk, Talk })
    {
      _animation.GetAnimation(clip).LoopMode = Animation.LoopModeEnum.Linear;
    }
    _start = Position;
    _story = Bootstrap.Instance.Services.Get<NarrativeSession>();
    _changes = Bootstrap.Instance.Events.Subscribe<NarrativeChanged>(_ => Refresh(false));
    Refresh(true);
  }

  public override void _ExitTree() => _changes?.Dispose();

  private void Refresh(bool snap)
  {
    _target = Destination is not null && _story.Knows("hero", MoveFact) ? Destination.Position : _start;
    if (snap)
    {
      Position = _target;
    }
    _moving = Position.DistanceSquaredTo(_target) > 0.0001f;
    var view = _story.View;
    _talking = view is not null && Array.IndexOf(Entries, view.Entry) >= 0;
    _response = view?.InterruptedLine is not null || view?.BodyReaction is not null
      ? Uneasy : view?.Echoes is { Count: > 0 } ? Nod : Listen;
    _speechRemaining = _talking ? Mathf.Clamp(view!.Text.Length / 16f, 1.1f, 5f) : 0;
    _animation.Play(_moving ? Walk : _talking ? Talk : Idle, 0.2);
  }

  public override void _PhysicsProcess(double delta)
  {
    if (!IsInstanceValid(_player))
    {
      _player = GetTree().GetFirstNodeInGroup("player") as Node3D;
    }
    if (_player is null)
    {
      return;
    }

    var offset = _moving ? _target - Position : _player.GlobalPosition - GlobalPosition;
    offset.Y = 0;
    if (offset.LengthSquared() > 0.0001f && (_moving || _talking || offset.LengthSquared() < 10))
    {
      Rotation = Vector3.Up * Mathf.LerpAngle(Rotation.Y, Mathf.Atan2(offset.X, offset.Z),
        1f - Mathf.Exp(-8f * (float)delta));
    }
    if (_moving)
    {
      Position = Position.MoveToward(_target, (float)delta * 1.45f);
      if (Position == _target)
      {
        Refresh(false);
      }
    }
    else if (_speechRemaining > 0)
    {
      _speechRemaining -= (float)delta;
      if (_speechRemaining <= 0)
      {
        _animation.Play(_response, 0.25);
        if (_response != Listen)
        {
          _animation.Queue(Listen);
        }
      }
    }
  }
}
