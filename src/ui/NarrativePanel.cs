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
using Horror.Logic.Menu;
using Horror.Logic.Narrative;
using Horror.Logic.Options;
using Horror.UI.Menu;
using R3;

public sealed partial class NarrativePanel : CanvasLayer
{
  [Export] public string[] MessageEntries { get; set; } = [];
  private MenuSettings _preferences = null!;
  private ColorRect _shade = null!;
  private ScrollContainer _choices = null!;
  private Tween? _entrance;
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
  private bool _history;
  private Label _hint = null!;
  private JournalNotebook _notebook = null!;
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
    foreach (var id in MessageEntries)
    {
      if (_session.Prompt(id) is null)
      {
        throw new InvalidOperationException($"{GetPath()}: unknown phone entry {id}");
      }
    }
    _app = bootstrap.Services.Get<IAppRepo>();
    _preferences = bootstrap.Services.Get<MainMenuRepo>().Settings;
    _gameOptions = bootstrap.Options;
    _gameOptions.SoftenLanguage.Changed += OnLanguageChanged;
    Build();
    _notebook = new JournalNotebook(ChangeJournalSection, ChangePage, Close, Reflect);
    AddChild(_notebook);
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
    _entrance?.Kill();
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

  public override void _Input(InputEvent @event)
  {
    if (@event is InputEventKey { Pressed: true, Echo: false } key && DialogueVisible
      && key.PhysicalKeycode is >= Key.Key1 and <= Key.Key9)
    {
      var index = (int)key.PhysicalKeycode - (int)Key.Key1;
      if (index < _buttons.Count && !_buttons[index].Disabled)
      {
        _buttons[index].EmitSignal(BaseButton.SignalName.Pressed);
      }
      GetViewport().SetInputAsHandled();
    }
    else if (@event.IsActionPressed("pause") && (DialogueVisible || JournalVisible))
    {
      if (DialogueVisible)
      {
        _session.Suspend();
      }
      Close();
      GetViewport().SetInputAsHandled();
    }
    else if (@event.IsActionPressed(InputBindingStore.Messages)
      && !DialogueVisible && !JournalVisible && _app.MouseReleases.Value == 0)
    {
      var entry = Array.Find(MessageEntries, _session.CanEnter);
      if (entry is not null && _session.Enter(entry))
      {
        Bootstrap.Instance.AudioRepo.PlaySfx("phone_note", -13f);
        OpenDialogue();
        GetViewport().SetInputAsHandled();
      }
    }
    else if (@event.IsActionPressed(InputBindingStore.Journal) && !DialogueVisible)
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
    _shade = new ColorRect
    {
      MouseFilter = Control.MouseFilterEnum.Ignore,
      Material = new ShaderMaterial
      {
        Shader = new Shader
        {
          Code = """
            shader_type canvas_item;
            render_mode unshaded;
            void fragment() {
              float fade = smoothstep(0.20, 0.96, UV.y);
              COLOR = vec4(0.028, 0.037, 0.044, fade * 0.94);
            }
            """
        }
      }
    };
    AddChild(_shade);
    _shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    _panel = new PanelContainer
    {
      Visible = false,
      MouseFilter = Control.MouseFilterEnum.Stop,
      GrowVertical = Control.GrowDirection.Begin
    };
    var shell = Surface(new Color("0c10138a"), Colors.Transparent);
    shell.BorderWidthLeft = 0;
    shell.ShadowColor = new(0, 0, 0, 0.57f);
    shell.ShadowSize = 0;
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
    _panel.OffsetTop = 0;
    _panel.OffsetBottom = 0;
    var body = new VBoxContainer();
    body.AddThemeConstantOverride("separation", 7);
    _panel.AddChild(body);
    var header = new HBoxContainer();
    header.AddThemeConstantOverride("separation", 12);
    body.AddChild(header);
    header.AddChild(new ColorRect { Color = Brass, CustomMinimumSize = new Vector2(3, 18) });
    _speaker = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    _speaker.AddThemeFontOverride("font", MenuArtwork.Heading);
    _speaker.AddThemeFontSizeOverride("font_size", 21);
    header.AddChild(_speaker);
    _hint = new Label { VerticalAlignment = VerticalAlignment.Center };
    _hint.AddThemeColorOverride("font_color", Muted);
    _hint.AddThemeFontSizeOverride("font_size", 16);
    header.AddChild(_hint);
    body.AddChild(new HSeparator { Modulate = new Color(0.75f, 0.62f, 0.48f, 0.55f) });
    _textScroll = new ScrollContainer
    {
      HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
      VerticalScrollMode = ScrollContainer.ScrollMode.Auto
    };
    body.AddChild(_textScroll);
    _text = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    _text.AddThemeFontOverride("font", MenuArtwork.Body);
    _text.AddThemeConstantOverride("line_spacing", 6);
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
    _choices = new ScrollContainer
    {
      HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
      FollowFocus = true
    };
    body.AddChild(_choices);
    _options = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    _options.AddThemeConstantOverride("separation", 2);
    _choices.AddChild(_options);
  }

