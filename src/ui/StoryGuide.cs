namespace Horror.UI;

using System;
using Godot;
using Horror.Framework;
using Horror.Gameplay.Interaction;
using Horror.Gameplay.Levels;
using Horror.Gameplay.Narrative;
using Horror.Logic;
using Horror.Logic.Menu;
using Horror.Logic.Narrative;

/// <summary>Optional rehearsal hints. The scene orders suggestions without locking any route.</summary>
public sealed partial class StoryGuide : CanvasLayer
{
  [Export] public string[] MessageEntries { get; set; } = [];
  [Export] public string Chapter { get; set; } = "";
  [Export] public string[] Steps { get; set; } = [];
  [Export] public string FinishEntry { get; set; } = "";
  private NarrativeSession _story = null!;
  private IAppRepo _app = null!;
  private Node3D[] _steps = [];
  private readonly System.Collections.Generic.List<(NarrativeInteraction Area, Label3D Mark)> _optional = [];
  private Node3D? _target;
  private Label _task = null!;
  private Label _journal = null!;
  private Label _marker = null!;
  private Label _distance = null!;
  private IDisposable? _changes;
  private MenuSettings _settings = null!;
  private Control _card = null!;
  private double _suggestion = 6;
  private double _help;
  private bool _marksVisible;
  private int _bindings;
  private int _lastCount;
  private int _meters = -1;
  private double _notice;
  private static readonly Color Gold = new("efc68a");

