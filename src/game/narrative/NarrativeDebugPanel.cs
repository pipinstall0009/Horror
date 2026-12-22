#if RUN_TESTS
namespace Horror.Gameplay.Narrative;

using System;
using System.Globalization;
using System.Text;
using Godot;
using Horror.Logic.Events;
using Horror.Logic.Narrative;

internal sealed partial class NarrativeDebugPanel : PanelContainer
{
  private readonly RichTextLabel _report = new() { SelectionEnabled = true, SizeFlagsVertical = SizeFlags.ExpandFill };
  private readonly LineEdit _seed = new() { PlaceholderText = "1–4294967295", SizeFlagsHorizontal = SizeFlags.ExpandFill };
  private readonly Label _message = new();
  private readonly Button _apply = new() { Text = "Задать RNG" };
  private readonly Button _close = new() { Text = "Скрыть" };
  private Func<NarrativeSession?>? _resolveSession;
  private IDisposable? _changes;

  public void Bind(Func<NarrativeSession?> session, IEventBus events)
  {
    _resolveSession = session;
    _changes = events.Subscribe<NarrativeChanged>(_ =>
    {
      if (IsVisibleInTree())
      {
        Refresh();
      }
    });
  }

  public override void _Ready()
  {
    AnchorRight = 1;
    AnchorBottom = 1;
    AnchorLeft = 0.54f;
    OffsetLeft = 12;
    OffsetRight = -12;
    OffsetTop = 12;
    OffsetBottom = -332;
    var content = new VBoxContainer();
    AddChild(content);
    var header = new HBoxContainer();
    content.AddChild(header);
    header.AddChild(new Label { Text = "Состояние сюжета", SizeFlagsHorizontal = SizeFlags.ExpandFill });
    header.AddChild(_close);
    content.AddChild(_report);
    var controls = new HBoxContainer();
    content.AddChild(controls);
    controls.AddChild(_seed);
    controls.AddChild(_apply);
    content.AddChild(_message);
    _close.Pressed += Hide;
    _apply.Pressed += ApplySeed;
    _seed.TextSubmitted += OnSeedSubmitted;
    Hide();
  }

  public override void _ExitTree()
  {
    _changes?.Dispose();
    _changes = null;
    _close.Pressed -= Hide;
    _apply.Pressed -= ApplySeed;
    _seed.TextSubmitted -= OnSeedSubmitted;
  }

  public void Open()
  {
    Refresh();
    Show();
  }

  private void OnSeedSubmitted(string text) => ApplySeed();

  private void ApplySeed()
  {
    if (_resolveSession?.Invoke() is not { } session
      || !uint.TryParse(_seed.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value == 0)
    {
      _message.Text = "Введите целое число от 1 до 4294967295.";
      return;
    }
    session.SetRiskSeed(value);
    _message.Text = $"Задано состояние RNG {value}.";
  }

  private void Refresh()
  {
    _message.Text = string.Empty;
    if (_resolveSession?.Invoke() is not { } session)
    {
      _report.Text = "Сюжетная сессия ещё не создана.";
      return;
    }

    var state = session.Inspect();
    var report = new StringBuilder();
    var culture = CultureInfo.InvariantCulture;
    report.AppendLine(culture, $"Профиль {state.Profile ?? "—"} · RNG {state.Seed}");
    report.AppendLine(culture, $"Сцена {state.Entry ?? "—"} · узел {state.Node ?? "—"}");
    report.AppendLine().AppendLine("Показатели");
    foreach (var meter in state.Meters)
    {
      report.AppendLine(culture, $"  {meter.Key} = {meter.Value}");
    }
    report.AppendLine().AppendLine("Факты");
    foreach (var fact in state.Facts)
    {
      report.AppendLine(culture, $"  {fact}");
    }
    report.AppendLine().AppendLine("Очередь");
    foreach (var queued in state.Queue)
    {
      var echo = queued.Echo is { } definition ? $" · эхо {definition.At} (показано {queued.EchoPlayed})" : string.Empty;
      report.AppendLine(culture, $"  {queued.Id} → {queued.Entry}{echo}");
    }
    report.AppendLine().AppendLine("Эпилоги");
    foreach (var ending in state.Endings)
    {
      report.AppendLine(culture, $"  {ending.Id} · приоритет {ending.Priority} · {(ending.Eligible ? "доступен" : "закрыт")}");
    }
    _report.Text = report.ToString();
  }
}
#endif