  private void OpenDialogue() => _overlay.Input(new NarrativeOverlayFlow.ShowDialogue());

  private void OpenJournal()
  {
    _journalPage = -1;
    _history = _session.CompletedCount > 0;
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
    if (_session.Ending is { } ending && StoryAfterwordStore.MarkComplete(ending.Id) != Error.Ok)
    {
      GD.PushWarning("Не удалось сохранить отметку о завершении истории.");
    }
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

    _notebook.Hide();
    var message = Array.IndexOf(MessageEntries, view.Entry) >= 0;
    var wide = GetViewport().GetVisibleRect().Size.X >= 1080;
    _panel.SetAnchor(Side.Left, message && wide ? .55f : wide ? .19f : .06f);
    _panel.SetAnchor(Side.Right, message && wide ? .94f : wide ? .81f : .94f);
    _panel.OffsetLeft = _panel.OffsetRight = 0;
    _shade.Visible = !message;
    var large = _preferences.BigFont;
    _text.AddThemeFontSizeOverride("font_size", large ? 27 : 22);
    _hint.Text = view.Options.Count == 1 ? "Enter    Продолжить      Esc    Отложить"
      : $"1–{view.Options.Count}    Ответить      Esc    Отложить";
    _hint.Visible = wide && !message;
    _speaker.AddThemeColorOverride("font_color", view.InterruptedLine is null ? Brass : new Color("e6a296"));
    var height = GetViewport().GetVisibleRect().Size.Y;
    var rowHeight = large ? 54 : 44;
    _choices.CustomMinimumSize = new Vector2(0, Mathf.Min(rowHeight * view.Options.Count, height * .30f));
    _choices.ScrollVertical = 0;
    if (_panel.GetThemeStylebox("panel") is StyleBoxFlat background)
    {
      background.BgColor = new Color(.04f, .055f, .062f, message || _preferences.HighContrast ? .97f : .58f);
    }
    _speaker.Text = Display(view.Speaker).ToUpperInvariant();
    _textScroll.CustomMinimumSize = new Vector2(0, Mathf.Min(height * .20f,
      view.Echoes is { Count: > 0 } || view.BodyReaction is not null ? 150 : large ? 97 : view.Text.Length < 55 ? 46 : 78));
    _textScroll.ScrollVertical = 0;
    var leadingLine = view.InterruptedLine is { } line ? $"Герой: {line}\n" : string.Empty;
    var bodyLine = view.BodyReaction is { } reaction ? $"\n{reaction}" : string.Empty;
    var echoLine = view.Echoes is { Count: > 0 } echoes ? $"\n\n{string.Join("\n", echoes)}" : string.Empty;
    _text.Text = leadingLine + view.Text + bodyLine + echoLine;
    if (!_preferences.RelaxedTimers && view.DeadlineMs is { } maximum && _session.RemainingMilliseconds is { } remaining)
    {
      _deadline.MaxValue = maximum;
      _deadline.Value = remaining;
      _deadline.Show();
    }
    Show();
    _entrance?.Kill();
    _panel.Modulate = Colors.White;
    if (!_panel.Visible && !_preferences.ReducedMotion)
    {
      _panel.Modulate = Colors.Transparent;
      _entrance = CreateTween();
      _entrance.TweenProperty(_panel, "modulate", Colors.White, .18);
    }
    _panel.Show();
    foreach (var option in view.Options)
    {
      AddButton(option.Text, () => _session.Choose(view.Revision, option.Id));
    }

    if (!_preferences.InstantText && view.RevealMs > 0)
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

  private void Reflect()
  {
    if (JournalVisible && _session.NotebookPrompt is { } entry && _session.Enter(entry.Id))
    {
      OpenDialogue();
    }
  }

  private void RenderJournal()
  {
    SetProcess(false);
    _deadline.Hide();
    ClearButtons();
    _app.ReleaseMouse(_mouseOwner);
    _panel.Hide();
    _shade.Hide();
    _notebook.OfferReflection(_session.NotebookPrompt?.Prompt);
    var source = _history ? _session.Recollections(_gameOptions.SoftenLanguage.Value) : _session.Pages;
    var entries = source.Select(page => (page.Title, page.Text, page.Mood)).ToList();
    if (!_history && _session.Ending is { } ending)
    {
      entries.Add((ending.Title, ending.Text, null));
      if (ending.Letter is { } letter)
      {
        entries.Add(("Письмо из будущего", letter, null));
      }
    }

    Show();
    if (entries.Count == 0)
    {
      _journalPage = -1;
      var empty = _history ? "Здесь останутся разговоры, которые я закончу."
        : "Запишу, если что-нибудь не будет выходить из головы.";
      _notebook.Present(_history, "Первая страница", empty, -1, 0);
      return;
    }

    _journalPage = _journalPage < 0 ? entries.Count - 1 : Math.Min(_journalPage, entries.Count - 1);
    var (title, text, entryMood) = entries[_journalPage];
    var mood = entryMood is { } value ? $" · {value}" : string.Empty;
    _notebook.Present(_history, Display(title + mood), _history ? text : Display(text), _journalPage, entries.Count);
  }

  private void ChangeJournalSection(bool history)
  {
    if (history == _history)
    {
      return;
    }
    _history = history;
    _journalPage = -1;
    RenderJournal();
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
      Text = DialogueVisible ? $"  {_buttons.Count + 1:00}     {label}" : $"  {label}",
      Alignment = HorizontalAlignment.Left,
      AutowrapMode = TextServer.AutowrapMode.WordSmart,
      CustomMinimumSize = new Vector2(0, _preferences.BigFont ? 52 : 42)
    };
    button.AddThemeFontOverride("font", MenuArtwork.Body);
    button.AddThemeFontSizeOverride("font_size", _preferences.BigFont ? 24 : 19);
    button.AddThemeColorOverride("font_color", Ink);
    button.AddThemeColorOverride("font_focus_color", new Color(1, 0.91f, 0.76f));
    button.AddThemeStyleboxOverride("normal", Surface(Colors.Transparent, Colors.Transparent));
    button.AddThemeStyleboxOverride("hover", Surface(new Color("e4bd8424"), Brass));
    button.AddThemeStyleboxOverride("pressed", Surface(new Color("e4bd8434"), Brass));
    button.AddThemeStyleboxOverride("disabled", Surface(Colors.Transparent, Colors.Transparent));
    button.AddThemeStyleboxOverride("focus", Surface(new Color("dfaf6816"), Brass));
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
    _shade.Hide();
    _notebook.Hide();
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
