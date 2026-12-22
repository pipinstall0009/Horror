namespace Horror.UI;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Godot;
using GodotTask;
using Horror.Framework;
using Horror.Gameplay.Narrative;
using Horror.Logic;
using Horror.Logic.Narrative;
using Horror.Logic.Options;
using R3;

public sealed partial class NarrativePanel : CanvasLayer
{
  private const string VOICE_WAVE = "res://assets/ui/narrative/voice-wave.png";
  private static readonly Color Ink = new(0.91f, 0.91f, 0.88f);
  private static readonly Color Brass = new(0.84f, 0.66f, 0.44f);
  private static readonly Color Muted = new(0.63f, 0.68f, 0.70f);
  private string _mouseOwner = string.Empty;
  private readonly List<Button> _buttons = [];
  private readonly ReactiveProperty<NarrativeView?> _view = new(null);
  private IDisposable? _changes;
  private IDisposable? _opens;
  private IDisposable? _binding;
  private CancellationTokenSource? _reveal;
  private NarrativeSession _session = null!;
  private IAppRepo _app = null!;
  private OptionsRepo _gameOptions = null!;
  private ScrollContainer _textScroll = null!;
  private ProgressBar _deadline = null!;
  private int _journalPage = -1;
  private PanelContainer _panel = null!;
  private Label _speaker = null!;
  private Label _text = null!;
  private VBoxContainer _options = null!;
  private readonly NarrativeOverlayFlow _overlay = new();
  private IDisposable? _overlayBinding;
  private bool DialogueVisible => _overlay.Value is NarrativeOverlayFlow.State.Dialogue;
  private bool JournalVisible => _overlay.Value is NarrativeOverlayFlow.State.Journal;

  public override void _Ready()
  {
    Layer = 30;
    _mouseOwner = $"narrative-panel-{GetInstanceId()}";
    var bootstrap = Bootstrap.Instance;
    _session = bootstrap.Services.Get<NarrativeSession>();
    _app = bootstrap.Services.Get<IAppRepo>();
    _gameOptions = bootstrap.Options;
    _gameOptions.SoftenLanguage.Changed += OnLanguageChanged;
    Build();
    _overlayBinding = _overlay.Bind()
      .When<NarrativeOverlayFlow.State.Closed>(_ => HidePanel())
      .When<NarrativeOverlayFlow.State.Dialogue>(_ => ShowDialogue())
      .When<NarrativeOverlayFlow.State.Journal>(_ => RenderJournal());
    _overlay.Start();
    _binding = _view.Subscribe(RenderDialogue);
    _changes = bootstrap.Events.Subscribe<NarrativeChanged>(_ => Refresh());
    _opens = bootstrap.Events.Subscribe<NarrativeOpenRequested>(_ => OpenDialogue());
    if (_session.View is not null)
    {
      OpenDialogue();
    }
  }

  public override void _ExitTree()
  {
    _opens?.Dispose();
    _changes?.Dispose();
    _overlayBinding?.Dispose();
    _overlay.Stop();
    _binding?.Dispose();
    _view.Dispose();
    _gameOptions?.SoftenLanguage.Changed -= OnLanguageChanged;
    CancelReveal();
    _app?.CaptureMouse(_mouseOwner);
  }

  public override void _Process(double delta)
  {
    _session.AdvanceDeadline(delta);
    if (_deadline.Visible && _session.RemainingMilliseconds is { } remaining)
    {
      _deadline.Value = remaining;
    }
  }

