namespace Horror.Gameplay.Interaction;

using Godot;
using Horror.Framework;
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

  private bool _used;

  public string Prompt => InputPrompt.For("interact", PromptText);

  public bool CanInteract => !(_used && SingleUse);

  public void Interact(Node3D interactor)
  {
    _used = true;
    Bootstrap.Instance.AudioRepo.PlaySfx("interact", -12f);
    Bootstrap.Instance.Logger.Log($"Взаимодействие: {PromptText}.");

    if (string.IsNullOrEmpty(Flag))
    {
      return;
    }

    if (Bootstrap.Instance.Services.TryGet<IObjectiveRepo>(out var objectives))
    {
      objectives!.SetFlag(Flag);
    }
  }
}