  public override void _Ready()
  {
    Layer = 12;
    _settings = Bootstrap.Instance.Services.Get<MainMenuRepo>().Settings;
    _app = Bootstrap.Instance.Services.Get<IAppRepo>();
    _story = Bootstrap.Instance.Services.Get<NarrativeSession>();
    _steps = Array.ConvertAll(Steps, name => GetParent().GetNode<Node3D>(name));
    foreach (var child in GetParent().GetChildren())
    {
      if (child is NarrativeInteraction area && Array.IndexOf(_steps, area) < 0)
      {
        var mark = new Label3D
        {
          Text = "◇",
          FontSize = 29,
          PixelSize = 0.003f,
          Modulate = Gold,
          Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
          VisibilityRangeEnd = 4.5f,
          VisibilityRangeEndMargin = 0.25f
        };
        area.AddChild(mark);
        _optional.Add((area, mark));
      }
    }
    _lastCount = _story.PageCount;
    var panel = new PanelContainer { Position = new Vector2(44, 40), MouseFilter = Control.MouseFilterEnum.Ignore };
    panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
    {
      BgColor = new Color("101718d9"),
      BorderColor = Gold,
      BorderWidthLeft = 3,
      ContentMarginLeft = 20,
      ContentMarginRight = 28,
      ContentMarginTop = 13,
      ContentMarginBottom = 15
    });
    _card = panel;
    AddChild(panel);
    var stack = new VBoxContainer();
    panel.AddChild(stack);
    stack.AddChild(Caption(Chapter.ToUpperInvariant(), 15, Gold));
    _task = Caption("", 22, new Color("fffaed"));
    stack.AddChild(_task);
    _journal = Caption("", 15, new Color("c9d2ce"));
    stack.AddChild(_journal);
    _marker = Caption("◇", 34, Gold);
    _marker.Size = new Vector2(48, 52);
    _marker.HorizontalAlignment = HorizontalAlignment.Center;
    AddChild(_marker);
    _distance = Caption("", 17, Colors.White);
    _distance.Size = new Vector2(90, 26);
    _distance.HorizontalAlignment = HorizontalAlignment.Center;
    AddChild(_distance);
    _changes = Bootstrap.Instance.Events.Subscribe<NarrativeChanged>(_ => Refresh());
    Refresh();
  }

  private static Label Caption(string text, int size, Color color)
  {
    var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
    label.AddThemeColorOverride("font_color", color);
    label.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.72f));
    label.AddThemeConstantOverride("outline_size", 4);
    label.AddThemeFontSizeOverride("font_size", size);
    return label;
  }

  private void Refresh()
  {
    RefreshMarks();
    var count = _story.PageCount;
    if (count > _lastCount)
    {
      _notice = 5;
    }
    _lastCount = count;
    UpdateNotice();
    _target = FinishEntry.Length > 0 && _story.Completed(FinishEntry)
      ? null : Array.Find(_steps, node => node is IInteractable { CanInteract: true });
    var title = _target switch
    {
      NarrativeInteraction area => _story.Prompt(area.EntryId)!,
      LevelRoute route => route.Action,
      HingedDoor => "выйти во двор",
      _ => "Вечер закончился. Загляни в журнал"
    };
    if (_target is null && !_story.Completed(FinishEntry))
    {
      title = "Осмотреться";
    }
    var next = char.ToUpperInvariant(title[0]) + title[1..];
    if (_task.Text != next)
    {
      _suggestion = 5;
      _task.Text = next;
    }
  }

  private void RefreshMarks()
  {
    foreach (var (area, mark) in _optional)
    {
      mark.Visible = _marksVisible && area.CanInteract;
    }
  }

  private void UpdateNotice()
  {
    _bindings = InputBindingStore.Revision;
    var journal = InputPrompt.KeyName(InputBindingStore.Journal);
    var guide = InputPrompt.KeyName(InputBindingStore.Guidance);
    var message = Array.Find(MessageEntries, _story.CanEnter);
    _journal.Text = message is not null ? $"{InputPrompt.KeyName(InputBindingStore.Messages)}    {_story.Prompt(message)}"
      : _notice > 0 ? $"{journal}    В тетради появилась запись" : $"{journal}    Тетрадь       {guide}    Куда идти";
    _journal.AddThemeColorOverride("font_color", _notice > 0 ? Gold : new Color("c9d2ce"));
  }

  public override void _UnhandledKeyInput(InputEvent @event)
  {
    if (@event.IsActionPressed(InputBindingStore.Guidance) && _app.MouseReleases.Value == 0)
    {
      _help = _help > 0 ? 0 : 8;
      GetViewport().SetInputAsHandled();
    }
  }

  public override void _Process(double delta)
  {
    var visible = _app.MouseReleases.Value == 0;
    var assist = _settings.Guidance == GuidanceMode.Assisted || _help > 0;
    if (_marksVisible != (visible && assist))
    {
      _marksVisible = visible && assist;
      RefreshMarks();
    }
    if (visible != Visible)
    {
      Visible = visible;
      RefreshMarks();
    }
    if (!Visible)
    {
      return;
    }
    _help = Math.Max(0, _help - delta);
    _suggestion = Math.Max(0, _suggestion - delta);
    _card.Visible = assist || (_settings.Guidance == GuidanceMode.Standard && (_suggestion > 0 || _notice > 0));
    _task.Visible = assist || _suggestion > 0;
    if ((_notice > 0 && (_notice -= delta) <= 0) || _bindings != InputBindingStore.Revision)
    {
      UpdateNotice();
    }
    if (_target is HingedDoor { CanInteract: false })
    {
      Refresh();
    }
    if (!assist || _target is null || GetViewport().GetCamera3D() is not { } camera)
    {
      _marker.Hide();
      _distance.Hide();
      return;
    }
    var position = _target is HingedDoor ? _target.ToGlobal(new Vector3(-0.48f, 1.04f, 0)) : _target.GlobalPosition;
    var size = GetViewport().GetVisibleRect().Size;
    var local = camera.ToLocal(position);
    var meters = Mathf.RoundToInt(local.Length());
    var point = local.Z >= -0.05f ? new Vector2(local.X < 0 ? 0 : size.X, size.Y / 2) : camera.UnprojectPosition(position);
    var clamped = point.Clamp(new Vector2(56, 80), size - new Vector2(56, 90));
    _marker.Visible = _distance.Visible = meters >= 3 || point.DistanceSquaredTo(size / 2) > 120 * 120;
    _marker.Text = point.X < clamped.X ? "‹" : point.X > clamped.X ? "›" : "◇";
    _marker.Position = clamped - new Vector2(24, 26);
    _distance.Position = clamped + new Vector2(-45, 19);
    if (_meters != meters)
    {
      _meters = meters;
      _distance.Text = $"{meters} м";
    }
  }

  public override void _ExitTree() => _changes?.Dispose();
}
