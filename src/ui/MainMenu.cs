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
  private Control _chrome = null!;
  private MenuCameraOverlay _camera = null!;
  private Button _cameraButton = null!, _fullscreen = null!;
  private Label _cameraClock = null!;
  private MenuWindowMode _previousWindow = MenuWindowMode.Windowed;
  private long _lastCameraSecond = -1;
  private float _cameraZoom = 1f;
  private AtmosphereDirector _director = null!;
  private SettingsPanel _settings = null!;
  private SubViewport _vp = null!;
  private ShaderMaterial _post = null!;
  private ColorRect _background = null!;
  private SubViewportContainer _liveBackdrop = null!;
  private Texture2D? _artwork;
  private Label _wordmark = null!;
  private Label _detail = null!, _saveSummary = null!;
  private Button _back = null!, _atmosphereButton = null!;
  private Tween? _entrance;
  private VBoxContainer _mainList = null!;
  private readonly List<Button> _mainButtons = new();
  private PanelContainer _loadPanel = null!, _creditsPanel = null!, _setupPanel = null!, _confirmPanel = null!, _toast = null!;
  private VBoxContainer _loadRows = null!;
  private Label _confirmText = null!, _toastText = null!, _setupDesc = null!, _setupStats = null!, _perf = null!, _caption = null!;
  private Button _confirmYes = null!, _confirmNo = null!, _muteBtn = null!, _toastAction = null!;
  private OptionButton _difficulty = null!;
  private LineEdit _seedEdit = null!;
  private CheckButton _permadeath = null!, _limitedSaves = null!;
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
    UpdateBackdrop();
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
    _liveBackdrop = new SubViewportContainer { Stretch = true, MouseFilter = MouseFilterEnum.Ignore };
    AddChild(_liveBackdrop);
    _vp = new SubViewport { RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
    _liveBackdrop.AddChild(_vp);
    _diorama = new MenuDiorama();
    _diorama.Build(_vp);

    _artwork = ResourceLoader.Load<Texture2D>(MenuTheme.ArtworkUid);
    _background = new ColorRect { MouseFilter = MouseFilterEnum.Ignore };
    var shader = ResourceLoader.Load<Shader>(MenuTheme.PostShaderUid);
    _post = new ShaderMaterial();
    if (shader != null)
    {
      _post.Shader = shader;
    }

    _post.SetShaderParameter("art_texture", _artwork);
    _background.Material = _post;
    AddChild(_background);
    GetViewport().SizeChanged += ResizeBackdrop;
    ResizeBackdrop();
  }

  private void ResizeBackdrop()
  {
    var size = GetViewportRect().Size;
    _liveBackdrop.Size = size;
    _background.Size = size;
  }

  private void BuildUi()
  {
    _stage = new MenuStage();
    AddChild(_stage);

    _chrome = new Control { MouseFilter = MouseFilterEnum.Ignore, Size = MenuStage.DesignSize };
    _stage.AddChild(_chrome);

    MenuPresentation.Place(_chrome, MenuPresentation.Text("◇    КАРАНТИННАЯ ЗОНА", MenuPresentation.Eyebrow), 93, 79);
    MenuPresentation.Rule(_chrome, 294, 89, 143);
    MenuPresentation.Place(_chrome, MenuPresentation.Text("///", MenuPresentation.Eyebrow), 445, 79);
    _wordmark = MenuPresentation.Place(_chrome, MenuPresentation.Wordmark("HORROR", 130, 7), 87, 84);
    _detail = MenuPresentation.Place(_chrome, MenuPresentation.Text("", MenuPresentation.Muted), 93, 579, 420);
    _saveSummary = MenuPresentation.Place(_chrome, MenuPresentation.Text("", MenuPresentation.Muted), 93, 608, 420);
    _saveSummary.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

    _mainList = MenuPresentation.Place(_chrome, new VBoxContainer { MouseFilter = MouseFilterEnum.Pass }, 73, 255);
    _mainList.AddThemeConstantOverride("separation", 4);
    string[] labels = { "Продолжить", "Новая игра", "Загрузить", "Настройки", "Авторы", "Выход" };
    MenuIcon[] icons = [MenuIcon.Resume, MenuIcon.Play, MenuIcon.Folder, MenuIcon.Gear, MenuIcon.People, MenuIcon.Exit];
    for (var i = 0; i < labels.Length; i++)
    {
      var b = MenuPresentation.NavButton(labels[i], icons[i]);
      var idx = i;
      b.MouseEntered += () => { if (!_introActive) { _nav.SetFocus(idx); } };
      b.Pressed += () => { if (_introActive) { return; } _nav.SetFocus(idx); _nav.Activate(); };
      _mainList.AddChild(b);
      _mainButtons.Add(b);
    }

    _loadPanel = MenuPresentation.Panel(_chrome, "Загрузка", "Выберите запись, чтобы продолжить прохождение.", new Vector2(470, 160), new Vector2(733, 360));
    var loadScroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    _loadRows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    loadScroll.AddChild(_loadRows);
    (_loadPanel.GetChild(0) as VBoxContainer)!.AddChild(loadScroll);
    RebuildLoadRows();

    _settings = new SettingsPanel { Position = new Vector2(365, 141), CustomMinimumSize = new Vector2(838, 466), Visible = false };
    _chrome.AddChild(_settings);
    _settings.Setup(S);
    _settings.Changed += () => _autosave.MarkDirty();
    _settings.Applied += ApplySettings;
    _settings.SoundRequested += s => _sound.Play(s);

    _setupPanel = MenuPresentation.Panel(_chrome, "Новая игра", "Выберите условия прохождения.", new Vector2(470, 160), new Vector2(733, 428));
    var setupScroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    var setupBox = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    setupScroll.AddChild(setupBox);
    (_setupPanel.GetChild(0) as VBoxContainer)!.AddChild(setupScroll);
    BuildSetup(setupBox);

    _creditsPanel = MenuPresentation.Panel(_chrome, "Авторы", "", new Vector2(470, 160), new Vector2(733, 360));
    var rt = new RichTextLabel
    {
      BbcodeEnabled = true,
      SizeFlagsVertical = SizeFlags.ExpandFill,
      ScrollActive = true,
      Text = "[b]Horror[/b]\nХоррор от первого лица для ПК.\n\n[b]Технологии[/b]\nGodot Engine · .NET · Chickensoft\n\n[b]Лицензии сторонних компонентов[/b]\nGodot Engine — MIT · godotengine.org/license\nInter и Oswald — SIL Open Font License 1.1."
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

    _director = new AtmosphereDirector { Position = new Vector2(64, 448), Visible = false };
    _chrome.AddChild(_director);
    _director.Setup(S);
    _director.Changed += () => _autosave.MarkDirty();
    _director.Applied += ApplySettings;
    _director.SoundRequested += s => _sound.Play(s);
    _director.ExportFrameRequested += ExportFrame;
    _director.ExportPresetRequested += ExportPreset;

    _atmosphereButton = MenuPresentation.Place(_chrome, MenuPresentation.Utility("Атмосфера", MenuIcon.Gear), 840, 38, 132, 38);
    _atmosphereButton.Pressed += () =>
    {
      if (_introActive)
      {
        return;
      }

      if (_shownPanel == MenuPanel.Atmosphere)
      {
        _nav.Back();
      }
      else if (_shownPanel == MenuPanel.Main)
      {
        _nav.OpenAtmosphere();
      }
    };
    _muteBtn = MenuPresentation.Place(_chrome, MenuPresentation.Utility("Звук", MenuIcon.Audio), 1005, 38, 119, 38);
    _fullscreen = MenuPresentation.Place(_chrome, MenuPresentation.Utility("", MenuIcon.Expand), 1158, 38, 44, 38);
    _fullscreen.Pressed += ToggleFullscreen;
    _muteBtn.Pressed += ToggleMute;
    _back = MenuPresentation.Place(_chrome, MenuPresentation.Utility("Назад", MenuIcon.Collapse), 79, 536, 145, 41);
    _back.Pressed += _nav.Back;
    _back.Visible = false;
    MenuPresentation.Rule(_chrome, 78, 645, 1125);
    _cameraButton = MenuPresentation.Place(_chrome, MenuPresentation.Utility("КАМЕРА 07", MenuIcon.Eye), 872, 652, 172, 37);
    _cameraButton.Pressed += OpenCamera;
    _cameraButton.TooltipText = "Смотреть через камеру 07";
    _cameraClock = MenuPresentation.Place(_chrome, MenuPresentation.Text("00:00:00", MenuPresentation.Muted), 1052, 661, 94);
    MenuPresentation.Place(_chrome, new TextureRect
    {
      Texture = MenuArtwork.Icon(MenuIcon.Signal),
      ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
      StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
      MouseFilter = MouseFilterEnum.Ignore
    }, 1173, 658, 23, 23);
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
    rnd.Pressed += () => { S.NewGame.Seed = (uint)Random.Shared.NextInt64(1, (long)uint.MaxValue + 1); _seedEdit.Text = S.NewGame.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture); _autosave.MarkDirty(); _sound.Play("menu_hover"); };
    rnd.MouseEntered += () => _sound.Play("menu_hover");
    sh.AddChild(rnd);
    v.AddChild(sh);

    var modifiers = new HBoxContainer();
    _permadeath = new CheckButton { Text = "Пермасмерть", SizeFlagsHorizontal = SizeFlags.ExpandFill };
    _limitedSaves = new CheckButton { Text = "Лимит сохранений", SizeFlagsHorizontal = SizeFlags.ExpandFill };
    _permadeath.Toggled += enabled =>
    {
      S.NewGame.Permadeath = enabled;
      SetupChanged();
    };
    _limitedSaves.Toggled += enabled =>
    {
      S.NewGame.LimitedSaves = enabled;
      SetupChanged();
    };
    _permadeath.SetPressedNoSignal(S.NewGame.Permadeath);
    _limitedSaves.SetPressedNoSignal(S.NewGame.LimitedSaves);
    modifiers.AddChild(_permadeath);
    modifiers.AddChild(_limitedSaves);
    v.AddChild(modifiers);

    var bh = new HBoxContainer();
    var start = new Button
    {
      Text = "Начать",
      SizeFlagsHorizontal = SizeFlags.ExpandFill,
      ThemeTypeVariation = MenuPresentation.Primary
    };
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

  private void SetupChanged()
  {
    UpdateSetupPreview();
    _settings.Refresh();
    _autosave.MarkDirty();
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
    _permadeath.SetPressedNoSignal(S.NewGame.Permadeath);
    _limitedSaves.SetPressedNoSignal(S.NewGame.LimitedSaves);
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

  private void OnFocus(int index)
  {
    if (_shownPanel == MenuPanel.Main)
    {
      for (var i = 0; i < _mainButtons.Count; i++)
      {
        MenuPresentation.Select(_mainButtons[i], i == index);
      }

      _detail.Text = index switch
      {
        0 => "Вернуться к последней записи.",
        1 => "Выбрать сложность и начать прохождение.",
        2 => "Просмотреть и открыть сохранения.",
        3 => "Настроить звук, графику и доступность.",
        4 => "Команда и технологии проекта.",
        _ => "Завершить игру."
      };
    }
    else if (_shownPanel is MenuPanel.QuitConfirm or MenuPanel.NewGameConfirm)
    {
      MenuPresentation.Select(_confirmYes, index == 0);
      MenuPresentation.Select(_confirmNo, index == 1);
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
    _detail.Visible = _mainList.Visible;
    _saveSummary.Visible = _mainList.Visible;
    _cameraButton.Visible = p == MenuPanel.Main;
    _wordmark.Visible = p is MenuPanel.Main or MenuPanel.Atmosphere;
    _atmosphereButton.Visible = _wordmark.Visible;
    _back.Visible = p != MenuPanel.Main && !confirm;
    _director.Visible = p == MenuPanel.Atmosphere;
    if (_director.Visible)
    {
      _director.Refresh();
    }

    _post.SetShaderParameter("dim", p is MenuPanel.Main or MenuPanel.Atmosphere ? 0f : 0.24f);
    UpdateBackdrop();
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
    _nav.SetContinueEnabled(_repo.ContinueAvailable);
    _mainButtons[0].Disabled = !_repo.ContinueAvailable;
    foreach (var slot in _repo.Slots)
    {
      if (slot.IsValid)
      {
        _saveSummary.Text = $"Последняя запись   /   {slot.LevelId}";
        return;
      }
    }

    _saveSummary.Text = "";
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
    _diorama.Drift = S.Drift;
    _diorama.ReducedMotion = S.ReducedMotion;
    _diorama.InvertY = S.InvertParallaxY;
    _diorama.Apply(S);
    _liveBackdrop.StretchShrink = S.Quality == MenuQuality.Low ? 3 : S.Quality == MenuQuality.Medium ? 2 : 1;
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
    _camera.Open(_t);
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
    var second = (long)_t;
    if (_lastCameraSecond != second)
    {
      _lastCameraSecond = second;
      _cameraClock.Text = MenuCameraOverlay.Timestamp(_t);
    }

    _camera.Tick(_t);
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

    if (_liveBackdrop.Visible)
    {
      _diorama.SetParallax(_parallax);
      _diorama.Tick(delta);
    }

    if (_frame % 2 == 0)
    {
      var offset = new Vector2(_parallax.X, S.InvertParallaxY ? -_parallax.Y : _parallax.Y);
      _post.SetShaderParameter("time", (float)_t);
      _post.SetShaderParameter("cursor", offset);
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
    UpdateBackdrop();
    if (IsVisibleInTree())
    {
      RefreshSlots();
      SyncSetupControls();
      _settings.Refresh();
      ApplySettings();
    }
  }

  private void UpdateBackdrop()
  {
    var live = _shownPanel == MenuPanel.Atmosphere || _artwork == null;
    _liveBackdrop.Visible = live;
    _vp.RenderTargetUpdateMode = live && IsVisibleInTree() ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
    _post.SetShaderParameter("cinematic", !live);
  }

  private void SyncAudio() => _sound.SetActive(IsVisibleInTree());

  public override void _ExitTree()
  {
    Bootstrap.Instance.Console.UnregisterCommand("menu");
    VisibilityChanged -= RefreshVisibility;
    VisibilityChanged -= SyncAudio;
    _camera.ReturnRequested -= CloseCamera;
    _repo.Changed -= UpdateSlotsUi;
    GetViewport().SizeChanged -= ResizeBackdrop;
    _entrance?.Kill();
    _autosave?.Flush();
    MenuSettingsApplier.SetDuck(1f);
    _sound?.Dispose();
    _diorama?.Dispose();
    _slots.Dispose();
    _undo?.Dispose();
    base._ExitTree();
  }
}
