namespace Horror.UI;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Framework;
using Horror.Game.Menu;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Menu;
using Horror.Logic.Narrative;
using Horror.UI.Menu;

public partial class MainMenu : Control
{
  private readonly MainMenuController _nav = new();
  private MainMenuRepo _repo = null!;
  private readonly FileSaveSlotReader _slots = new();
  private SettingsAutosave _autosave = null!;
  private MenuSoundBank _sound = null!;
  private MenuGameBridge _bridge = null!;
  private MenuStage _stage = null!;
  private Control _chrome = null!;
  private MenuCameraOverlay _camera = null!;
  private Button _cameraButton = null!, _fullscreen = null!;
  private MenuWindowMode _previousWindow = MenuWindowMode.Windowed;
  private float _cameraZoom = 1f;
  private SettingsPanel _settings = null!;
  private ShaderMaterial _post = null!;
  private MenuBackdrop _backdrop = null!;
  private Texture2D? _artwork;
  private Button _back = null!;
  private Tween? _entrance;
  private HomeMenuView _home = null!;
  private PanelContainer _loadPanel = null!, _creditsPanel = null!, _setupPanel = null!, _confirmPanel = null!, _toast = null!;



  private Button _afterwordButton = null!;
  private AfterwordDialog _afterwordDialog = null!;
  private NarrativeSession _narrative = null!;

  private SaveSlotList _slotList = null!;
  private Label _confirmText = null!, _toastText = null!, _perf = null!, _caption = null!;
  private Button _confirmYes = null!, _confirmNo = null!, _muteBtn = null!, _toastAction = null!;
  private NewStoryContent _newStory = null!;
  private MenuPanel _shownPanel = MenuPanel.Main;
  private bool _introActive;
  private double _t, _toastTimer, _captionTimer;
  private int _frame;
  private Vector2 _parallax;
  private DeletedSlot? _undo;
  private string _themeKey = "";

  private MenuSettings S => _repo.Settings;
  private float D(float seconds) => seconds / Mathf.Max(0.25f, S.UiSpeed);

  public override void _Ready()
  {
    SetAnchorsPreset(LayoutPreset.FullRect);
    MouseFilter = MouseFilterEnum.Ignore;
    SetProcessInput(true);
    _repo = Bootstrap.Instance.Services.Get<MainMenuRepo>();
    _narrative = Bootstrap.Instance.Services.Get<NarrativeSession>();
    _autosave = Bootstrap.Instance.Services.Get<SettingsAutosave>();
    _sound = new MenuSoundBank();
    _sound.Init(this);
    VisibilityChanged += SyncAudio;
    SyncAudio();
    if (Bootstrap.Instance.AutostartRequested)
    {
      _sound.SetActive(false);
    }
    _sound.SoundPlayed += OnSound;
    var services = Bootstrap.Instance.Services;
    _bridge = new MenuGameBridge(services.Get<IGameRepo>(), services.Get<IAppRepo>());
    _nav.SetContinueEnabled(_repo.ContinueAvailable);
    _nav.SetItems(MainMenuController.MainItemCount);
    _nav.FocusChanged += OnFocus;
    _nav.PanelChanged += OnPanel;
    _nav.ActionRequested += OnAction;
    _nav.SoundRequested += s => _sound.Play(s);
    _repo.Changed += UpdateSlotsUi;

    BuildBackground();
    BuildUi();
    RefreshSlots();
    VisibilityChanged += RefreshVisibility;
    ApplySettings();
    OnFocus(_repo.ContinueAvailable ? 0 : 1);
    RegisterConsole();

    if (S.PlayIntro && !Bootstrap.Instance.AutostartRequested)
    {
      _introActive = true;
      _stage.Hide();
      var intro = new BootIntro();
      intro.Setup(_sound, !S.IntroSeen, S.ReducedMotion);
      intro.Completed += OnIntroDone;
      CallDeferred(Node.MethodName.AddChild, intro);
    }
    else
    {
      PlayEntrance();
    }
  }

  private void OnIntroDone()
  {
    _introActive = false;
    _stage.Show();
    S.IntroSeen = true;
    _autosave.MarkDirty();
    PlayEntrance();
  }

