namespace Horror.UI;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Framework;
using Horror.Game.Menu;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Menu;
using Horror.UI.Menu;

public partial class PauseMenu : CanvasLayer
{
  private readonly PauseController _nav = new();
  private readonly FileSaveSlotReader _slots = new();
  private MenuSettings _s = null!;
  private SettingsAutosave _autosave = null!;
  private MenuSoundBank _sound = null!;
  private PauseBridge _bridge = null!;
  private MenuStage _stage = null!;
  private SettingsPanel _settings = null!;
  private ShaderMaterial _post = null!;
  private VBoxContainer _list = null!;
  private readonly List<Button> _buttons = new();
  private PanelContainer _loadPanel = null!, _confirm = null!, _toast = null!;
  private VBoxContainer _loadRows = null!;
  private Label _confirmText = null!, _toastText = null!, _caption = null!;
  private Button _yes = null!, _no = null!, _mute = null!;
  private readonly List<Control> _focusables = new();
  private PausePanel _shown = PausePanel.Main;
  private bool _open;
  private double _t, _toastTimer, _captionTimer;
  private int _frame;
  private string _themeKey = "";

  private float D(float seconds) => seconds / Mathf.Max(0.25f, _s.UiSpeed);

  public override void _Ready()
  {
    Layer = 50;
    ProcessMode = ProcessModeEnum.Always;
    Visible = false;
    _s = Bootstrap.Instance.Services.Get<MainMenuRepo>().Settings;
    _autosave = Bootstrap.Instance.Services.Get<SettingsAutosave>();
    _sound = new MenuSoundBank();
    _sound.Init(this, false);
    _sound.SoundPlayed += OnSound;
    var services = Bootstrap.Instance.Services;
    _bridge = new PauseBridge(services.Get<IGameRepo>(), services.Get<IAppRepo>());
    _nav.FocusChanged += OnFocus;
    _nav.PanelChanged += OnPanel;
    _nav.ActionRequested += OnAction;
    _nav.SoundRequested += s => _sound.Play(s);
    Build();
    ApplySettings();
  }

  private void Build()
  {
    var dim = new ColorRect { MouseFilter = Control.MouseFilterEnum.Stop };
    dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
    _post = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(MenuTheme.PostShaderUid) };
    dim.Material = _post;
    AddChild(dim);

    _stage = new MenuStage();
    AddChild(_stage);

    var title = new Label { Text = "ПАУЗА", Position = new Vector2(64, 40) };
    title.AddThemeFontSizeOverride("font_size", 64);
    title.AddThemeColorOverride("font_color", MenuTheme.Warn);
    _stage.AddChild(title);

    _list = new VBoxContainer { Position = new Vector2(64, 170) };
    _stage.AddChild(_list);
    string[] labels = { "Продолжить", "Быстрое сохранение", "Загрузить", "Настройки", "В главное меню", "Выйти из игры" };
    for (var i = 0; i < labels.Length; i++)
    {
      var b = new Button { Text = labels[i], Alignment = HorizontalAlignment.Left, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(320, 42) };
      var idx = i;
      b.MouseEntered += () => _nav.SetFocus(idx);
      b.Pressed += () => { _nav.SetFocus(idx); _nav.Activate(); };
      _list.AddChild(b);
      _buttons.Add(b);
    }

    _loadPanel = Panel("Загрузка", new Vector2(470, 150), new Vector2(410, 330));
    var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(360, 260), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    _loadRows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    scroll.AddChild(_loadRows);
    (_loadPanel.GetChild(0) as VBoxContainer)!.AddChild(scroll);

    _settings = new SettingsPanel { Position = new Vector2(430, 150), CustomMinimumSize = new Vector2(786, 350), Visible = false };
    _stage.AddChild(_settings);
    _settings.Setup(_s);
    _settings.Changed += () => _autosave.MarkDirty();
    _settings.Applied += ApplySettings;
    _settings.SoundRequested += s => _sound.Play(s);

