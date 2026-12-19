namespace Horror.UI.Menu;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Logic.Menu;

// Permanently visible control region for the diorama. Every control applies live; reset / randomize / export included.
public partial class AtmosphereDirector : PanelContainer
{
  private sealed class Cell
  {
    public HSlider Slider = null!;
    public Label Value = null!;
    public Func<MenuAtmosphere, float> Get = null!;
    public Action<MenuAtmosphere, float> Set = null!;
    public string Format = "0.00";
  }

  private MenuSettings _s = null!;
  private readonly List<Cell> _cells = new();
  private OptionButton _palette = null!;
  private bool _syncing;

  public event Action? Changed;
  public event Action? Applied;
  public event Action<string>? SoundRequested;
  public event Action? ExportFrameRequested;
  public event Action? ExportPresetRequested;

  public void Setup(MenuSettings settings)
  {
    _s = settings;
    CustomMinimumSize = new Vector2(1152, 170);
    var v = new VBoxContainer();
    v.AddThemeConstantOverride("separation", 6);
    AddChild(v);

    var head = new HBoxContainer();
    head.AddThemeConstantOverride("separation", 10);
    var title = new Label { Text = "АТМОСФЕРА", SizeFlagsHorizontal = SizeFlags.ExpandFill };
    title.AddThemeFontSizeOverride("font_size", 19);
    title.AddThemeColorOverride("font_color", MenuTheme.Warn);
    head.AddChild(title);

    _palette = new OptionButton { CustomMinimumSize = new Vector2(160, 0) };
    _palette.AddItem("Пепел");
    _palette.AddItem("Кровь");
    _palette.AddItem("Ржавчина");
    _palette.AddItem("Холод");
    _palette.AddItem("Дальтоник");
    _palette.Selected = (int)_s.Atmosphere.Palette;
    _palette.ItemSelected += i =>
    {
      if (_syncing)
      {
        return;
      }

      _s.Atmosphere.Palette = (MenuPalette)i;
      SoundRequested?.Invoke("menu_select");
      Changed?.Invoke();
      Applied?.Invoke();
    };
    head.AddChild(_palette);

    head.AddChild(Action("Сброс", () => { _s.Atmosphere.Reset(); Refresh(); SoundRequested?.Invoke("menu_back"); Changed?.Invoke(); Applied?.Invoke(); }));
    head.AddChild(Action("Случайно", () => { _s.Atmosphere.Randomize((uint)DateTime.UtcNow.Ticks); Refresh(); SoundRequested?.Invoke("menu_open"); Changed?.Invoke(); Applied?.Invoke(); }));
    head.AddChild(Action("Кадр PNG", () => { SoundRequested?.Invoke("menu_select"); ExportFrameRequested?.Invoke(); }));
    head.AddChild(Action("Пресет JSON", () => { SoundRequested?.Invoke("menu_select"); ExportPresetRequested?.Invoke(); }));
    v.AddChild(head);

    var grid = new GridContainer { Columns = 5 };
    grid.AddThemeConstantOverride("h_separation", 14);
    grid.AddThemeConstantOverride("v_separation", 4);
    v.AddChild(grid);

    AddCell(grid, "Туман", 0, 0.15, 0.001, "0.000", a => a.Fog, (a, x) => a.Fog = x);
    AddCell(grid, "Лампа", 0, 5, 0.05, "0.00", a => a.Lamp, (a, x) => a.Lamp = x);
    AddCell(grid, "Мерцание", 0, 1, 0.01, "0.00", a => a.Flicker, (a, x) => a.Flicker = x);
    AddCell(grid, "Пыль", 0, 1024, 32, "0", a => a.Dust, (a, x) => a.Dust = (int)x);
    AddCell(grid, "Дрейф", 0, 2.5, 0.05, "0.00", a => a.DriftSpeed, (a, x) => a.DriftSpeed = x);
    AddCell(grid, "Параллакс", 0, 2, 0.05, "0.00", a => a.Parallax, (a, x) => a.Parallax = x);
    AddCell(grid, "Зерно", 0, 0.2, 0.002, "0.000", a => a.Grain, (a, x) => a.Grain = x);
    AddCell(grid, "Виньетка", 0, 1, 0.01, "0.00", a => a.Vignette, (a, x) => a.Vignette = x);
    AddCell(grid, "Аберрация", 0, 0.006, 0.0001, "0.0000", a => a.Aberration, (a, x) => a.Aberration = x);
    AddCell(grid, "Экспозиция", 0.5f, 1.6f, 0.01, "0.00", a => a.Exposure, (a, x) => a.Exposure = x);

    Refresh();
  }

  private static Button Action(string text, Action on)
  {
    var b = new Button { Text = text, FocusMode = FocusModeEnum.None };
    b.AddThemeFontSizeOverride("font_size", 14);
    b.Pressed += on;
    return b;
  }

  private void AddCell(GridContainer grid, string name, double min, double max, double step, string fmt, Func<MenuAtmosphere, float> get, Action<MenuAtmosphere, float> set)
  {
    var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    box.AddThemeConstantOverride("separation", 1);
    var row = new HBoxContainer();
    var lbl = new Label { Text = name, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    lbl.AddThemeFontSizeOverride("font_size", 13);
    lbl.AddThemeColorOverride("font_color", MenuTheme.TextDim);
    var val = new Label();
    val.AddThemeFontSizeOverride("font_size", 13);
    val.AddThemeColorOverride("font_color", MenuTheme.Accent);
    row.AddChild(lbl);
    row.AddChild(val);
    box.AddChild(row);
    var sl = new HSlider { MinValue = min, MaxValue = max, Step = step, CustomMinimumSize = new Vector2(0, 14), SizeFlagsHorizontal = SizeFlags.ExpandFill };
    var cell = new Cell { Slider = sl, Value = val, Get = get, Set = set, Format = fmt };
    sl.ValueChanged += x =>
    {
      if (_syncing)
      {
        return;
      }

      set(_s.Atmosphere, (float)x);
      _s.Atmosphere.Clamp();
      val.Text = get(_s.Atmosphere).ToString(fmt, System.Globalization.CultureInfo.CurrentCulture);
      Changed?.Invoke();
      Applied?.Invoke();
    };
    box.AddChild(sl);
    grid.AddChild(box);
    _cells.Add(cell);
  }

  public void Refresh()
  {
    _syncing = true;
    foreach (var c in _cells)
    {
      var v = c.Get(_s.Atmosphere);
      c.Slider.SetValueNoSignal(v);
      c.Value.Text = v.ToString(c.Format, System.Globalization.CultureInfo.CurrentCulture);
    }
    _palette.Select((int)_s.Atmosphere.Palette);
    _syncing = false;
  }
}
