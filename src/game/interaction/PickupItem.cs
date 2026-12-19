namespace Horror.Gameplay.Interaction;

using Godot;
using Horror.Framework;
using Horror.Logic.Interaction;
using Horror.Logic.Items;
using Horror.Logic.Objectives;

/// <summary>
/// A pickup the player can collect. It only knows its item id and how many to
/// grant; the inventory repository and the item catalog handle the rest.
/// </summary>
public partial class PickupItem : StaticBody3D, IInteractable
{
  [Export] public string ItemId { get; set; } = "battery";
  [Export] public int Amount { get; set; } = 1;
  [Export] public string DisplayName { get; set; } = "предмет";

  [Export] public string CollectedFlag { get; set; } = string.Empty;

  private InteractionGate _gate = null!;

  public override void _Ready()
  {
    var services = Bootstrap.Instance.Services;
    _gate = new InteractionGate(services.Get<IInventoryRepo>(), services.Get<IObjectiveRepo>(), CollectedFlag);
    if (_gate.State == InteractionState.Completed)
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
      _prompt = InputPrompt.For("interact", $"взять {DisplayName}");
    }

    return _prompt;
  }

  public string Prompt => PromptForBinding();

  public bool CanInteract => _gate.State == InteractionState.Available;

  public void Interact(Node3D interactor)
  {
    if (!_gate.TryCollect(ItemId, Amount))
    {
      return;
    }

    Bootstrap.Instance.AudioRepo.PlaySfx("pickup", -10f);
    Bootstrap.Instance.Logger.Log($"Подобрано: {ItemId} x{Amount}.");
    QueueFree();
  }
}
