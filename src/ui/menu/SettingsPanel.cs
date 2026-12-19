using System;
using System.Collections.Generic;
using Godot;
using Horror.Logic.Menu;

namespace Horror.UI.Menu;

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
  private readonly List<(Control header, string cat)> _headers = new();
  private LineEdit _search = null!;
  private VBoxContainer _body = null!;
  private bool _syncing;
  private int _columns;
  private string _searchText = string.Empty;

  public event Action? Changed;
  public event Action? Applied;
  public event Action<string>? SoundRequested;

  public void Setup(MenuSettings settings, int columns = 2)
  {
    _s = settings;
    _columns = columns;
    var v = new VBoxContainer();
    v.AddThemeConstantOverride("separation", 8);
    AddChild(v);

    var bar = new HBoxContainer();
    var title = new Label { Text = "Настройки" };
    title.AddThemeFontSizeOverride("font_size", 26);
    title.AddThemeColorOverride("font_color", MenuTheme.Warn);
    bar.AddChild(title);
    _search = new LineEdit { PlaceholderText = "Поиск настройки…", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClearButtonEnabled = true };
    _search.TextChanged += text => { _searchText = text.Trim().ToLowerInvariant(); Filter(); };
    bar.AddChild(_search);
    var resetAll = new Button { Text = "Сбросить всё" };
    resetAll.Pressed += () => { _s.CopyFrom(new MenuSettings()); Refresh(); SoundRequested?.Invoke("menu_back"); Changed?.Invoke(); Applied?.Invoke(); };
    bar.AddChild(resetAll);
    v.AddChild(bar);

    var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    _body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    _body.AddThemeConstantOverride("separation", 6);
    scroll.AddChild(_body);
    v.AddChild(scroll);

    BuildAudio();
    BuildVideo();
    BuildInterface();
    BuildScene();
    Refresh();
  }

  private GridContainer Section(string name, string cat)
  {
    var head = new HBoxContainer();
    var h = new Label { Text = name, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    h.AddThemeFontSizeOverride("font_size", 18);
    h.AddThemeColorOverride("font_color", MenuTheme.Accent);
    head.AddChild(h);
    var reset = new Button { Text = "Сброс", FocusMode = FocusModeEnum.None };
    reset.AddThemeFontSizeOverride("font_size", 13);
    reset.Pressed += () =>
    {
      foreach (var r in _rows) if (r.Category == cat) r.Reset();
      Refresh(); SoundRequested?.Invoke("menu_back"); Changed?.Invoke(); Applied?.Invoke();
    };
    head.AddChild(reset);
    _body.AddChild(head);
    _headers.Add((head, cat));
    var g = new GridContainer { Columns = _columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    g.AddThemeConstantOverride("h_separation", 18);
    g.AddThemeConstantOverride("v_separation", 4);
    _body.AddChild(g);
    return g;
  }

  private void Touch() { Changed?.Invoke(); Applied?.Invoke(); }

  private void Slider(GridContainer g, string cat, string label, float min, float max, float step, string fmt, Func<float> get, Action<float> set)
  {
    var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    var l = new Label { Text = label, CustomMinimumSize = new Vector2(168, 0) };
    l.AddThemeFontSizeOverride("font_size", 15);
    var val = new Label { CustomMinimumSize = new Vector2(52, 0), HorizontalAlignment = HorizontalAlignment.Right };
    val.AddThemeFontSizeOverride("font_size", 14);
    val.AddThemeColorOverride("font_color", MenuTheme.Accent);
    var sl = new HSlider { MinValue = min, MaxValue = max, Step = step, Value = get(), CustomMinimumSize = new Vector2(110, 18), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
    sl.ValueChanged += x => { if (_syncing) return; set((float)x); _s.Clamp(); val.Text = get().ToString(fmt); Touch(); };
    row.AddChild(l); row.AddChild(sl); row.AddChild(val);
    g.AddChild(row);
    _rows.Add(new Row { Node = row, Search = label.ToLowerInvariant(), Category = cat, Sync = () => { sl.SetValueNoSignal(get()); val.Text = get().ToString(fmt); }, Reset = () => set(GetDefault(cat)[0]) });
    _defaults[label] = () => DefaultFor(label);
    _setters[label] = set;
  }

  private readonly Dictionary<string, Func<float>> _defaults = new();
  private readonly Dictionary<string, Action<float>> _setters = new();
  private float DefaultFor(string label) => label switch { _ => 0f };
  private static float[] GetDefault(string cat) => new float[] { 0f };

  private void Toggle(GridContainer g, string cat, string label, Func<bool> get, Action<bool> set, Action reset)
  {
    var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    var l = new Label { Text = label, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(168, 0) };
    l.AddThemeFontSizeOverride("font_size", 15);
    var cb = new CheckButton { ButtonPressed = get() };
    cb.Toggled += x => { if (_syncing) return; set(x); Touch(); };
    row.AddChild(l); row.AddChild(cb);
    g.AddChild(row);
    _rows.Add(new Row { Node = row, Search = label.ToLowerInvariant(), Category = cat, Sync = () => cb.SetPressedNoSignal(get()), Reset = reset });
  }

  private void Select(GridContainer g, string cat, string label, string[] options, Func<int> get, Action<int> set, Action reset)
  {
    var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    var l = new Label { Text = label, CustomMinimumSize = new Vector2(168, 0) };
    l.AddThemeFontSizeOverride("font_size", 15);
    var ob = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    foreach (var o in options) ob.AddItem(o);
    ob.Selected = get();
    ob.ItemSelected += i => { if (_syncing) return; set((int)i); _s.Clamp(); Touch(); };
    row.AddChild(l); row.AddChild(ob);
    g.AddChild(row);
    _rows.Add(new Row { Node = row, Search = label.ToLowerInvariant(), Category = cat, Sync = () => ob.Select(get()), Reset = reset });
  }

  private void BuildAudio()
  {
    var g = Section("Аудио", "audio");
    const string c = "audio";
    var d = new MenuSettings();
    Sl(g, c, "Общая громкость", 0, 1, 0.01f, "0.00", () => _s.Master, x => _s.Master = x, d.Master);
    Sl(g, c, "Эмбиент", 0, 1, 0.01f, "0.00", () => _s.Ambience, x => _s.Ambience = x, d.Ambience);
    Sl(g, c, "Интерфейс", 0, 1, 0.01f, "0.00", () => _s.Ui, x => _s.Ui = x, d.Ui);
    Sl(g, c, "Громкость в паузе", 0, 1, 0.05f, "0.00", () => _s.PauseDuck, x => _s.PauseDuck = x, d.PauseDuck);
    Toggle(g, c, "Без звука", () => _s.Muted, x => _s.Muted = x, () => _s.Muted = d.Muted);
    Toggle(g, c, "Ночной режим", () => _s.NightMode, x => _s.NightMode = x, () => _s.NightMode = d.NightMode);
    Toggle(g, c, "Звуки интерфейса", () => _s.UiSounds, x => _s.UiSounds = x, () => _s.UiSounds = d.UiSounds);
  }

  private void BuildVideo()
  {
    var g = Section("Видео", "video");
    const string c = "video";
    var d = new MenuSettings();
    Select(g, c, "Режим окна", new[] { "Оконный", "Без рамки", "Полный экран" }, () => (int)_s.Window, i => _s.Window = (MenuWindowMode)i, () => _s.Window = d.Window);
    Select(g, c, "V-Sync", new[] { "Выкл", "Вкл", "Mailbox" }, () => (int)_s.Vsync, i => _s.Vsync = (MenuVSync)i, () => _s.Vsync = d.Vsync);
    Select(g, c, "Лимит FPS", new[] { "Без лимита", "30", "60", "120", "144", "240" }, () => FpsIndex(_s.FpsLimit), i => _s.FpsLimit = FpsValue(i), () => _s.FpsLimit = d.FpsLimit);
    Sl(g, c, "Масштаб рендера", 0.5f, 1f, 0.05f, "0.00", () => _s.RenderScale, x => _s.RenderScale = x, d.RenderScale);
    Select(g, c, "Сглаживание MSAA", new[] { "Выкл", "2x", "4x", "8x" }, () => (int)_s.Msaa, i => _s.Msaa = (MenuMsaa)i, () => _s.Msaa = d.Msaa);
    Toggle(g, c, "Тени", () => _s.Shadows, x => _s.Shadows = x, () => _s.Shadows = d.Shadows);
    Toggle(g, c, "Свечение", () => _s.Glow, x => _s.Glow = x, () => _s.Glow = d.Glow);
    Toggle(g, c, "Объёмный туман", () => _s.VolumetricFog, x => _s.VolumetricFog = x, () => _s.VolumetricFog = d.VolumetricFog);
    Toggle(g, c, "Анизотропия", () => _s.Anisotropic, x => _s.Anisotropic = x, () => _s.Anisotropic = d.Anisotropic);
  }

  private void BuildInterface()
  {
    var g = Section("Интерфейс и доступность", "ui");
    const string c = "ui";
    var d = new MenuSettings();
    Sl(g, c, "Масштаб UI", 0.75f, 1.5f, 0.05f, "0.00", () => _s.UiScale, x => _s.UiScale = x, d.UiScale);
    Sl(g, c, "Прозрачность панелей", 0.5f, 1f, 0.02f, "0.00", () => _s.PanelOpacity, x => _s.PanelOpacity = x, d.PanelOpacity);
    Sl(g, c, "Скорость анимаций", 0.25f, 2f, 0.05f, "0.00", () => _s.UiSpeed, x => _s.UiSpeed = x, d.UiSpeed);
    Sl(g, c, "Время уведомлений", 2f, 10f, 0.5f, "0.0", () => _s.ToastSeconds, x => _s.ToastSeconds = x, d.ToastSeconds);
    Toggle(g, c, "Крупный шрифт", () => _s.BigFont, x => _s.BigFont = x, () => _s.BigFont = d.BigFont);
    Toggle(g, c, "Высокий контраст", () => _s.HighContrast, x => _s.HighContrast = x, () => _s.HighContrast = d.HighContrast);
    Toggle(g, c, "Снижение движения", () => _s.ReducedMotion, x => _s.ReducedMotion = x, () => _s.ReducedMotion = d.ReducedMotion);
    Toggle(g, c, "Подписи звуков", () => _s.SoundCaptions, x => _s.SoundCaptions = x, () => _s.SoundCaptions = d.SoundCaptions);
    Toggle(g, c, "Инверсия оси Y", () => _s.InvertParallaxY, x => _s.InvertParallaxY = x, () => _s.InvertParallaxY = d.InvertParallaxY);
    Toggle(g, c, "Показывать FPS", () => _s.ShowFps, x => _s.ShowFps = x, () => _s.ShowFps = d.ShowFps);
  }

  private void BuildScene()
  {
    var g = Section("Сцена и игра", "scene");
    const string c = "scene";
    var d = new MenuSettings();
    Select(g, c, "Качество фона", new[] { "Низкое", "Среднее", "Высокое" }, () => (int)_s.Quality, i => _s.Quality = (MenuQuality)i, () => _s.Quality = d.Quality);
    Select(g, c, "Сложность по умолчанию", new[] { "История", "Обычный", "Кошмар" }, () => (int)_s.NewGame.Difficulty, i => _s.NewGame.Difficulty = (Difficulty)i, () => _s.NewGame.Difficulty = d.NewGame.Difficulty);
    Select(g, c, "FPS в фоне", new[] { "10", "30", "60" }, () => _s.BackgroundFps switch { 10 => 0, 60 => 2, _ => 1 }, i => _s.BackgroundFps = i switch { 0 => 10, 2 => 60, _ => 30 }, () => _s.BackgroundFps = d.BackgroundFps);
    Toggle(g, c, "Дрейф камеры", () => _s.Drift, x => _s.Drift = x, () => _s.Drift = d.Drift);
    Toggle(g, c, "Проигрывать интро", () => _s.PlayIntro, x => _s.PlayIntro = x, () => _s.PlayIntro = d.PlayIntro);
    Toggle(g, c, "Автопауза при потере фокуса", () => _s.AutoPauseOnFocusLoss, x => _s.AutoPauseOnFocusLoss = x, () => _s.AutoPauseOnFocusLoss = d.AutoPauseOnFocusLoss);
    Toggle(g, c, "Пермасмерть", () => _s.NewGame.Permadeath, x => _s.NewGame.Permadeath = x, () => _s.NewGame.Permadeath = d.NewGame.Permadeath);
    Toggle(g, c, "Ограниченные сохранения", () => _s.NewGame.LimitedSaves, x => _s.NewGame.LimitedSaves = x, () => _s.NewGame.LimitedSaves = d.NewGame.LimitedSaves);
  }

  private void Sl(GridContainer g, string cat, string label, float min, float max, float step, string fmt, Func<float> get, Action<float> set, float def)
  {
    var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    var l = new Label { Text = label, CustomMinimumSize = new Vector2(168, 0) };
    l.AddThemeFontSizeOverride("font_size", 15);
    var val = new Label { CustomMinimumSize = new Vector2(52, 0), HorizontalAlignment = HorizontalAlignment.Right };
    val.AddThemeFontSizeOverride("font_size", 14);
    val.AddThemeColorOverride("font_color", MenuTheme.Accent);
    var sl = new HSlider { MinValue = min, MaxValue = max, Step = step, Value = get(), CustomMinimumSize = new Vector2(110, 18), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
    sl.ValueChanged += x => { if (_syncing) return; set((float)x); _s.Clamp(); val.Text = get().ToString(fmt); Touch(); };
    row.AddChild(l); row.AddChild(sl); row.AddChild(val);
    g.AddChild(row);
    _rows.Add(new Row { Node = row, Search = label.ToLowerInvariant(), Category = cat, Sync = () => { sl.SetValueNoSignal(get()); val.Text = get().ToString(fmt); }, Reset = () => set(def) });
  }

  private static int FpsIndex(int fps) => fps switch { 30 => 1, 60 => 2, 120 => 3, 144 => 4, 240 => 5, _ => 0 };
  private static int FpsValue(int i) => i switch { 1 => 30, 2 => 60, 3 => 120, 4 => 144, 5 => 240, _ => 0 };

  public void Refresh()
  {
    _syncing = true;
    foreach (var r in _rows) r.Sync();
    _syncing = false;
    Filter();
  }

  private void Filter()
  {
    string q = _searchText;
    foreach (var r in _rows)
      r.Node.Visible = q.Length == 0 || r.Search.Contains(q, StringComparison.OrdinalIgnoreCase);
    foreach (var (header, cat) in _headers)
    {
      bool any = q.Length == 0;
      foreach (var r in _rows)
        if (r.Category == cat && r.Node.Visible) { any = true; break; }
      header.Visible = any;
    }
  }
}
