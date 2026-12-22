namespace Horror.Gameplay.Levels;

using System;
using Godot;
using Horror.Framework;
using Horror.Gameplay.Interaction;
using Horror.Logic.World;

public sealed partial class LevelRoute : Area3D, IInteractable
{
  [Export] public string Destination { get; set; } = string.Empty;
  [Export] public string Entrypoint { get; set; } = string.Empty;
  [Export] public string Action { get; set; } = string.Empty;

  private IWorldRepo _world = null!;
  private bool _departing;
  private int _revision = -1;
  private string _prompt = string.Empty;

  public bool CanInteract => !_departing && _world is not null;
  public string Prompt
  {
    get
    {
      if (_revision != InputBindingStore.Revision)
      {
        _revision = InputBindingStore.Revision;
        _prompt = InputPrompt.For("interact", Action);
      }
      return _prompt;
    }
  }

  public override void _Ready()
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(Destination);
    ArgumentException.ThrowIfNullOrWhiteSpace(Action);
    _world = Bootstrap.Instance.Services.Get<IWorldRepo>();
  }

  public void Interact(Node3D interactor)
  {
    if (!CanInteract)
    {
      return;
    }

    _departing = true;
    CallDeferred(MethodName.Depart);
  }

  private void Depart()
  {
    if (IsInsideTree() && !IsQueuedForDeletion())
    {
      _world.Transition(Destination, string.IsNullOrEmpty(Entrypoint) ? null : Entrypoint);
    }
  }
}
