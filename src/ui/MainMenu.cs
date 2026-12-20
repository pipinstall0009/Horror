namespace Horror.UI;

using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
using Horror.Framework;
using Horror.Game.Menu;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Menu;
using Horror.UI.Menu;

public partial class MainMenu : Control
{
  private static readonly JsonSerializerOptions ExportOptions = new() { WriteIndented = true };
  private readonly MainMenuController _nav = new();
  private MainMenuRepo _repo = null!;
  private readonly FileSaveSlotReader _slots = new();
  private SettingsAutosave _autosave = null!;
  private MenuSoundBank _sound = null!;
  private MenuDiorama _diorama = null!;
  private MenuGameBridge _bridge = null!;
  private MenuStage _stage = null!;
  private AtmosphereDirector _director = null!;
  private SettingsPanel _settings = null!;
  private SubViewport _vp = null!;
  private ShaderMaterial _post = null!;
  private HBoxContainer _title = null!;
  private VBoxContainer _mainList = null!;
  private readonly List<Button> _mainButtons = new();
  private PanelContainer _loadPanel = null!, _creditsPanel = null!, _setupPanel = null!, _confirmPanel = null!, _toast = null!;
  private VBoxContainer _loadRows = null!;
  private Label _confirmText = null!, _toastText = null!, _setupDesc = null!, _setupStats = null!, _perf = null!, _caption = null!;
  private Button _confirmYes = null!, _confirmNo = null!, _muteBtn = null!, _toastAction = null!;
  private OptionButton _difficulty = null!;
  private LineEdit _seedEdit = null!;
  private readonly List<Control> _focusables = new();
  private MenuPanel _shownPanel = MenuPanel.Main;
  private bool _introActive;
  private double _t, _toastTimer, _captionTimer;
  private int _frame;
  private Vector2 _parallaxTarget, _parallax;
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
    RefreshSlots();
    _nav.SetContinueEnabled(_repo.ContinueAvailable);
    _nav.SetItems(MainMenuController.MainItemCount);
    _nav.FocusChanged += OnFocus;
    _nav.PanelChanged += OnPanel;
    _nav.ActionRequested += OnAction;
    _nav.SoundRequested += s => _sound.Play(s);
    _repo.Changed += () => { _nav.SetContinueEnabled(_repo.ContinueAvailable); RefreshMainDisabled(); };

    BuildBackground();
    BuildUi();
    VisibilityChanged += RefreshVisibility;
    ApplySettings();
    OnFocus(_repo.ContinueAvailable ? 0 : 1);
    RegisterConsole();

    if (S.PlayIntro && !Bootstrap.Instance.AutostartRequested)
    {
      _introActive = true;
      var intro = new BootIntro();
      intro.Setup(_sound, !S.IntroSeen);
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
    S.IntroSeen = true;
    _autosave.MarkDirty();
    PlayEntrance();
  }