  public override void _UnhandledInput(InputEvent @event)
  {
    if (@event.IsActionPressed("pause") && (DialogueVisible || JournalVisible))
    {
      if (DialogueVisible)
      {
        _session.Suspend();
      }
      Close();
      GetViewport().SetInputAsHandled();
    }
    else if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.J } && !DialogueVisible)
    {
      if (JournalVisible)
      {
        Close();
      }
      else if (_app.MouseReleases.Value == 0)
      {
        OpenJournal();
      }
      else
      {
        return;
      }

      GetViewport().SetInputAsHandled();
    }
  }

  private void Build()
  {
    _panel = new PanelContainer
    {
      Visible = false,
      MouseFilter = Control.MouseFilterEnum.Stop,
      GrowVertical = Control.GrowDirection.Begin
    };
    var shell = Surface(new(0.039f, 0.050f, 0.057f, 0.97f), new(0.27f, 0.31f, 0.32f));
    shell.BorderWidthTop = 2;
    shell.ShadowColor = new(0, 0, 0, 0.57f);
    shell.ShadowSize = 16;
    shell.ShadowOffset = new Vector2(0, 6);
    shell.ContentMarginLeft = 25;
    shell.ContentMarginRight = 25;
    shell.ContentMarginTop = 14;
    shell.ContentMarginBottom = 16;
    _panel.AddThemeStyleboxOverride("panel", shell);
    AddChild(_panel);
    _panel.SetAnchor(Side.Left, 0.20f);
    _panel.SetAnchor(Side.Right, 0.80f);
    _panel.SetAnchor(Side.Top, 0.94f);
    _panel.SetAnchor(Side.Bottom, 0.94f);
    _panel.OffsetLeft = 0;
    _panel.OffsetRight = 0;
    _panel.OffsetTop = -270;
    _panel.OffsetBottom = 0;
    var body = new VBoxContainer();
    body.AddThemeConstantOverride("separation", 11);
    _panel.AddChild(body);
    var header = new HBoxContainer();
    header.AddThemeConstantOverride("separation", 12);
    body.AddChild(header);
    var wave = new TextureRect
    {
      Texture = GD.Load<Texture2D>(VOICE_WAVE),
      ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
      StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
      CustomMinimumSize = new Vector2(44, 25),
      MouseFilter = Control.MouseFilterEnum.Ignore
    };
    header.AddChild(wave);
    _speaker = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    _speaker.AddThemeColorOverride("font_color", Brass);
    _speaker.AddThemeFontSizeOverride("font_size", 21);
    header.AddChild(_speaker);
    var dismiss = new Label { Text = "ESC  Отложить", VerticalAlignment = VerticalAlignment.Center };
    dismiss.AddThemeColorOverride("font_color", Muted);
    dismiss.AddThemeFontSizeOverride("font_size", 14);
    header.AddChild(dismiss);
    body.AddChild(new HSeparator { Modulate = new Color(0.75f, 0.62f, 0.48f, 0.55f) });
    _textScroll = new ScrollContainer
    {
      HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
      VerticalScrollMode = ScrollContainer.ScrollMode.Auto
    };
    body.AddChild(_textScroll);
    _text = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    _text.AddThemeFontSizeOverride("font_size", 19);
    _text.AddThemeColorOverride("font_color", Ink);
    _textScroll.AddChild(_text);
    _deadline = new ProgressBar
    {
      Visible = false,
      ShowPercentage = false,
      CustomMinimumSize = new Vector2(0, 5),
      MouseFilter = Control.MouseFilterEnum.Ignore
    };
    body.AddChild(_deadline);
    SetProcess(false);
    _options = new VBoxContainer();
    _options.AddThemeConstantOverride("separation", 6);
    body.AddChild(_options);
  }

  private void OpenDialogue() => _overlay.Input(new NarrativeOverlayFlow.ShowDialogue());

  private void OpenJournal()
  {
    _journalPage = -1;
    _overlay.Input(new NarrativeOverlayFlow.ShowJournal());
  }

  private void Close() => _overlay.Input(new NarrativeOverlayFlow.Close());

  private void ShowDialogue()
  {
    _app.ReleaseMouse(_mouseOwner);
    _view.Value = _session.GetView(_gameOptions.SoftenLanguage.Value);
  }

  private void Refresh()
  {
    if (DialogueVisible)
    {
      _view.Value = _session.GetView(_gameOptions.SoftenLanguage.Value);
    }
    else if (JournalVisible)
    {
      RenderJournal();
    }
  }

  private void RenderDialogue(NarrativeView? view)
  {
    if (!DialogueVisible)
    {
      return;
    }

    CancelReveal();
    SetProcess(false);
    _deadline.Hide();
    ClearButtons();
    if (view is null)
    {
      Close();
      return;
    }

    _speaker.Text = Display(view.Speaker);
    _textScroll.CustomMinimumSize = new Vector2(0, 105);
    _textScroll.ScrollVertical = 0;
    var leadingLine = view.InterruptedLine is { } line ? $"Герой: {line}\n" : string.Empty;
    var bodyLine = view.BodyReaction is { } reaction ? $"\n{reaction}" : string.Empty;
    var echoLine = view.Echoes is { Count: > 0 } echoes ? $"\n\n{string.Join("\n", echoes)}" : string.Empty;
    _text.Text = leadingLine + view.Text + bodyLine + echoLine;
    if (view.DeadlineMs is { } maximum && _session.RemainingMilliseconds is { } remaining)
    {
      _deadline.MaxValue = maximum;
      _deadline.Value = remaining;
      _deadline.Show();
    }
    Show();
    _panel.Show();
    foreach (var option in view.Options)
    {
      AddButton(option.Text, () => _session.Choose(view.Revision, option.Id));
    }

    if (view.RevealMs > 0)
    {
      foreach (var button in _buttons)
      {
        button.Disabled = true;
      }

      _reveal = new CancellationTokenSource();
      RevealAsync(view.RevealMs, _reveal.Token).Forget();
    }
    else
    {
      EnableChoiceInput();
    }
  }

  private async GDTask RevealAsync(int milliseconds, CancellationToken token)
  {
    try
    {
      await GDTask.Delay(milliseconds, token);
      if (token.IsCancellationRequested || !IsInsideTree() || !DialogueVisible)
      {
        return;
      }

      foreach (var button in _buttons)
      {
        button.Disabled = false;
      }
      EnableChoiceInput();
    }
    catch (OperationCanceledException) when (token.IsCancellationRequested)
    {
    }
  }

  private void EnableChoiceInput()
  {
    SetProcess(_deadline.Visible);
    FocusFirst();
  }

  private void RenderJournal()
  {
    SetProcess(false);
    _deadline.Hide();
    ClearButtons();
    _app.ReleaseMouse(_mouseOwner);
    _speaker.Text = _session.Profile is { } profile ? $"Личный журнал · {profile.Name}" : "Личный журнал";
    _textScroll.CustomMinimumSize = new Vector2(0, 240);
    var entries = _session.Pages.Select(page => (page.Title, page.Text, page.Mood)).ToList();
    if (_session.Ending is { } ending)
    {
      entries.Add((ending.Title, ending.Text, null));
      if (ending.Letter is { } letter)
      {
        entries.Add(("Письмо из будущего", letter, null));
      }
    }

    _textScroll.ScrollVertical = 0;
    if (entries.Count == 0)
    {
      _text.Text = "Здесь пока пусто.";
    }
    else
    {
      _journalPage = _journalPage < 0 ? entries.Count - 1 : Math.Min(_journalPage, entries.Count - 1);
      var (title, text, entryMood) = entries[_journalPage];
      var mood = entryMood is { } value ? $" · {value}" : string.Empty;
      _text.Text = Display($"{title} · {_journalPage + 1}/{entries.Count}{mood}\n\n{text}");
      if (_journalPage > 0)
      {
        AddButton("Предыдущая запись", () => ChangePage(-1));
      }
      if (_journalPage + 1 < entries.Count)
      {
        AddButton("Следующая запись", () => ChangePage(1));
      }
    }
    AddButton("Закрыть", Close);
    Show();
    _panel.Show();
    FocusFirst();
  }

  private void ChangePage(int step)
  {
    _journalPage += step;
    RenderJournal();
  }

  private string Display(string text) => _gameOptions.SoftenLanguage.Value ? _session.Language.Soften(text) : text;

  private void OnLanguageChanged(bool softened) => Refresh();

  private void AddButton(string label, Action action)
  {
    var button = new Button
    {
      Text = $"‹  {label}",
      Alignment = HorizontalAlignment.Left,
      AutowrapMode = TextServer.AutowrapMode.WordSmart,
      CustomMinimumSize = new Vector2(0, 35)
    };
    button.AddThemeFontSizeOverride("font_size", 17);
    button.AddThemeColorOverride("font_color", Ink);
    button.AddThemeColorOverride("font_focus_color", new Color(1, 0.91f, 0.76f));
    button.AddThemeStyleboxOverride("normal", Surface(new(0.082f, 0.106f, 0.119f), new(0.15f, 0.19f, 0.20f)));
    button.AddThemeStyleboxOverride("hover", Surface(new(0.14f, 0.17f, 0.18f), Brass));
    button.AddThemeStyleboxOverride("pressed", Surface(new(0.18f, 0.16f, 0.12f), Brass));
    button.AddThemeStyleboxOverride("disabled", Surface(new(0.067f, 0.075f, 0.079f), new(0.12f, 0.14f, 0.15f)));
    button.AddThemeStyleboxOverride("focus", Surface(Colors.Transparent, Brass));
    button.Pressed += action;
    _options.AddChild(button);
    _buttons.Add(button);
  }

  private static StyleBoxFlat Surface(Color fill, Color border)
    => new()
    {
      BgColor = fill,
      BorderColor = border,
      BorderWidthLeft = 2,
      BorderWidthRight = 1,
      BorderWidthTop = 1,
      BorderWidthBottom = 1,
      CornerRadiusTopLeft = 5,
      CornerRadiusTopRight = 5,
      CornerRadiusBottomLeft = 5,
      CornerRadiusBottomRight = 5,
      ContentMarginLeft = 12,
      ContentMarginRight = 12,
      ContentMarginTop = 5,
      ContentMarginBottom = 5
    };

  private void FocusFirst()
  {
    if (_buttons.Count > 0)
    {
      _buttons[0].GrabFocus();
    }
  }

  private void ClearButtons()
  {
    foreach (var button in _buttons)
    {
      _options.RemoveChild(button);
      button.QueueFree();
    }
    _buttons.Clear();
  }

  private void HidePanel()
  {
    SetProcess(false);
    _view.Value = null;
    Hide();
    _panel.Hide();
    CancelReveal();
    _app.CaptureMouse(_mouseOwner);
  }

  private void CancelReveal()
  {
    _reveal?.Cancel();
    _reveal?.Dispose();
    _reveal = null;
  }
}