  private void BuildBackground()
  {
    _backdrop = new MenuBackdrop();
    AddChild(_backdrop);
    _artwork = _backdrop.Artwork;
    _post = _backdrop.Post;
  }

  private void BuildUi()
  {
    _stage = new MenuStage();
    AddChild(_stage);

    _chrome = new Control { MouseFilter = MouseFilterEnum.Ignore, Size = MenuStage.DesignSize };
    _stage.AddChild(_chrome);

    _home = new HomeMenuView();
    _chrome.AddChild(_home);
    _home.FocusRequested += index => { if (!_introActive) { _nav.SetFocus(index); } };
    _home.ActivateRequested += index =>
    {
      if (_introActive)
      { return; }
      _nav.SetFocus(index);
      _nav.Activate();
    };

    _loadPanel = MenuPresentation.Panel(_chrome, "Загрузка", "Выберите запись, чтобы продолжить прохождение.", new Vector2(470, 160), new Vector2(733, 360));
    _slotList = new SaveSlotList();
    (_loadPanel.GetChild(0) as VBoxContainer)!.AddChild(_slotList);
    _slotList.LoadRequested += id => { _sound.Play("menu_select"); _autosave.Flush(); _bridge.Load(id); };
    _slotList.DeleteRequested += DeleteSlot;
    RebuildLoadRows();

    _settings = new SettingsPanel { Position = new Vector2(330, 104), CustomMinimumSize = new Vector2(873, 512), Visible = false };
    _chrome.AddChild(_settings);
    _settings.Setup(S, Bootstrap.Instance.Options, Bootstrap.Instance.InputBindings);
    _settings.Changed += () => _autosave.MarkDirty();
    _settings.Applied += ApplySettings;
    _settings.SoundRequested += s => _sound.Play(s);

    _setupPanel = MenuPresentation.Panel(_chrome, "Новая история", "Глава 01   /   Один вечер", new Vector2(470, 100), new Vector2(733, 520));
    _newStory = new NewStoryContent();
    (_setupPanel.GetChild(0) as VBoxContainer)!.AddChild(_newStory);
    _newStory.Setup(_narrative.MenuProfiles, S);
    _newStory.BackRequested += _nav.Back;
    _newStory.SettingsChanged += () => _autosave.MarkDirty();
    _newStory.LanguageChanged += Bootstrap.Instance.Options.SetSoftenLanguage;
    _newStory.HoverRequested += () => _sound.Play("menu_hover");
    _newStory.StartRequested += id =>
    {
      _narrative.SetNextProfile(id);
      StartNewGame();
    };

    _creditsPanel = MenuPresentation.Panel(_chrome, "Авторы", "", new Vector2(470, 160), new Vector2(733, 360));
    var rt = new RichTextLabel
    {
      BbcodeEnabled = true,
      SizeFlagsVertical = SizeFlags.ExpandFill,
      ScrollActive = true,
      Text = "[b]Horror[/b]\nПсихологический триллер от первого лица.\n\n[b]Технологии[/b]\nGodot Engine · .NET · Chickensoft\n\n[b]Лицензии сторонних компонентов[/b]\nGodot Engine — MIT · godotengine.org/license\nInter и Oswald — SIL Open Font License 1.1."
    };
    (_creditsPanel.GetChild(0) as VBoxContainer)!.AddChild(rt);

    _confirmPanel = new PanelContainer { Visible = false, Position = new Vector2(486, 236), CustomMinimumSize = new Vector2(616, 192) };
    var cv = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
    _confirmText = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(430, 60) };
    var ch = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
    _confirmYes = new Button { Text = "Подтвердить" };
    _confirmNo = new Button { Text = "Отмена" };
    _confirmYes.Pressed += () => { _nav.SetFocus(0); _nav.Activate(); };
    _confirmNo.Pressed += _nav.Back;
    _confirmYes.MouseEntered += () => _nav.SetFocus(0);
    _confirmNo.MouseEntered += () => _nav.SetFocus(1);
    ch.AddChild(_confirmYes);
    ch.AddChild(_confirmNo);
    cv.AddChild(_confirmText);
    cv.AddChild(ch);
    _confirmPanel.AddChild(cv);
    _chrome.AddChild(_confirmPanel);