  private void BuildBackground()
  {
    var container = new SubViewportContainer { Stretch = false, MouseFilter = MouseFilterEnum.Ignore };
    container.SetAnchorsPreset(LayoutPreset.FullRect);
    AddChild(container);
    _vp = new SubViewport { Size = new Vector2I(1280, 720), Msaa3D = Viewport.Msaa.Msaa2X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
    container.AddChild(_vp);
    _diorama = new MenuDiorama();
    _diorama.Build(_vp);

    var post = new ColorRect { MouseFilter = MouseFilterEnum.Ignore };
    post.SetAnchorsPreset(LayoutPreset.FullRect);
    var shader = ResourceLoader.Load<Shader>(MenuTheme.PostShaderUid);
    _post = new ShaderMaterial();
    if (shader != null)
    {
      _post.Shader = shader;
    }

    post.Material = _post;
    AddChild(post);
  }

  private void BuildUi()
  {
    _stage = new MenuStage();
    AddChild(_stage);

    _title = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(64, 40) };
    _title.AddThemeConstantOverride("separation", 6);
    _stage.AddChild(_title);
    foreach (var c in "HORROR")
    {
      var l = new Label { Text = c.ToString() };
      l.AddThemeFontSizeOverride("font_size", 84);
      l.AddThemeColorOverride("font_color", MenuTheme.Text);
      _title.AddChild(l);
    }
    var tag = new Label { Text = "Тишина здесь громче крика.", Position = new Vector2(68, 146) };
    tag.AddThemeColorOverride("font_color", MenuTheme.TextDim);
    _stage.AddChild(tag);

    _mainList = new VBoxContainer { Position = new Vector2(64, 200), MouseFilter = MouseFilterEnum.Pass };
    _stage.AddChild(_mainList);
    string[] labels = { "Продолжить", "Новая игра", "Загрузить", "Настройки", "Авторы", "Выход" };
    for (var i = 0; i < labels.Length; i++)
    {
      var b = new Button { Text = labels[i], Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(280, 38) };
      var idx = i;
      b.MouseEntered += () => { if (!_introActive) { _nav.SetFocus(idx); } };
      b.Pressed += () => { if (_introActive) { return; } _nav.SetFocus(idx); _nav.Activate(); };
      _mainList.AddChild(b);
      _mainButtons.Add(b);
    }

    _loadPanel = MakePanel("Загрузка", new Vector2(430, 150), new Vector2(390, 286));
    var loadScroll = new ScrollContainer { CustomMinimumSize = new Vector2(340, 210), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    _loadRows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    loadScroll.AddChild(_loadRows);
    (_loadPanel.GetChild(0) as VBoxContainer)!.AddChild(loadScroll);
    RebuildLoadRows();

    _settings = new SettingsPanel { Position = new Vector2(400, 150), CustomMinimumSize = new Vector2(816, 280), Visible = false };
    _stage.AddChild(_settings);
    _settings.Setup(S);
    _settings.Changed += () => _autosave.MarkDirty();
    _settings.Applied += ApplySettings;
    _settings.SoundRequested += s => _sound.Play(s);

    _setupPanel = MakePanel("Новая игра", new Vector2(430, 150), new Vector2(390, 286));
    var setupScroll = new ScrollContainer { CustomMinimumSize = new Vector2(340, 210), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    var setupBox = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    setupScroll.AddChild(setupBox);
    (_setupPanel.GetChild(0) as VBoxContainer)!.AddChild(setupScroll);
    BuildSetup(setupBox);

    _creditsPanel = MakePanel("Авторы", new Vector2(430, 150), new Vector2(390, 286));
    var rt = new RichTextLabel
    {
      BbcodeEnabled = true,
      CustomMinimumSize = new Vector2(340, 210),
      ScrollActive = true,
      Text = "[b]HORROR[/b]\nFirst-person horror на Godot 4.8 + C# / .NET 10.\n\n[i]Архитектура[/i]\nYolk / LogicBlocks — Chickensoft\nЧистый слой Horror.Logic без зависимостей от движка\n\n[i]Системы[/i]\nEventBus · атомарные сохранения · data-driven контент\nВосприятие врагов с бюджетом лучей\n\n[i]Меню[/i]\n30 живых настроек, атмосферный режиссер,\nплёночный пост-эффект, процедурный звук."
    };
    (_creditsPanel.GetChild(0) as VBoxContainer)!.AddChild(rt);

    _confirmPanel = new PanelContainer { Visible = false, Position = new Vector2(400, 210), CustomMinimumSize = new Vector2(480, 180) };
    var cv = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
    _confirmText = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(430, 60) };
    var ch = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
    _confirmYes = new Button { Text = "Подтвердить" };
    _confirmNo = new Button { Text = "Отмена" };
    _confirmYes.Pressed += () => _nav.Activate();
    _confirmNo.Pressed += () => _nav.Back();
    _confirmYes.MouseEntered += () => _nav.SetFocus(0);
    _confirmNo.MouseEntered += () => _nav.SetFocus(1);
    ch.AddChild(_confirmYes);
    ch.AddChild(_confirmNo);
    cv.AddChild(_confirmText);
    cv.AddChild(ch);
    _confirmPanel.AddChild(cv);
    _stage.AddChild(_confirmPanel);

    _toast = new PanelContainer { Visible = false, Position = new Vector2(400, 444), CustomMinimumSize = new Vector2(480, 62) };
    var sh = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
    _toastText = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    _toastText.AddThemeFontSizeOverride("font_size", 14);
    _toastAction = new Button { Text = "Отменить", Visible = false };
    _toastAction.Pressed += UndoDelete;
    sh.AddChild(_toastText);
    sh.AddChild(_toastAction);
    _toast.AddChild(sh);
    _stage.AddChild(_toast);

    _director = new AtmosphereDirector { Position = new Vector2(64, 518) };
    _stage.AddChild(_director);
    _director.Setup(S);
    _director.Changed += () => _autosave.MarkDirty();
    _director.Applied += ApplySettings;
    _director.SoundRequested += s => _sound.Play(s);
    _director.ExportFrameRequested += ExportFrame;
    _director.ExportPresetRequested += ExportPreset;

    _muteBtn = new Button { FocusMode = FocusModeEnum.None, Position = new Vector2(1096, 24), CustomMinimumSize = new Vector2(120, 38) };
    _muteBtn.Pressed += ToggleMute;
    _stage.AddChild(_muteBtn);

    _perf = new Label { Position = new Vector2(940, 70), CustomMinimumSize = new Vector2(276, 22), HorizontalAlignment = HorizontalAlignment.Right, Visible = false };
    _perf.AddThemeFontSizeOverride("font_size", 13);
    _perf.AddThemeColorOverride("font_color", MenuTheme.Success);
    _stage.AddChild(_perf);

    _caption = new Label { Position = new Vector2(64, 488), CustomMinimumSize = new Vector2(320, 20), Visible = false };
    _caption.AddThemeFontSizeOverride("font_size", 13);
    _caption.AddThemeColorOverride("font_color", MenuTheme.Info);
    _stage.AddChild(_caption);

    var ver = new Label { Text = "v0.1 · Godot 4.8 / .NET 10", Position = new Vector2(64, 462) };
    ver.AddThemeFontSizeOverride("font_size", 13);
    ver.AddThemeColorOverride("font_color", MenuTheme.TextDim);
    _stage.AddChild(ver);

    UpdateMuteLabel();
    foreach (var p in new[] { _loadPanel, _creditsPanel, _setupPanel })
    {
      p.Visible = false;
    }
  }

  private PanelContainer MakePanel(string title, Vector2 pos, Vector2 size)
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

  private void BuildSetup(VBoxContainer v)
  {
    var dh = new HBoxContainer();
    dh.AddChild(new Label { Text = "Сложность", CustomMinimumSize = new Vector2(120, 0) });
    _difficulty = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    _difficulty.AddItem("История");
    _difficulty.AddItem("Обычный");
    _difficulty.AddItem("Кошмар");
    _difficulty.Selected = (int)S.NewGame.Difficulty;
    _difficulty.ItemSelected += i => { S.NewGame.Difficulty = (Difficulty)i; UpdateSetupPreview(); _settings.Refresh(); _autosave.MarkDirty(); };
    _difficulty.MouseEntered += () => _sound.Play("menu_hover");
    dh.AddChild(_difficulty);
    v.AddChild(dh);

    _setupDesc = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(340, 44) };
    _setupDesc.AddThemeColorOverride("font_color", MenuTheme.TextDim);
    v.AddChild(_setupDesc);
    _setupStats = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(340, 64) };
    _setupStats.AddThemeFontSizeOverride("font_size", 14);
    v.AddChild(_setupStats);

