namespace Horror.UI.Menu;

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Horror.Framework;
using Horror.Logic.Menu;
using Horror.Logic.Options;

// Categorized, searchable settings surface. Every row mutates the model and fires Applied immediately.
public partial class SettingsPanel : PanelContainer
{
  private sealed class Row
  {
    public Control Node = null!;
    public string Search = "";
    public Action Sync = null!;
    public Action Reset = null!;
    public string Category = "";
  }

  private MenuSettings _s = null!;
  private readonly List<Row> _rows = new();
  private readonly List<(Control Header, GridContainer Grid, string Category)> _sections = new();
  private ScrollContainer _scroll = null!;
  private Button _activeTab = null!;
  private readonly ButtonGroup _tabGroup = new();
  private Label _empty = null!;
  private string _category = "audio";
  private LineEdit _search = null!;
  private VBoxContainer _body = null!;
  private bool _syncing;
  private IOptionsRepo _gameOptions = null!;
  private InputBindingStore _bindings = null!;
  private string? _bindingAction;
  private Button? _bindingButton;
  private string _searchText = string.Empty;

  public event Action? Changed;
  public event Action? Applied;
  public event Action<string>? SoundRequested;

  public void Setup(MenuSettings settings, IOptionsRepo gameOptions, InputBindingStore bindings)
  {
    _s = settings;
    _gameOptions = gameOptions;
    _bindings = bindings;
    VisibilityChanged += CancelBinding;
    var v = new VBoxContainer();
    v.AddThemeConstantOverride("separation", 8);
    AddChild(v);

    var bar = new HBoxContainer();
    var title = new Label
    {
      Text = "Настройки",
      ThemeTypeVariation = MenuPresentation.Heading
    };
    bar.AddChild(title);
    _search = new LineEdit { PlaceholderText = "Поиск настройки…", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClearButtonEnabled = true };
    _search.TextChanged += text => { CancelBinding(); _searchText = text.Trim(); _scroll.ScrollVertical = 0; Filter(); };
    bar.AddChild(_search);
    var resetAll = new Button { Text = "По умолчанию", TooltipText = "Восстановить настройки и клавиши" };
    resetAll.Pressed += () => ResetSettings(null);
    bar.AddChild(resetAll);
    v.AddChild(bar);

    var tabs = new HBoxContainer();
    (string Id, string Title)[] categories = [("audio", "Звук"), ("video", "Экран"), ("controls", "Управление"), ("ui", "Доступность"), ("scene", "Игра")];
    foreach (var (id, name) in categories)
    {
      var tab = new Button { Text = name, ToggleMode = true, ButtonGroup = _tabGroup, SizeFlagsHorizontal = SizeFlags.ExpandFill };
      tabs.AddChild(tab);
      if (id == _category)
      {
        tab.SetPressedNoSignal(true);
        _activeTab = tab;
      }

      tab.Pressed += () =>
      {
        CancelBinding();
        _category = id;
        _activeTab = tab;
        _search.Clear();
        _scroll.ScrollVertical = 0;
        Filter();
        SoundRequested?.Invoke("menu_select");
      };
    }

    v.AddChild(tabs);
    _scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
    _body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    _body.AddThemeConstantOverride("separation", 6);
    _scroll.AddChild(_body);
    v.AddChild(_scroll);

    BuildAudio();
    BuildVideo();
    BuildControls();
    BuildInterface();
    BuildScene();
    _empty = MenuPresentation.Text("По этому запросу ничего не найдено.", MenuPresentation.Muted);
    _body.AddChild(_empty);
    Refresh();
  }

  public void FocusCategory() => _activeTab.GrabFocus();

  public override void _ExitTree()
  {
    VisibilityChanged -= CancelBinding;
    _tabGroup.Dispose();
  }