    _toast = new PanelContainer { Visible = false, Position = new Vector2(470, 610), CustomMinimumSize = new Vector2(733, 54) };
    var sh = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
    _toastText = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    _toastText.AddThemeFontSizeOverride("font_size", 14);
    _toastAction = new Button { Text = "Отменить", Visible = false };
    _toastAction.Pressed += UndoDelete;
    sh.AddChild(_toastText);
    sh.AddChild(_toastAction);
    _toast.AddChild(sh);
    _chrome.AddChild(_toast);

    _muteBtn = MenuPresentation.Place(_chrome, MenuPresentation.Utility("Звук", MenuIcon.Audio), 1005, 38, 119, 38);
    _fullscreen = MenuPresentation.Place(_chrome, MenuPresentation.Utility("", MenuIcon.Expand), 1158, 38, 44, 38);
    _fullscreen.Pressed += ToggleFullscreen;
    _muteBtn.Pressed += ToggleMute;
    _back = MenuPresentation.Place(_chrome, MenuPresentation.Utility("Назад", MenuIcon.Collapse), 78, 573, 145, 41);
    _back.Pressed += _nav.Back;
    _back.Visible = false;
    MenuPresentation.Rule(_chrome, 78, 645, 1125);
    _cameraButton = MenuPresentation.Place(_chrome, MenuPresentation.Utility("Осмотреть двор", MenuIcon.Eye), 1007, 650, 196, 40);
    _cameraButton.Pressed += OpenCamera;
    _afterwordButton = MenuPresentation.Place(_chrome, MenuPresentation.Utility("Послесловие", MenuIcon.Eye), 1007, 594, 196, 40);
    _afterwordButton.Visible = StoryAfterwordStore.Read(out _, out _, out _);
    _afterwordButton.Pressed += OpenAfterword;
    _afterwordDialog = new AfterwordDialog();
    AddChild(_afterwordDialog);
    _afterwordDialog.Saved += OnAfterwordSaved;
    MenuPresentation.ControlsHint(_chrome);

    _camera = new MenuCameraOverlay { Visible = false };
    _stage.AddChild(_camera);
    _camera.ReturnRequested += CloseCamera;

    _perf = new Label { Position = new Vector2(927, 80), CustomMinimumSize = new Vector2(276, 22), HorizontalAlignment = HorizontalAlignment.Right, Visible = false };
    _perf.AddThemeFontSizeOverride("font_size", 13);
    _perf.AddThemeColorOverride("font_color", MenuTheme.Success);
    _chrome.AddChild(_perf);

    _caption = new Label { Position = new Vector2(78, 610), CustomMinimumSize = new Vector2(320, 20), Visible = false };
    _caption.AddThemeFontSizeOverride("font_size", 13);
    _caption.AddThemeColorOverride("font_color", MenuTheme.Info);
    _chrome.AddChild(_caption);

