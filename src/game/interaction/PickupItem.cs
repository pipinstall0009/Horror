namespace Horror.Gameplay.Interaction;

using Godot;
using Horror.Framework;
using Horror.Logic.Items;

/// <summary>
/// A pickup the player can collect. It only knows its item id and how many to
/// grant; the inventory repository and the item catalog handle the rest.
/// </summary>
public partial class PickupItem : StaticBody3D, IInteractable
{
  [Export] public string ItemId { get; set; } = "battery";
  [Export] public int Amount { get; set; } = 1;
  [Export] public string DisplayName { get; set; } = "предмет";

  public string Prompt => InputPrompt.For("interact", $"взять {DisplayName}");

  public bool CanInteract => true;

  public void Interact(Node3D interactor)
  {
    if (!Bootstrap.Instance.Services.TryGet<IInventoryRepo>(out var inventory))
    {
      Bootstrap.Instance.Logger.Warn("Инвентарь недоступен — предмет не подобран.");
      return;
    }

    if (!inventory!.Add(ItemId, Amount))
    {
      Bootstrap.Instance.Logger.Log("Инвентарь полон.");
      return;
    }

    Bootstrap.Instance.AudioRepo.PlaySfx("pickup", -10f);
    Bootstrap.Instance.Logger.Log($"Подобрано: {ItemId} x{Amount}.");
    QueueFree();
  }
}
