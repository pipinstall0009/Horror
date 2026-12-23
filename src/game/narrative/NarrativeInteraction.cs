namespace Horror.Gameplay.Narrative;

using System;
using Godot;
using Horror.Framework;
using Horror.Gameplay.Interaction;
using Horror.Logic.Events;
using Horror.Logic.Narrative;

public sealed partial class NarrativeInteraction : Area3D, IInteractable
{
  [Export] public string EntryId { get; set; } = string.Empty;
  [Export] public string YieldTo { get; set; } = string.Empty;
  [Export] public string Sound { get; set; } = string.Empty;

  private NarrativeSession _session = null!;
  private IEventBus _events = null!;
  private string _prompt = string.Empty;
  private int _inputRevision = -1;
  private long _narrativeRevision = -1;
  private uint _interactionLayer;
  private IDisposable? _changes;

  public bool CanInteract => _session is not null && _session.CanEnter(EntryId)
    && (YieldTo.Length == 0 || !_session.CanEnter(YieldTo));
  public string Prompt
  {
    get
    {
      if (_session is null)
      {
        return string.Empty;
      }
      if (_inputRevision != InputBindingStore.Revision || _narrativeRevision != _session.Revision)
      {
        _inputRevision = InputBindingStore.Revision;
        _narrativeRevision = _session.Revision;
        _prompt = InputPrompt.For("interact", _session.Prompt(EntryId)!);
      }
      return _prompt;
    }
  }

  public override void _Ready()
  {
    var bootstrap = Bootstrap.Instance;
    _session = bootstrap.Services.Get<NarrativeSession>();
    _events = bootstrap.Events;
    if (YieldTo.Length > 0 && (_session.Prompt(YieldTo) is null || YieldTo == EntryId))
    {
      throw new InvalidOperationException($"{GetPath()}: invalid priority entry '{YieldTo}'");
    }
    if (_session.Prompt(EntryId) is null)
    {
      throw new InvalidOperationException($"{GetPath()}: unknown narrative entry '{EntryId}'");
    }
    _interactionLayer = CollisionLayer;
    CollisionLayer = CanInteract ? _interactionLayer : 0;
    _changes = _events.Subscribe<NarrativeChanged>(_ =>
      SetDeferred(PropertyName.CollisionLayer, CanInteract ? _interactionLayer : 0));
  }

  public override void _ExitTree()
  {
    _changes?.Dispose();
    _changes = null;
    CollisionLayer = _interactionLayer;
  }

  public void Interact(Node3D interactor)
  {
    if (CanInteract && _session.Enter(EntryId))
    {
      if (Sound.Length > 0)
      {
        Bootstrap.Instance.AudioRepo.PlaySfx(Sound, -13f);
      }
      _events.Publish(new NarrativeOpenRequested());
    }
  }
}

public readonly record struct NarrativeOpenRequested;