    UpdateMuteLabel();
    foreach (var p in new[] { _loadPanel, _creditsPanel, _setupPanel })
    {
      p.Visible = false;
    }
  }

  private void OpenAfterword() => _afterwordDialog.Open();

  private void OnAfterwordSaved(bool saved) => ShowToast(saved ? "Послесловие сохранено." : "Не удалось сохранить послесловие.");

  private void StartNewGame()
  {
    _sound.Play("menu_select");
    if (_repo.ContinueAvailable)
    {
      _nav.OpenNewGameConfirm();
    }
    else
    {
      LaunchNewGame();
    }
  }

  private void LaunchNewGame()
  {
    _autosave.Flush();
    _bridge.NewGame();
  }

  private void RebuildLoadRows() => _slotList.Display(_repo.Slots);

  private void RefreshSlots()
  {
    _repo.SetSlots([]);
    _ = _slots.RefreshAsync(slots =>
    {
      _repo.SetSlots(slots);
      RebuildLoadRows();
    });
  }

  private void DeleteSlot(string id)
  {
    var deleted = DeletedSlot.TryDelete(id);
    if (deleted == null)
    { _sound.Play("menu_error"); ShowToast("Не удалось удалить запись."); return; }
    _undo?.Dispose();
    _undo = deleted;
    RefreshSlots();
    ShowToast("Запись удалена.", true);
    _sound.Play("menu_back");
  }

  private void UndoDelete()
  {
    if (_undo is not { } u)
    {
      return;
    }

    if (!u.Restore())
    {
      ShowToast("Не удалось восстановить слот. Проверьте имя и свободное место.", true);
      return;
    }

    _undo?.Dispose();
    _undo = null;
    _toast.Visible = false;
    RefreshSlots();
    _sound.Play("menu_open");
    ShowToast("Запись восстановлена.");
  }

  private void ShowToast(string msg, bool withUndo = false)
  {
    _toastText.Text = msg;
    _toastAction.Visible = withUndo;
    _toast.Visible = true;
    _toastTimer = withUndo ? Mathf.Max(S.ToastSeconds, 5f) : S.ToastSeconds;
  }

  private void OnSound(string name)
  {
    if (!S.SoundCaptions)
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
      "menu_sting" => "♪ стингер",
      _ => "♪ " + name
    };
    _caption.Visible = true;
    _captionTimer = 1.2;
  }

  private void OnFocus(int index)
  {
    if (_shownPanel == MenuPanel.Main)
    {
      _home.SetFocus(index);
    }
    else if (_shownPanel is MenuPanel.QuitConfirm or MenuPanel.NewGameConfirm)
    {
      MenuPresentation.Select(_confirmYes, index == 0);
      MenuPresentation.Select(_confirmNo, index == 1);
    }
  }

  private void OnPanel(MenuPanel p)
  {
    var previous = _shownPanel;
    _shownPanel = p;
    if (p == MenuPanel.Main)
    {
      GetViewport().GuiReleaseFocus();
    }

    _loadPanel.Visible = p == MenuPanel.Load;
    _settings.Visible = p == MenuPanel.Settings;
    _creditsPanel.Visible = p == MenuPanel.Credits;
    _setupPanel.Visible = p == MenuPanel.NewGameSetup;
    var confirm = p is MenuPanel.QuitConfirm or MenuPanel.NewGameConfirm;
    _confirmPanel.Visible = confirm;
    if (p == MenuPanel.QuitConfirm)
    {
      _confirmText.Text = "Выйти из игры?";
    }

    if (p == MenuPanel.NewGameConfirm)
    {
      _confirmText.Text = "Начать историю заново? Автосохранение может быть заменено.";
    }

    _home.Visible = p == MenuPanel.Main;
    _cameraButton.Visible = p == MenuPanel.Main;
    _afterwordButton.Visible = p == MenuPanel.Main && StoryAfterwordStore.Read(out _, out _, out _);
    _back.Visible = p is not (MenuPanel.Main or MenuPanel.NewGameSetup) && !confirm;
    _post.SetShaderParameter("dim", p == MenuPanel.Main ? 0f : 0.31f);
    if (p == MenuPanel.Load)
    {
      RebuildLoadRows();
    }

    if (p == MenuPanel.NewGameSetup)
    {
      _newStory.SyncSetupControls(Bootstrap.Instance.Options.SoftenLanguage.Value);
      if (previous == MenuPanel.NewGameConfirm)
      {
        _newStory.FocusProfile();
      }
      else
      {
        _newStory.ShowWelcome();
      }
    }

    if (p == MenuPanel.Settings)
    {
      _settings.Refresh();
      _settings.FocusCategory();
    }
  }

  private void OnAction(MenuAction a)
  {
    switch (a)
    {
      case MenuAction.Continue:
        _autosave.Flush();
        _bridge.Continue(_slots.LatestSlotId);
        break;
      case MenuAction.NewGame:
        _nav.OpenNewGameSetup();
        break;
      case MenuAction.ConfirmNewGame:
        LaunchNewGame();
        break;
      case MenuAction.ConfirmQuit:
        _autosave.Flush();
        _bridge.Quit();
        break;
      case MenuAction.Back:
        _nav.Back();
        break;
    }
  }

  private void UpdateSlotsUi()
  {
    _post.SetShaderParameter("late_evening", _repo.ContinueAvailable);
    _nav.SetContinueEnabled(_repo.ContinueAvailable);
    _home.SetSlots(_repo.Slots, _repo.ContinueAvailable);
  }

  private void ApplySettings()
  {
    S.Clamp();
    if (S.ReducedMotion)
    {
      _entrance?.Kill();
      _stage.Modulate = Colors.White;
    }

    var key = $"{S.Atmosphere.Palette}|{S.UiScale:0.00}|{S.BigFont}|{S.HighContrast}|{S.PanelOpacity:0.00}";
    if (key != _themeKey)
    {
      _themeKey = key;
      MenuTheme.SetPalette(S.Atmosphere.Palette, S.HighContrast);
      _stage.Theme = MenuTheme.Build(S.UiScale, S.BigFont, S.PanelOpacity);
      OnFocus(_nav.Focus);
    }
    _sound.UiSoundsEnabled = S.UiSounds;
    MenuSettingsApplier.Apply(S, GetViewport());
    var a = S.Atmosphere;
    _post.SetShaderParameter("grain", a.Grain);
    _post.SetShaderParameter("vignette", a.Vignette);
    _post.SetShaderParameter("ca", a.Aberration);
    _post.SetShaderParameter("exposure", a.Exposure);
    _post.SetShaderParameter("motion", S.ReducedMotion ? 0.0 : 1.0);
    var tint = Colors.White.Lerp(MenuTheme.Dominant, 0.15f);
    _post.SetShaderParameter("tint", new Vector3(tint.R, tint.G, tint.B));
    _perf.Visible = S.ShowFps;
    if (!S.SoundCaptions)
    {
      _caption.Visible = false;
    }

    UpdateMuteLabel();
  }

  private void ToggleMute()
  {
    S.Muted = !S.Muted;
    ApplySettings();
    _settings.Refresh();
    _autosave.MarkDirty();
  }

  private void UpdateMuteLabel()
  {
    _muteBtn.Text = S.Muted ? "Звук выкл." : "Звук вкл.";
    _muteBtn.Icon = MenuArtwork.Icon(S.Muted ? MenuIcon.Mute : MenuIcon.Audio);
    var fullscreen = S.Window == MenuWindowMode.Fullscreen;
    _fullscreen.Icon = MenuArtwork.Icon(fullscreen ? MenuIcon.Collapse : MenuIcon.Expand);
    _fullscreen.TooltipText = fullscreen ? "Выйти из полноэкранного режима" : "На весь экран";
  }

  private void ToggleFullscreen()
  {
    if (S.Window == MenuWindowMode.Fullscreen)
    {
      S.Window = _previousWindow;
    }
    else
    {
      _previousWindow = S.Window;
      S.Window = MenuWindowMode.Fullscreen;
    }

    ApplySettings();
    _settings.Refresh();
    _autosave.MarkDirty();
  }

  private void OpenCamera()
  {
    if (_introActive || _shownPanel != MenuPanel.Main || _artwork == null)
    {
      return;
    }

    _chrome.Visible = false;
    _camera.Open();
    _post.SetShaderParameter("camera_feed", true);
    _sound.Play("menu_open");
  }

  private void CloseCamera()
  {
    if (!_camera.Visible)
    {
      return;
    }

    _camera.Visible = false;
    _chrome.Visible = true;
    _post.SetShaderParameter("camera_feed", false);
    _cameraButton.GrabFocus();
    _sound.Play("menu_back");
  }

  public override void _Input(InputEvent @event)
  {
    if (_settings is { } settings && settings.IsVisibleInTree() && settings.HandleBindingInput(@event))
    { GetViewport().SetInputAsHandled(); return; }

    var cameraShortcut = @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.C };
    if (_camera is { Visible: true } && IsVisibleInTree() && (@event.IsActionPressed("ui_cancel") || cameraShortcut))
    {
      CloseCamera();
      GetViewport().SetInputAsHandled();
    }
  }

  private void PlayEntrance()
  {
    _entrance?.Kill();
    _stage.Modulate = Colors.White;
    if (S.ReducedMotion)
    {
      return;
    }

    _stage.Modulate = Colors.Transparent;
    _entrance = CreateTween();
    _entrance.TweenProperty(_stage, "modulate", Colors.White, D(0.38f))
      .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
  }

  public override void _UnhandledInput(InputEvent @event)
  {
    if (_introActive || !Visible || _camera.Visible)
    {
      return;
    }

    if (_shownPanel == MenuPanel.Main && @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.C })
    {
      OpenCamera();
      GetViewport().SetInputAsHandled();
      return;
    }

    if (@event.IsActionPressed("ui_down") || @event.IsActionPressed("ui_right"))
    { _nav.Navigate(1); GetViewport().SetInputAsHandled(); }
    else if (@event.IsActionPressed("ui_up") || @event.IsActionPressed("ui_left"))
    { _nav.Navigate(-1); GetViewport().SetInputAsHandled(); }
    else if (@event.IsActionPressed("ui_accept"))
    { _nav.Activate(); GetViewport().SetInputAsHandled(); }
    else if (@event.IsActionPressed("ui_cancel"))
    { _nav.Back(); GetViewport().SetInputAsHandled(); }
  }

  public override void _Notification(int what)
  {
    if (what == NotificationApplicationFocusOut)
    {
      MenuSettingsApplier.SetFocused(false);
    }
    else if (what == NotificationApplicationFocusIn)
    {
      MenuSettingsApplier.SetFocused(true);
    }
  }

  public override void _Process(double delta)
  {
    if (!IsVisibleInTree())
    {
      return;
    }

    _t += delta;
    _frame++;
    var zoom = _camera.Visible ? _camera.Magnification : 1f;
    _cameraZoom = S.ReducedMotion ? zoom : Mathf.Lerp(_cameraZoom, zoom, 1f - Mathf.Exp(-(float)delta * 5f));
    _autosave.Tick(delta);
    var size = GetViewportRect().Size;
    if (!S.ReducedMotion && S.Drift && size.X > 1f && size.Y > 1f)
    {
      var mouse = GetViewport().GetMousePosition();
      var target = (mouse / size * 2f) - Vector2.One;
      _parallax = _parallax.Lerp(target.Clamp(-Vector2.One, Vector2.One), 1f - Mathf.Exp(-(float)delta * 3f));
    }
    else
    {
      _parallax = Vector2.Zero;
    }

    if (_frame % 2 == 0)
    {
      var offset = new Vector2(_parallax.X, S.InvertParallaxY ? -_parallax.Y : _parallax.Y);
      _post.SetShaderParameter("time", (float)_t);
      _post.SetShaderParameter("cursor", offset * (S.Atmosphere.Parallax * 0.5f));
      _post.SetShaderParameter("camera_zoom", _cameraZoom);
    }

    if (S.ShowFps && _frame % 15 == 0)
    {
      _perf.Text = $"{Performance.GetMonitor(Performance.Monitor.TimeFps):0} FPS · {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0:0.0} мс · {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame):0} вызовов";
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
      { _toast.Visible = false; _undo?.Dispose(); _undo = null; _toastAction.Visible = false; }
    }
  }

  private void RegisterConsole()
  {
    if (Bootstrap.Instance.Services.TryGet<GameConsole>(out var console) && console != null)
    {
      console.RegisterCommand("menu", _ => { _autosave.Flush(); Bootstrap.Instance.Scenes.ChangeScene(ProjectSettings.GetSetting("application/run/main_scene").AsString()); }, "menu — вернуться в главное меню");
    }
  }

  private void RefreshVisibility()
  {
    if (IsVisibleInTree())
    {
      _afterwordButton.Visible = _shownPanel == MenuPanel.Main && StoryAfterwordStore.Read(out _, out _, out _);
      RefreshSlots();
      _newStory.SyncSetupControls(Bootstrap.Instance.Options.SoftenLanguage.Value);
      _settings.Refresh();
      ApplySettings();
    }
  }

  private void SyncAudio() => _sound.SetActive(IsVisibleInTree());

  public override void _ExitTree()
  {
    Bootstrap.Instance.Console.UnregisterCommand("menu");
    VisibilityChanged -= RefreshVisibility;
    VisibilityChanged -= SyncAudio;
    _camera.ReturnRequested -= CloseCamera;
    _repo.Changed -= UpdateSlotsUi;
    _entrance?.Kill();
    _autosave?.Flush();
    MenuSettingsApplier.SetDuck(1f);
    _sound?.Dispose();
    _slots.Dispose();
    _undo?.Dispose();
    base._ExitTree();
  }
}
