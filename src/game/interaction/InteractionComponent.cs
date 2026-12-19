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

  private readonly Player _player;
  private IInteractionRepo _repo = null!;
  private IInteractable? _focus;
  private string _lastPrompt = string.Empty;

  public InteractionComponent(Player player) : base(player)
  {
    _player = player;
  }

  // Ready() runs from the base constructor, before this class's fields are
  // assigned, so the owner is read through Owner.
  protected override void Ready()
  {
    var player = GetOwner<Player>();
    _repo = Bootstrap.Instance.Services.Get<IInteractionRepo>();

    if (player.Camera is null)
    {
      return;
    }

    SetPhysicsProcess(true);
    SetUnhandledInput(true);
  }

  protected override void PhysicsProcess(double delta)
  {
    if (!_player.InputEnabled)
    {
      Publish(string.Empty);
      _focus = null;
      return;
    }

    _focus = Raycast();
    Publish(_focus?.CanInteract == true ? _focus.Prompt : string.Empty);
  }

  protected override void UnhandledInput(InputEvent @event)
  {
    if (!@event.IsActionPressed("interact"))
    {
      return;
    }

    var target = _focus;
    if (target is null || !target.CanInteract)
    {
      return;
    }

    _focus = null;
    target.Interact(_player);
    _player.GetViewport()?.SetInputAsHandled();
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

    var excluded = new Godot.Collections.Array<Rid> { _player.GetRid() };
    using var excludedStorage = (Godot.Collections.Array)excluded;
    using var query = PhysicsRayQueryParameters3D.Create(from, to, INTERACTABLE_MASK, excluded);
    query.CollideWithAreas = true;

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
    Bootstrap.Instance.Events.Publish(new GameEvents.InteractionFocusChanged(prompt));
  }
}