    _confirm = new PanelContainer { Visible = false, Position = new Vector2(400, 230), CustomMinimumSize = new Vector2(480, 180) };
    var cv = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
    _confirmText = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(430, 60) };
    var ch = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
    _yes = new Button { Text = "Подтвердить" };
    _no = new Button { Text = "Отмена" };
    _yes.Pressed += () => _nav.Activate();
    _no.Pressed += () => _nav.Back();
    _yes.MouseEntered += () => _nav.SetFocus(0);
    _no.MouseEntered += () => _nav.SetFocus(1);
    ch.AddChild(_yes);
    ch.AddChild(_no);
    cv.AddChild(_confirmText);
    cv.AddChild(ch);
    _confirm.AddChild(cv);
    _stage.AddChild(_confirm);

    _toast = new PanelContainer { Visible = false, Position = new Vector2(400, 560), CustomMinimumSize = new Vector2(480, 48) };
    _toastText = new Label { HorizontalAlignment = HorizontalAlignment.Center };
    _toast.AddChild(_toastText);
    _stage.AddChild(_toast);

    _caption = new Label { Position = new Vector2(64, 560), CustomMinimumSize = new Vector2(320, 20), Visible = false };
    _caption.AddThemeFontSizeOverride("font_size", 13);
    _caption.AddThemeColorOverride("font_color", MenuTheme.Info);
    _stage.AddChild(_caption);

    _mute = new Button { FocusMode = Control.FocusModeEnum.None, Position = new Vector2(1096, 24), CustomMinimumSize = new Vector2(120, 38) };
    _mute.Pressed += ToggleMute;
    _stage.AddChild(_mute);

    foreach (var p in new[] { _loadPanel })
    {
      p.Visible = false;
    }
  }

  private PanelContainer Panel(string title, Vector2 pos, Vector2 size)
  {
    var p = new PanelContainer { Position = pos, CustomMinimumSize = size };
    var v = new VBoxContainer();
    var h = new Label { Text = title };
    h.AddThemeFontSizeOverride("font_size", 26);
    h.AddThemeColorOverride("font_color", MenuTheme.Warn);
    v.AddChild(h);
    p.AddChild(v);
    _stage.AddChild(p);
    return p;
  }

  private void ApplySettings()
  {
    _s.Clamp();
    var key = $"{_s.Atmosphere.Palette}|{_s.UiScale:0.00}|{_s.BigFont}|{_s.HighContrast}|{_s.PanelOpacity:0.00}";
    if (key != _themeKey)
    {
      _themeKey = key;
      MenuTheme.SetPalette(_s.Atmosphere.Palette, _s.HighContrast);
      _stage.Theme = MenuTheme.Build(_s.UiScale, _s.BigFont, _s.PanelOpacity);
    }
    _sound.UiSoundsEnabled = _s.UiSounds;
    MenuSettingsApplier.SetDuck(_open ? _s.PauseDuck : 1f);
    MenuSettingsApplier.Apply(_s, GetViewport());
    var a = _s.Atmosphere;
    _post.SetShaderParameter("grain", a.Grain);
    _post.SetShaderParameter("vignette", a.Vignette);
    _post.SetShaderParameter("ca", a.Aberration);
    _post.SetShaderParameter("exposure", a.Exposure);
    _post.SetShaderParameter("dim", 0.55);
    _post.SetShaderParameter("motion", _s.ReducedMotion ? 0.0 : 1.0);
    var tint = Colors.White.Lerp(MenuTheme.Dominant, 0.15f);
    _post.SetShaderParameter("tint", new Vector3(tint.R, tint.G, tint.B));
    if (!_s.SoundCaptions)
    {
      _caption.Visible = false;
    }

    UpdateMute();
  }

  private void OnSound(string name)
  {
    if (!_s.SoundCaptions)
    {
      return;
    }

    _caption.Text = name switch
    {
      "menu_hover" => "♪ щелчок",
      "menu_select" => "♪ выбор",
      "menu_back" => "♪ назад",
      "menu_open" => "♪ открытие",
      "menu_error" => "♪ ошибка",
      _ => "♪ " + name
    };
    _caption.Visible = true;
    _captionTimer = 1.2;
  }

  private void RebuildLoad()
  {
    var children = _loadRows.GetChildren();
    using var childrenStorage = (Godot.Collections.Array)children;
    foreach (var c in children)
    {
      c.QueueFree();
    }

    _ = _slots.RefreshAsync(BuildSlots);
  }

  private void BuildSlots(System.Collections.Generic.IReadOnlyList<Horror.Logic.Menu.SaveSlotInfo> slots)
  {
    if (slots.Count == 0)
    { _loadRows.AddChild(new Label { Text = "Сохранений пока нет." }); return; }
    foreach (var s in slots)
    {
      var b = new Button { Text = $"{s.SlotId} · {s.LevelId} · {DateTimeOffset.FromUnixTimeSeconds(s.SavedAtUnix):dd.MM HH:mm}", Alignment = HorizontalAlignment.Left, Disabled = !s.IsValid };
      var id = s.SlotId;
      b.Pressed += () => { _sound.Play("menu_select"); _autosave.Flush(); _bridge.Load(id); };
      _loadRows.AddChild(b);
    }
  }

  private void OnFocus(int i)
  {
    _focusables.Clear();
    if (_shown == PausePanel.Main)
    {
      _focusables.AddRange(_buttons);
    }
    else if (_shown is PausePanel.ConfirmMenu or PausePanel.ConfirmQuit)
    { _focusables.Add(_yes); _focusables.Add(_no); }
    for (var k = 0; k < _focusables.Count; k++)
    {
      var b = _focusables[k];
      b.PivotOffset = b.Size / 2f;
      var on = k == i;
      b.AddThemeColorOverride("font_color", on ? MenuTheme.Accent : MenuTheme.Text);
      var tw = CreateTween();
      tw.SetPauseMode(Tween.TweenPauseMode.Process);
      tw.TweenProperty(b, "scale", on ? Vector2.One * 1.02f : Vector2.One, D(0.12f));
    }
  }

  private void OnPanel(PausePanel p)
  {
    _shown = p;
    _loadPanel.Visible = p == PausePanel.Load;
    _settings.Visible = p == PausePanel.Settings;
    var confirm = p is PausePanel.ConfirmMenu or PausePanel.ConfirmQuit;
    _confirm.Visible = confirm;
    if (p == PausePanel.ConfirmMenu)
    {
      _confirmText.Text = "Выйти в главное меню? Несохранённый прогресс будет потерян.";
    }

    if (p == PausePanel.ConfirmQuit)
    {
      _confirmText.Text = "Выйти из игры?";
    }

    _list.Visible = p == PausePanel.Main;
    if (p == PausePanel.Load)
    {
      RebuildLoad();
    }

    if (p == PausePanel.Settings)
    {
      _settings.Refresh();
    }
  }

  private void OnAction(PauseAction a)
  {
    switch (a)
    {
      case PauseAction.Resume:
        _bridge.Resume();
        break;
      case PauseAction.Save:
        if (!Bootstrap.Instance.Services.Get<Horror.Logic.Session.RunRules>().CanSave)
        {
          Toast("Лимит сохранений исчерпан.");
          break;
        }

        _bridge.QuickSave();
        Toast("Быстрое сохранение создано в памяти.");
        break;
      case PauseAction.ConfirmMenu:
        _autosave.Flush();
        _bridge.QuitToMenu();
        break;
      case PauseAction.ConfirmQuit:
        _autosave.Flush();
        _bridge.QuitGame();
        break;

    }
  }

  private void Toast(string msg)
  {
    _toastText.Text = msg;
    _toast.Visible = true;
    _toastTimer = _s.ToastSeconds;
  }

  private void ToggleMute()
  {
    _s.Muted = !_s.Muted;
    ApplySettings();
    _settings.Refresh();
    _autosave.MarkDirty();
  }

  private void UpdateMute() => _mute?.Text = _s.Muted ? "Звук: выкл" : "Звук: вкл";

  public void Open()
  {
    if (_open)
    {
      return;
    }

    _open = true;
    Visible = true;
    _themeKey = "";
    ApplySettings();
    _settings.Refresh();
    _nav.Reset();
    _sound.Play("menu_open");
    _stage.Modulate = new Color(1, 1, 1, 0);
    _list.Position = new Vector2(40, 170);
    var tw = CreateTween();
    tw.SetPauseMode(Tween.TweenPauseMode.Process);
    tw.SetParallel(true);
    tw.TweenProperty(_stage, "modulate", Colors.White, D(0.22f));
    tw.TweenProperty(_list, "position", new Vector2(64, 170), D(0.28f)).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    OnFocus(0);
  }

  public void Close()
  {
    if (!_open)
    {
      return;
    }

    _open = false;
    _autosave.Flush();
    MenuSettingsApplier.SetDuck(1f);
    Visible = false;
    _sound.Play("menu_back");
  }

  public override void _Input(InputEvent @event)
  {
    var cancel = @event.IsActionPressed("ui_cancel") || (InputMap.HasAction("pause") && @event.IsActionPressed("pause"));
    if (!_open || !cancel)
    {
      return;
    }

    if (_shown == PausePanel.Main)
    {
      _bridge.Resume();
    }
    else
    {
      _nav.Back();
    }

    GetViewport().SetInputAsHandled();
  }

  public override void _Notification(int what)
  {
    if (what == NotificationApplicationFocusOut)
    {
      MenuSettingsApplier.SetFocused(false);
      if (_s is { AutoPauseOnFocusLoss: true } && !_open)
      {
        _bridge.Pause();
      }
    }
    else if (what == NotificationApplicationFocusIn)
    {
      MenuSettingsApplier.SetFocused(true);
    }
  }

  public override void _Process(double delta)
  {
    _autosave.Tick(delta);
    if (!_open)
    {
      return;
    }

    _t += delta;
    _frame++;
    if (_frame % 2 == 0)
    {
      _post.SetShaderParameter("time", (float)_t);
    }

    if (_caption.Visible)
    {
      _captionTimer -= delta;
      if (_captionTimer <= 0)
      {
        _caption.Visible = false;
      }
    }
    if (_toast.Visible)
    {
      _toastTimer -= delta;
      if (_toastTimer <= 0)
      {
        _toast.Visible = false;
      }
    }
  }

  public override void _ExitTree()
  {
    _autosave?.Flush();
    MenuSettingsApplier.SetDuck(1f);
    _sound?.Dispose();
    _slots.Dispose();
    base._ExitTree();
  }
}
