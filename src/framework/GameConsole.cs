namespace Horror.Framework;

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// In-game developer console (F12 by default). Commands are registered by any
/// system that needs them; the console itself only parses and dispatches.
/// </summary>
public partial class GameConsole : CanvasLayer
{
  private sealed record Command(string Name, Action<string[]> Handler, string Help);

  private readonly Dictionary<string, Command> _commands = new(StringComparer.OrdinalIgnoreCase);
  private readonly List<string> _history = new();
  private int _historyIndex;

  private PanelContainer _panel = null!;
  private RichTextLabel _log = null!;
  private LineEdit _input = null!;
  private GameLogger? _logger;

  public override void _Ready()
  {
    Layer = 100;
    ProcessMode = ProcessModeEnum.Always;
    Visible = false;

    var root = new Control
    {
      Name = "ConsoleRoot",
      MouseFilter = Control.MouseFilterEnum.Ignore,
    };
    root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    AddChild(root);

    _panel = new PanelContainer
    {
      Name = "Panel",
      MouseFilter = Control.MouseFilterEnum.Stop,
    };
    _panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
    _panel.OffsetTop = -320f;
    root.AddChild(_panel);

    var margin = new MarginContainer();
    foreach (var side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
    {
      margin.AddThemeConstantOverride(side, 8);
    }
    _panel.AddChild(margin);

    var box = new VBoxContainer();
    margin.AddChild(box);

    _log = new RichTextLabel
    {
      ScrollFollowing = true,
      SelectionEnabled = true,
      SizeFlagsVertical = Control.SizeFlags.ExpandFill,
    };
    box.AddChild(_log);

    _input = new LineEdit
    {
      PlaceholderText = "команда… (help)",
      ClearButtonEnabled = true,
    };
    _input.TextSubmitted += OnTextSubmitted;
    box.AddChild(_input);

    RegisterCoreCommands();
  }

  public override void _ExitTree()
  {
    _logger?.MessageLogged -= AppendLine;
    _logger = null;

    _input.TextSubmitted -= OnTextSubmitted;
  }

  public void Initialize(GameLogger logger)
  {
    _logger = logger;
    logger.MessageLogged += AppendLine;
  }

  public bool UnregisterCommand(string name) => _commands.Remove(name);

  public GameConsole RegisterCommand(string name, Action<string[]> handler, string help = "")
  {
    _commands[name] = new Command(name, handler, help);
    return this;
  }

  public GameConsole WithAliases(string name, params string[] aliases)
  {
    if (!_commands.TryGetValue(name, out var command))
    {
      return this;
    }

    foreach (var alias in aliases)
    {
      _commands[alias] = command;
    }

    return this;
  }

  public IEnumerable<string> CommandNames
    => _commands.Values.Select(command => command.Name).Distinct().OrderBy(name => name);

  public void AppendLine(string line)
  {
    if (_log is null)
    {
      return;
    }

    _log.AppendText($"{line}\n");
  }

  public void Toggle()
  {
    Visible = !Visible;
    if (Visible)
    {
      _input.GrabFocus();
    }
    else
    {
      _input.ReleaseFocus();
    }
  }

  public override void _UnhandledInput(InputEvent @event)
  {
    if (@event.IsActionPressed("debug_console"))
    {
      Toggle();
      GetViewport().SetInputAsHandled();
      return;
    }

    if (!Visible)
    {
      return;
    }

    if (@event.IsActionPressed("ui_cancel"))
    {
      Toggle();
      GetViewport().SetInputAsHandled();
    }
  }

  private void OnTextSubmitted(string text)
  {
    var trimmed = text.Trim();
    _input.Clear();

    if (string.IsNullOrEmpty(trimmed))
    {
      return;
    }

    _history.Add(trimmed);
    _historyIndex = _history.Count;
    AppendLine($"> {trimmed}");
    Execute(trimmed);
  }

  private void Execute(string line)
  {
    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length == 0)
    {
      return;
    }

    var name = parts[0];
    var args = parts.Skip(1).ToArray();

    if (!_commands.TryGetValue(name, out var command))
    {
      AppendLine($"[ошибка] Неизвестная команда «{name}». Введите «help».");
      return;
    }

    try
    {
      command.Handler(args);
    }
    catch (Exception exception)
    {
      AppendLine($"[error] {exception.Message}");
    }
  }

  private void RegisterCoreCommands()
  {
    RegisterCommand("help", _ =>
    {
      AppendLine("Доступные команды:");
      foreach (var name in CommandNames)
      {
        var help = _commands[name].Help;
        AppendLine($"  {name}{(string.IsNullOrEmpty(help) ? string.Empty : $" — {help}")}");
      }
    }, "список команд");

    RegisterCommand("clear", _ => _log.Clear(), "очистить консоль");
    RegisterCommand("hide", _ => Toggle(), "закрыть консоль");
    RegisterCommand("history", _ =>
    {
      for (var i = 0; i < _history.Count; i++)
      {
        AppendLine($"  {i}: {_history[i]}");
      }
    }, "история команд");
  }
}