    var sh = new HBoxContainer();
    sh.AddChild(new Label { Text = "Seed", CustomMinimumSize = new Vector2(120, 0) });
    _seedEdit = new LineEdit { Text = S.NewGame.Seed == 0 ? "" : S.NewGame.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture), PlaceholderText = "случайный", SizeFlagsHorizontal = SizeFlags.ExpandFill };
    _seedEdit.TextChanged += t => { S.NewGame.Seed = uint.TryParse(t, out var v2) ? v2 : 0u; _autosave.MarkDirty(); };
    sh.AddChild(_seedEdit);
    var rnd = new Button { Text = "Случайный" };
    rnd.Pressed += () => { S.NewGame.Seed = (uint)DateTime.UtcNow.Ticks; _seedEdit.Text = S.NewGame.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture); _autosave.MarkDirty(); _sound.Play("menu_hover"); };
    rnd.MouseEntered += () => _sound.Play("menu_hover");
    sh.AddChild(rnd);
    v.AddChild(sh);

    var bh = new HBoxContainer();
    var start = new Button { Text = "Начать", SizeFlagsHorizontal = SizeFlags.ExpandFill };
    start.AddThemeColorOverride("font_color", MenuTheme.Accent);
    start.Pressed += StartNewGame;
    start.MouseEntered += () => _sound.Play("menu_hover");
    var back = new Button { Text = "Назад" };
    back.Pressed += () => _nav.Back();
    back.MouseEntered += () => _sound.Play("menu_hover");
    bh.AddChild(start);
    bh.AddChild(back);
    v.AddChild(bh);
    UpdateSetupPreview();
  }

  private void UpdateSetupPreview()
  {
    var p = DifficultyProfiles.Get(S.NewGame.Difficulty);
    _setupDesc.Text = p.Description;
    var lim = S.NewGame.EffectiveSaveLimit();
    _setupStats.Text = $"Урон врагов ×{p.EnemyDamageMul:0.##} · обзор ×{p.EnemySightMul:0.##}\nПатроны ×{p.AmmoMul:0.##} · сохранения: {(lim < 0 ? "без ограничений" : lim.ToString(System.Globalization.CultureInfo.InvariantCulture))}" + (S.NewGame.Permadeath ? " · пермасмерть" : "");
  }

  private void SyncSetupControls()
  {
    _difficulty.Select((int)S.NewGame.Difficulty);
    _seedEdit.Text = S.NewGame.Seed == 0 ? "" : S.NewGame.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture);
    UpdateSetupPreview();
  }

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
    S.NewGame.Seed = S.NewGame.ResolveSeed((uint)DateTime.UtcNow.Ticks);
    _seedEdit.Text = S.NewGame.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture);
    _autosave.Flush();
    Bootstrap.Instance.Services.Get<Horror.Logic.Session.RunRules>().Begin(S.NewGame);
    _bridge.NewGame();
  }

  private void RebuildLoadRows()
  {
    var children = _loadRows.GetChildren();
    using var childrenStorage = (Godot.Collections.Array)children;
    foreach (var c in children)
    {
      c.QueueFree();
    }

    if (_repo.Slots.Count == 0)
    { _loadRows.AddChild(new Label { Text = "Сохранений пока нет." }); return; }
    foreach (var slot in _repo.Slots)
    {
      var row = new HBoxContainer();
      var info = new Button { Text = $"{slot.SlotId} · {slot.LevelId} · {TimeSpan.FromSeconds(slot.PlaytimeSeconds):hh\\:mm}", Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = !slot.IsValid };
      var id = slot.SlotId;
      info.Pressed += () => { _sound.Play("menu_select"); _autosave.Flush(); _bridge.Load(id); };
      var del = new Button { Text = "✕" };
      del.AddThemeColorOverride("font_color", MenuTheme.Danger);
      del.Pressed += () => DeleteSlot(id);
      row.AddChild(info);
      row.AddChild(del);
      _loadRows.AddChild(row);
    }
  }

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
    { _sound.Play("menu_error"); ShowToast("Не удалось удалить слот."); return; }
    _undo?.Dispose();
    _undo = deleted;
    RefreshSlots();
    ShowToast($"Слот «{id}» удалён.", true);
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
    ShowToast("Слот восстановлен.");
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

  private void ExportFrame()
  {
    var img = _vp.GetTexture().GetImage();
    if (img == null)
    { ShowToast("Кадр недоступен."); _sound.Play("menu_error"); return; }
    DirAccess.MakeDirRecursiveAbsolute("user://screenshots");
    var path = $"user://screenshots/menu_{DateTime.Now:yyyyMMdd_HHmmss}.png";
    if (img.SavePng(path) != Error.Ok)
    { ShowToast("Не удалось сохранить кадр."); _sound.Play("menu_error"); return; }
    ShowToast("Кадр сохранён: " + path);
  }

  private void ExportPreset()
  {
    var path = "user://menu_atmosphere.json";
    using var f = FileAccess.Open(path, FileAccess.ModeFlags.Write);
    if (f == null)
    { ShowToast("Не удалось сохранить пресет."); _sound.Play("menu_error"); return; }
    f.StoreString(JsonSerializer.Serialize(S.Atmosphere, ExportOptions));
    ShowToast("Пресет сохранён: " + path);
  }

  private void OnFocus(int i)
  {
    _focusables.Clear();
    if (_shownPanel == MenuPanel.Main)
    {
      _focusables.AddRange(_mainButtons);
    }
    else if (_shownPanel is MenuPanel.QuitConfirm or MenuPanel.NewGameConfirm)
    { _focusables.Add(_confirmYes); _focusables.Add(_confirmNo); }
    for (var k = 0; k < _focusables.Count; k++)
    {
      var b = _focusables[k];
      b.PivotOffset = b.Size / 2f;
      var on = k == i;
      b.AddThemeColorOverride("font_color", on ? MenuTheme.Accent : MenuTheme.Text);
      var tw = CreateTween();
      tw.TweenProperty(b, "scale", on ? Vector2.One * 1.02f : Vector2.One, D(0.12f));
    }
  }

  private void OnPanel(MenuPanel p)
  {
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
      _confirmText.Text = "Начать заново? Текущий прогресс будет потерян.";
    }

    _mainList.Visible = p == MenuPanel.Main;
    _post.SetShaderParameter("dim", p == MenuPanel.Main ? 0.0 : 0.35);
    if (p == MenuPanel.Load)
    {
      RebuildLoadRows();
    }

    if (p == MenuPanel.NewGameSetup)
    {
      SyncSetupControls();
    }

    if (p == MenuPanel.Settings)
    {
      _settings.Refresh();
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

  private void RefreshMainDisabled()
  {
    if (_mainButtons.Count > 0)
    {
      _mainButtons[0].Disabled = !_repo.ContinueAvailable;
    }
  }

  private void ApplySettings()
  {
    S.Clamp();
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
    _diorama.Drift = S.Drift;
    _diorama.ReducedMotion = S.ReducedMotion;
    _diorama.InvertY = S.InvertParallaxY;
    _diorama.Apply(S);
    _vp.Size = S.Quality switch { MenuQuality.Low => new Vector2I(960, 540), MenuQuality.High => new Vector2I(1600, 900), MenuQuality.Medium => new Vector2I(1280, 720), _ => new Vector2I(1280, 720) };
    _vp.Msaa3D = S.Msaa switch { MenuMsaa.Off => Viewport.Msaa.Disabled, MenuMsaa.X4 => Viewport.Msaa.Msaa4X, MenuMsaa.X8 => Viewport.Msaa.Msaa8X, MenuMsaa.X2 => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Msaa2X };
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

  private void UpdateMuteLabel() => _muteBtn?.Text = S.Muted ? "Звук: выкл" : "Звук: вкл";

  private void PlayEntrance()
  {
    var entrance = CreateTween();
    entrance.SetParallel(true);
    for (var i = 0; i < _title.GetChildCount(); i++)
    {
      var l = _title.GetChild<Label>(i);
      l.Modulate = Colors.Transparent;
      entrance.TweenProperty(l, "modulate", Colors.White, D(0.5f)).SetDelay(D(0.1f + (i * 0.06f)));
    }
    for (var i = 0; i < _mainButtons.Count; i++)
    {
      var b = _mainButtons[i];
      b.Modulate = Colors.Transparent;
      entrance.TweenProperty(b, "modulate", Colors.White, D(0.4f)).SetDelay(D(0.5f + (i * 0.06f)));
    }
    RefreshMainDisabled();
  }

  public override void _UnhandledInput(InputEvent @event)
  {
    if (_introActive || !Visible)
    {
      return;
    }

    if (@event.IsActionPressed("ui_down"))
    { _nav.Navigate(1); GetViewport().SetInputAsHandled(); }
    else if (@event.IsActionPressed("ui_up"))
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
    _t += delta;
    _frame++;
    _autosave.Tick(delta);
    var size = GetViewportRect().Size;
    if (size.X > 1f && size.Y > 1f)
    {
      var mouse = GetViewport().GetMousePosition();
      _parallaxTarget = new Vector2(((mouse.X / size.X) - 0.5f) * 2f, ((mouse.Y / size.Y) - 0.5f) * 2f);
    }
    else
    {
      _parallaxTarget = Vector2.Zero;
    }

    _parallax = _parallax.Lerp(_parallaxTarget, (float)delta * 4f);
    _diorama.SetParallax(_parallax);
    _diorama.Tick(delta);
    if (_frame % 2 == 0)
    {
      _post.SetShaderParameter("time", (float)_t);
    }

    if (!_introActive && !S.ReducedMotion && _frame % 3 == 0)
    {
      for (var i = 0; i < _title.GetChildCount(); i++)
      {
        var l = _title.GetChild<Label>(i);
        var flick = (Mathf.Sin(((float)_t * 13f) + (i * 7f)) > 0.985f) ? 0.35f : 1f;
        l.Modulate = new Color(flick, flick, flick, l.Modulate.A);
      }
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
    _vp.RenderTargetUpdateMode = IsVisibleInTree() ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
    if (IsVisibleInTree())
    {
      RefreshSlots();
      SyncSetupControls();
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
    _autosave?.Flush();
    MenuSettingsApplier.SetDuck(1f);
    _sound?.Dispose();
    _diorama?.Dispose();
    _slots.Dispose();
    _undo?.Dispose();
    base._ExitTree();
  }
}