  private GridContainer Section(string name, string cat)
  {
    var head = new HBoxContainer();
    var h = new Label { Text = name, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    h.AddThemeFontSizeOverride("font_size", 18);
    h.ThemeTypeVariation = MenuPresentation.Eyebrow;
    head.AddChild(h);
    var reset = new Button { Text = "Сбросить раздел" };
    reset.Pressed += () => ResetSettings(cat);
    head.AddChild(reset);
    _body.AddChild(head);
    var g = new GridContainer { Columns = 1, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    g.AddThemeConstantOverride("h_separation", 18);
    g.AddThemeConstantOverride("v_separation", 6);
    _body.AddChild(g);
    _sections.Add((head, g, cat));
    return g;
  }

  private void Touch() { Changed?.Invoke(); Applied?.Invoke(); }

  private static readonly string[] VsyncModes = new[] { "Выкл", "Вкл", "Mailbox" };
  private static readonly string[] FrameLimits = new[] { "Без лимита", "30", "60", "120", "144", "240" };
  private static readonly string[] SampleCounts = new[] { "Выкл", "2x", "4x", "8x" };
  internal static readonly string[] GuidanceLabels = ["Погружение", "Обычные", "С направлением"];
  private static readonly string[] BackgroundLimits = new[] { "10", "30", "60" };
  private static readonly string[] WindowModes = new[] { "Оконный", "Без рамки", "Полный экран" };


  private void Toggle(GridContainer g, string cat, string label, Func<bool> get, Action<bool> set, Action reset)
  {
    var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 36) };
    var l = new Label { Text = label, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(295, 0) };
    var cb = new CheckButton { ButtonPressed = get() };
    cb.Toggled += x => { if (_syncing) { return; } set(x); Touch(); };
    row.AddChild(l);
    row.AddChild(cb);
    g.AddChild(row);
    _rows.Add(new Row { Node = row, Search = label.ToLowerInvariant(), Category = cat, Sync = () => cb.SetPressedNoSignal(get()), Reset = reset });
  }

