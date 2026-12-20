namespace Horror.Gameplay.Interaction;

using Godot;
using Horror.Framework;
using Horror.Logic.Objectives;

/// <summary>A one-way story door. The session flag survives checkpoint restoration.</summary>
public sealed partial class HingedDoor : StaticBody3D, IInteractable
{
  [Export] public string Flag { get; set; } = string.Empty;
  [Export] public float TravelDegrees { get; set; } = -100f;
  private IObjectiveRepo _flags = null!;
  private float _openYaw;
  private int _revision = -1;
  private string _prompt = string.Empty;

  public bool CanInteract => !_flags.HasFlag(Flag);
  public string Prompt
  {
    get
    {
      if (_revision != InputBindingStore.Revision)
      {
        _revision = InputBindingStore.Revision;
        _prompt = InputPrompt.For("interact", "открыть дверь");
      }

      return _prompt;
    }
  }

  public override void _Ready()
  {
    System.ArgumentException.ThrowIfNullOrWhiteSpace(Flag);
    _flags = Bootstrap.Instance.Services.Get<IObjectiveRepo>();
    _openYaw = Rotation.Y + Mathf.DegToRad(TravelDegrees);
    if (!CanInteract)
    {
      Rotation = Vector3.Up * _openYaw;
    }
  }

  public void Interact(Node3D interactor)
  {
    if (!CanInteract)
    {
      return;
    }

    _flags.SetFlag(Flag);
    Bootstrap.Instance.AudioRepo.PlaySfx("interact", -12f);
    var tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
    tween.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    tween.TweenProperty(this, "rotation:y", _openYaw, 0.61);
  }
}
