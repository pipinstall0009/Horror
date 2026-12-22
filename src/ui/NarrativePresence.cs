namespace Horror.UI;

using System;
using Godot;
using Horror.Framework;
using Horror.Logic.Narrative;

public sealed partial class NarrativePresence : Node3D
{
  [Export] public string Fact { get; set; } = string.Empty;
  [Export] public bool Inverted { get; set; }

  private NarrativeSession _session = null!;
  private IDisposable? _changes;

  public override void _Ready()
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(Fact);
    var bootstrap = Bootstrap.Instance;
    _session = bootstrap.Services.Get<NarrativeSession>();
    _changes = bootstrap.Events.Subscribe<NarrativeChanged>(_ => Refresh());
    Refresh();
  }

  public override void _ExitTree()
  {
    _changes?.Dispose();
    _changes = null;
  }

  private void Refresh() => Visible = _session.Knows("hero", Fact) != Inverted;
}
