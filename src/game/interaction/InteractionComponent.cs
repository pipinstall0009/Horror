namespace Horror.Gameplay.Interaction;

using Godot;
using Horror.Framework;
using Horror.Framework.Components;
using Horror.Logic.Events;
using Horror.Logic.Interaction;

/// <summary>
/// Player interaction: casts a short ray from the camera on the "Interactable"
/// physics layer, publishes what is under the crosshair to the interaction
/// repository and calls <see cref="IInteractable.Interact"/> on the interact key.
/// </summary>
public sealed class InteractionComponent : Component
{
  private const float RANGE = 3.5f;

  /// <summary>World geometry blocks interaction through walls.</summary>
  private const uint INTERACTABLE_MASK = 1 | 4;

  private readonly IInteractionRepo _repo;
  private readonly IEventBus _events;
  private readonly Player _player;
  private IInteractable? _focus;
  private PhysicsRayQueryParameters3D? _ray;
  private bool _requested;
  private string _lastPrompt = string.Empty;

  public InteractionComponent(Player player, IInteractionRepo repo, IEventBus events) : base(player)
  {
    _repo = repo;
    _events = events;
    _player = player;
  }

  protected override void Ready()
  {
    var player = _player;

    if (player.Camera is null)
    {
      return;
    }

    var excluded = new Godot.Collections.Array<Rid> { player.GetRid() };
    using var storage = (Godot.Collections.Array)excluded;
    _ray = PhysicsRayQueryParameters3D.Create(Vector3.Zero, Vector3.Forward, INTERACTABLE_MASK, excluded);
    _ray.CollideWithAreas = true;
    SetPhysicsProcess(true);
    SetUnhandledInput(true);
  }

  protected override void PhysicsProcess(double delta)
  {
    if (!_player.InputEnabled)
    {
      Publish(string.Empty);
      _focus = null;
      _requested = false;
      return;
    }

    var previous = _focus;
    _focus = Raycast();
    if (_requested)
    {
      _requested = false;
      if (_focus is Node node && !node.IsQueuedForDeletion() && ReferenceEquals(previous, _focus) && _focus.CanInteract)
      {
        _focus.Interact(_player);
        _focus = null;
      }
    }

    Publish(_focus?.CanInteract == true ? _focus.Prompt : string.Empty);
  }

  protected override void UnhandledInput(InputEvent @event)
  {
    if (!@event.IsActionPressed("interact"))
    {
      return;
    }

    var target = _focus;
    if (!_player.InputEnabled || target is not Node node || !GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion() || !target.CanInteract)
    {
      return;
    }

    _requested = true;
    _player.GetViewport()?.SetInputAsHandled();
  }

  protected override void ExitTree()
  {
    _ray?.Dispose();
    _ray = null;
    _focus = null;
    _requested = false;
    Publish(string.Empty);
  }

  private IInteractable? Raycast()
  {
    var camera = _player.Camera;
    var space = camera?.GetWorld3D()?.DirectSpaceState;
    if (camera is null || space is null)
    {
      return null;
    }

    var from = camera.GlobalPosition;
    var to = from - (camera.GlobalTransform.Basis.Z.Normalized() * RANGE);

    var query = _ray!;
    query.From = from;
    query.To = to;
    using var result = space.IntersectRay(query);
    if (result.Count == 0)
    {
      return null;
    }

    return InteractionTargets.Find(result["collider"].As<GodotObject>() as Node);
  }

  private void Publish(string prompt)
  {
    _repo.Focus(prompt);

    if (string.Equals(_lastPrompt, prompt, System.StringComparison.Ordinal))
    {
      return;
    }

    _lastPrompt = prompt;
    _events.Publish(new GameEvents.InteractionFocusChanged(prompt));
  }
}
