namespace Horror.Gameplay.Interaction;

using Godot;
using Horror.Framework;
using Horror.Logic.Interaction;
using Horror.Logic.Items;
using Horror.Logic.Objectives;

/// <summary>
/// Generic interactable for doors, notes, levers and switches. Interacting can
/// set a session flag, which is how story progression and flag-based objectives
/// advance without either side knowing about the other.
/// </summary>
public partial class SimpleInteractable : StaticBody3D, IInteractable
{
  [Export] public string PromptText { get; set; } = "осмотреть";
  [Export] public string Flag { get; set; } = string.Empty;
  [Export] public bool SingleUse { get; set; } = true;

  [Export] public string RequiredItemId { get; set; } = string.Empty;
  [Export] public string LockedPrompt { get; set; } = "Заперто";
  [Export] public bool RemoveOnUse { get; set; }

  private InteractionGate _gate = null!;

  public override void _Ready()
  {
    var services = Bootstrap.Instance.Services;
    _gate = new InteractionGate(services.Get<IInventoryRepo>(), services.Get<IObjectiveRepo>(),
      Flag, RequiredItemId, SingleUse);
    if (RemoveOnUse && _gate.State == InteractionState.Completed)
    {
      QueueFree();
    }
  }

  private int _revision = -1;
  private string _prompt = string.Empty;

  private string PromptForBinding()
  {
    if (_revision != InputBindingStore.Revision)
    {
      _revision = InputBindingStore.Revision;
      _prompt = InputPrompt.For("interact", PromptText);
    }

    return _prompt;
  }

  public string Prompt => _gate.State == InteractionState.Locked
    ? LockedPrompt
    : PromptForBinding();

  public bool CanInteract => _gate.State != InteractionState.Completed;

  public void Interact(Node3D interactor)
  {
    if (!_gate.TryUse())
    {
      return;
    }

    Bootstrap.Instance.AudioRepo.PlaySfx("interact", -12f);
    if (RemoveOnUse)
    {
      QueueFree();
    }
  }
}