  private void Select(GridContainer g, string cat, string label, string[] options, Func<int> get, Action<int> set, Action reset)
  {
    var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 36) };
    var l = new Label { Text = label, CustomMinimumSize = new Vector2(295, 0) };
    var ob = new OptionButton { CustomMinimumSize = new Vector2(255, 0) };
    l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
    foreach (var o in options)
    {
      ob.AddItem(o);
    }

    ob.Selected = get();
    ob.ItemSelected += i => { if (_syncing) { return; } set((int)i); _s.Clamp(); Touch(); };
    row.AddChild(l);
    row.AddChild(ob);
    g.AddChild(row);
    _rows.Add(new Row { Node = row, Search = label.ToLowerInvariant(), Category = cat, Sync = () => ob.Select(get()), Reset = reset });
  }

  private void BuildAudio()
  {
    var g = Section("Аудио", "audio");
    const string c = "audio";
    var d = new MenuSettings();
    var game = new OptionsSnapshot();
    Sl(g, c, "Общая громкость", 0, 1, 0.01f, "0.00", () => _s.Master, x => _s.Master = x, d.Master);
    Sl(g, c, "Фон главного меню", 0, 1, 0.01f, "0.00", () => _s.Ambience, x => _s.Ambience = x, d.Ambience);
    Sl(g, c, "Звуки меню", 0, 1, 0.01f, "0.00", () => _s.Ui, x => _s.Ui = x, d.Ui);
    Sl(g, c, "Громкость в паузе", 0, 1, 0.05f, "0.00", () => _s.PauseDuck, x => _s.PauseDuck = x, d.PauseDuck);
    Sl(g, c, "Музыка в игре", 0, 1, 0.01f, "0.00", () => _gameOptions.MusicVolume.Value, _gameOptions.SetMusicVolume, game.MusicVolume);
    Sl(g, c, "Звуки в игре", 0, 1, 0.01f, "0.00", () => _gameOptions.SfxVolume.Value, _gameOptions.SetSfxVolume, game.SfxVolume);
    Sl(g, c, "Окружение в игре", 0, 1, 0.01f, "0.00", () => _gameOptions.AmbienceVolume.Value, _gameOptions.SetAmbienceVolume, game.AmbienceVolume);
    Toggle(g, c, "Без звука", () => _s.Muted, x => _s.Muted = x, () => _s.Muted = d.Muted);
    Toggle(g, c, "Ночной режим", () => _s.NightMode, x => _s.NightMode = x, () => _s.NightMode = d.NightMode);
    Toggle(g, c, "Звуки интерфейса", () => _s.UiSounds, x => _s.UiSounds = x, () => _s.UiSounds = d.UiSounds);
  }

  private void BuildVideo()
  {
    var g = Section("Экран и графика", "video");
    const string c = "video";
    var d = new MenuSettings();
    Select(g, c, "Режим окна", WindowModes, () => (int)_s.Window, i => _s.Window = (MenuWindowMode)i, () => _s.Window = d.Window);
    Select(g, c, "V-Sync", VsyncModes, () => (int)_s.Vsync, i => _s.Vsync = (MenuVSync)i, () => _s.Vsync = d.Vsync);
    Select(g, c, "Частота кадров", FrameLimits, () => FpsIndex(_s.FpsLimit), i => _s.FpsLimit = FpsValue(i), () => _s.FpsLimit = d.FpsLimit);
    Sl(g, c, "Масштаб рендера", 0.5f, 1f, 0.05f, "0.00", () => _s.RenderScale, x => _s.RenderScale = x, d.RenderScale);
    Select(g, c, "Сглаживание MSAA", SampleCounts, () => (int)_s.Msaa, i => _s.Msaa = (MenuMsaa)i, () => _s.Msaa = d.Msaa);
    Toggle(g, c, "Тени", () => _s.Shadows, x => _s.Shadows = x, () => _s.Shadows = d.Shadows);
  }

  private void BuildControls()
  {
    const string c = "controls";
    var grid = Section("Мышь и клавиатура", c);
    var defaults = new OptionsSnapshot();
    Sl(grid, c, "Чувствительность мыши", 0.1f, 4f, 0.05f, "0.00", () => _gameOptions.MouseSensitivity.Value, _gameOptions.SetMouseSensitivity, defaults.MouseSensitivity);
    Toggle(grid, c, "Инвертировать вертикальный обзор", () => _gameOptions.InvertYAxis.Value, _gameOptions.SetInvertYAxis, () => _gameOptions.SetInvertYAxis(defaults.InvertYAxis));

    (string Action, string Label)[] actions = [
      ("move_forward", "Вперёд"), ("move_back", "Назад"), ("move_left", "Влево"), ("move_right", "Вправо"),
      ("jump", "Прыжок"), ("sprint", "Бег"), ("crouch", "Присесть"), ("interact", "Взаимодействовать"),
      (InputBindingStore.Journal, "Тетрадь"), (InputBindingStore.Messages, "Сообщения"),
      (InputBindingStore.Guidance, "Показать направление")
    ];
    foreach (var (action, label) in actions)
    {
      var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
      row.AddChild(new Label { Text = label, SizeFlagsHorizontal = SizeFlags.ExpandFill });
      var binding = new Button { CustomMinimumSize = new Vector2(255, 0) };
      binding.Pressed += () =>
      {
        CancelBinding();
        _bindingAction = action;
        _bindingButton = binding;
        binding.Text = "Нажмите клавишу • Esc отменяет";
      };
      row.AddChild(binding);
      grid.AddChild(row);
      _rows.Add(new Row { Node = row, Category = c, Search = label, Sync = () => binding.Text = DescribeBinding(action), Reset = static () => { } });
    }
  }

  public bool HandleBindingInput(InputEvent input)
  {
    if (_bindingAction is not { } action || input is not InputEventKey { Pressed: true, Echo: false } key)
    {
      return false;
    }

    if (key.PhysicalKeycode == Key.Escape)
    {
      CancelBinding();
      return true;
    }

    if (key.PhysicalKeycode != Key.None)
    {
      var conflict = InputBindingStore.RebindableActions.Any(other => other != action
        && other is not ("reload" or "weapon_next" or "melee" or "heavy")
        && _bindings.GetBoundKey(other) == key.PhysicalKeycode);
      if (conflict || _bindings.GetBoundKey("quicksave") == key.PhysicalKeycode
        || _bindings.GetBoundKey("quickload") == key.PhysicalKeycode)
      {
        _bindingButton!.Text = "Занято · другая клавиша или Esc";
        SoundRequested?.Invoke("menu_error");
        return true;
      }

      _bindings.Rebind(action, key.PhysicalKeycode);
      CancelBinding();
      SoundRequested?.Invoke("menu_select");
    }

    return true;
  }

  private string DescribeBinding(string action)
    => _bindings.GetBoundKey(action) is { } key ? OS.GetKeycodeString(key) : "—";

  private void CancelBinding()
  {
    if (_bindingAction is { } action && _bindingButton is { } button)
    {
      button.Text = DescribeBinding(action);
    }

    _bindingAction = null;
    _bindingButton = null;
  }

  private void ResetSettings(string? category)
  {
    CancelBinding();
    if (category is null or "controls")
    {
      _bindings.ResetAll();
    }

    foreach (var row in _rows)
    {
      if (category is null || row.Category == category)
      {
        row.Reset();
      }
    }

    Refresh();
    SoundRequested?.Invoke("menu_back");
    Touch();
  }

  private void BuildInterface()
  {
    var g = Section("Интерфейс и доступность", "ui");
    const string c = "ui";
    var d = new MenuSettings();
    var game = new OptionsSnapshot();
    Sl(g, c, "Угол обзора", 60f, 110f, 1f, "0°", () => _gameOptions.FieldOfView.Value, _gameOptions.SetFieldOfView, game.FieldOfView);
    Toggle(g, c, "Покачивание камеры", () => _gameOptions.HeadBob.Value, _gameOptions.SetHeadBob, () => _gameOptions.SetHeadBob(game.HeadBob));
    Toggle(g, c, "Тряска камеры", () => _gameOptions.ScreenShake.Value, _gameOptions.SetScreenShake, () => _gameOptions.SetScreenShake(game.ScreenShake));
    Toggle(g, c, "Игровой интерфейс", () => _gameOptions.ShowHud.Value, _gameOptions.SetShowHud, () => _gameOptions.SetShowHud(game.ShowHud));
    Sl(g, c, "Масштаб интерфейса", 0.75f, 1.5f, 0.05f, "0.00", () => _s.UiScale, x => _s.UiScale = x, d.UiScale);
    Sl(g, c, "Прозрачность панелей", 0.5f, 1f, 0.02f, "0.00", () => _s.PanelOpacity, x => _s.PanelOpacity = x, d.PanelOpacity);
    Sl(g, c, "Скорость анимаций", 0.25f, 2f, 0.05f, "0.00", () => _s.UiSpeed, x => _s.UiSpeed = x, d.UiSpeed);
    Sl(g, c, "Время уведомлений", 2f, 10f, 0.5f, "0.0", () => _s.ToastSeconds, x => _s.ToastSeconds = x, d.ToastSeconds);
    Toggle(g, c, "Крупный шрифт", () => _s.BigFont, x => _s.BigFont = x, () => _s.BigFont = d.BigFont);
    Toggle(g, c, "Высокий контраст", () => _s.HighContrast, x => _s.HighContrast = x, () => _s.HighContrast = d.HighContrast);
    Toggle(g, c, "Снижение движения", () => _s.ReducedMotion, x => _s.ReducedMotion = x, () => _s.ReducedMotion = d.ReducedMotion);
    Toggle(g, c, "Смягчить лексику", () => _gameOptions.SoftenLanguage.Value, _gameOptions.SetSoftenLanguage,
      () => _gameOptions.SetSoftenLanguage(game.SoftenLanguage));
    Toggle(g, c, "Подписи звуков", () => _s.SoundCaptions, x => _s.SoundCaptions = x, () => _s.SoundCaptions = d.SoundCaptions);
    Toggle(g, c, "Показывать FPS", () => _s.ShowFps, x => _s.ShowFps = x, () => _s.ShowFps = d.ShowFps);
  }

  private void BuildScene()
  {
    var g = Section("Игра и фон меню", "scene");
    const string c = "scene";
    var d = new MenuSettings();
    string[] palettes = ["Тёплый вечер", "Красная", "Медная", "Холодная", "Сине-янтарная"];
    Select(g, c, "Подсказки", GuidanceLabels, () => (int)_s.Guidance, i => _s.Guidance = (GuidanceMode)i, () => _s.Guidance = d.Guidance);
    Toggle(g, c, "Показывать реплики сразу", () => _s.InstantText, x => _s.InstantText = x, () => _s.InstantText = d.InstantText);
    Toggle(g, c, "Ответы без таймера", () => _s.RelaxedTimers, x => _s.RelaxedTimers = x, () => _s.RelaxedTimers = d.RelaxedTimers);
    Select(g, c, "Палитра интерфейса", palettes, () => (int)_s.Atmosphere.Palette, i => _s.Atmosphere.Palette = (MenuPalette)i, () => _s.Atmosphere.Palette = d.Atmosphere.Palette);
    Sl(g, c, "Яркость фона меню", 0.5f, 1.6f, 0.05f, "0.00", () => _s.Atmosphere.Exposure, x => _s.Atmosphere.Exposure = x, d.Atmosphere.Exposure);
    Sl(g, c, "Зерно фона меню", 0, 0.2f, 0.01f, "0.00", () => _s.Atmosphere.Grain, x => _s.Atmosphere.Grain = x, d.Atmosphere.Grain);
    Select(g, c, "FPS в фоне", BackgroundLimits, () => _s.BackgroundFps switch { 10 => 0, 60 => 2, _ => 1 }, i => _s.BackgroundFps = i switch { 0 => 10, 2 => 60, _ => 30 }, () => _s.BackgroundFps = d.BackgroundFps);
    Toggle(g, c, "Движение фона меню", () => _s.Drift, x => _s.Drift = x, () => _s.Drift = d.Drift);
    Toggle(g, c, "Вступление при запуске", () => _s.PlayIntro, x => _s.PlayIntro = x, () => _s.PlayIntro = d.PlayIntro);
    Toggle(g, c, "Автопауза при потере фокуса", () => _s.AutoPauseOnFocusLoss, x => _s.AutoPauseOnFocusLoss = x, () => _s.AutoPauseOnFocusLoss = d.AutoPauseOnFocusLoss);
  }

  private void Sl(GridContainer g, string cat, string label, float min, float max, float step, string fmt, Func<float> get, Action<float> set, float def)
  {
    var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 36) };
    var l = new Label { Text = label, CustomMinimumSize = new Vector2(295, 0) };
    var val = new Label { CustomMinimumSize = new Vector2(52, 0), HorizontalAlignment = HorizontalAlignment.Right, ThemeTypeVariation = MenuPresentation.Eyebrow };
    val.AddThemeFontSizeOverride("font_size", 14);
    var sl = new HSlider { MinValue = min, MaxValue = max, Step = step, Value = get(), CustomMinimumSize = new Vector2(110, 18), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
    sl.ValueChanged += x => { if (_syncing) { return; } set((float)x); _s.Clamp(); val.Text = get().ToString(fmt, System.Globalization.CultureInfo.CurrentCulture); Touch(); };
    row.AddChild(l);
    row.AddChild(sl);
    row.AddChild(val);
    g.AddChild(row);
    _rows.Add(new Row { Node = row, Search = label.ToLowerInvariant(), Category = cat, Sync = () => { sl.SetValueNoSignal(get()); val.Text = get().ToString(fmt, System.Globalization.CultureInfo.CurrentCulture); }, Reset = () => set(def) });
  }

  private static int FpsIndex(int fps) => fps switch { 30 => 1, 60 => 2, 120 => 3, 144 => 4, 240 => 5, _ => 0 };
  private static int FpsValue(int i) => i switch { 1 => 30, 2 => 60, 3 => 120, 4 => 144, 5 => 240, _ => 0 };

  public void Refresh()
  {
    CancelBinding();
    _syncing = true;
    foreach (var r in _rows)
    {
      r.Sync();
    }

    _syncing = false;
    Filter();
  }

  private void Filter()
  {
    var q = _searchText;
    var hasMatches = false;
    foreach (var row in _rows)
    {
      row.Node.Visible = q.Length == 0 ? row.Category == _category : row.Search.Contains(q, StringComparison.OrdinalIgnoreCase);
      hasMatches |= row.Node.Visible;
    }

    foreach (var (header, grid, category) in _sections)
    {
      var any = false;
      foreach (var row in _rows)
      {
        if (row.Category == category && row.Node.Visible)
        {
          any = true;
          break;
        }
      }

      header.Visible = any;
      grid.Visible = any;
    }

    _empty.Visible = !hasMatches;
  }
}
