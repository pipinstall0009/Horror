namespace Horror.Framework;

using System.Linq;
using System.Text;
using Godot;

/// <summary>
/// Debug overlay (F1) that reports FPS and the current logic-block state of every
/// node in the <c>state</c> group.
/// </summary>
public partial class DebugPanel : CanvasLayer
{
  private Label _label = null!;
  private double _refreshTimer;
  private bool _visible;

  public override void _Ready()
  {
    Layer = 99;
    ProcessMode = ProcessModeEnum.Always;

    _label = new Label
    {
      Name = "DebugLabel",
      Position = new Vector2(12, 12),
      Visible = false,
    };
    _label.AddThemeColorOverride("font_color", new Color(0.7f, 1f, 0.7f));
    _label.AddThemeConstantOverride("outline_size", 4);
    _label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.8f));
    AddChild(_label);
  }

  public override void _UnhandledInput(InputEvent @event)
  {
    if (!@event.IsActionPressed("debug_toggle"))
    {
      return;
    }

    _visible = !_visible;
    _label.Visible = _visible;
    GetViewport().SetInputAsHandled();
  }

  public override void _Process(double delta)
  {
    if (!_visible)
    {
      return;
    }

    _refreshTimer += delta;
    if (_refreshTimer < 0.15)
    {
      return;
    }

    _refreshTimer = 0;
    _label.Text = BuildReport();
  }

  private string BuildReport()
  {
    var builder = new StringBuilder();
    builder.AppendLine(System.Globalization.CultureInfo.CurrentCulture, $"FPS: {Engine.GetFramesPerSecond()}");
    builder.AppendLine(System.Globalization.CultureInfo.CurrentCulture, $"Узлов: {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)}");
    builder.AppendLine(System.Globalization.CultureInfo.CurrentCulture, $"Вызовов отрисовки: {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}");
    builder.AppendLine("--- состояние ---");

    var group = GetTree().GetNodesInGroup("state");
    using var groupStorage = (Godot.Collections.Array)group;
    var nodes = group
      .OfType<IStateInfo>()
      .Select(node => (
        Name: (node as Node)?.Name.ToString() ?? "?",
        State: node.StateLabel
      ))
      .OrderBy(pair => pair.Name);

    foreach (var (name, state) in nodes)
    {
      builder.AppendLine(System.Globalization.CultureInfo.CurrentCulture, $"{name}: {state}");
    }

    return builder.ToString();
  }
}
