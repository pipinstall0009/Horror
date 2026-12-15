namespace Horror.Ui;

using Godot;
using Horror.Framework;
using Horror.Logic.Options;

/// <summary>
/// Options panel (volumes, sensitivity, display). Visibility follows
/// <see cref="IOptionsRepo.OptionsVisible"/>, so any menu can open it.
/// </summary>
public partial class OptionsMenu : Control
{
  private OptionsRepo _options = null!;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    ProcessMode = ProcessModeEnum.Always;
    Visible = false;

    _options = Bootstrap.Instance.Options;
    BuildUi();

    _options.OptionsVisible.Sync += OnOptionsVisible;
  }

  public override void _ExitTree()
  {
    _options.OptionsVisible.Sync -= OnOptionsVisible;
  }

  private void OnOptionsVisible(bool visible) => Visible = visible;

  private void BuildUi()
  {
    AddChild(Ui.Background(new Color(0f, 0f, 0f, 0.75f)));

    var panel = Ui.Panel();
    var box = Ui.VBox(10);
    panel.AddChild(box);

    box.AddChild(Ui.Label("НАСТРОЙКИ", 40, Ui.AccentColor));
    box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });

    box.AddChild(SliderRow("Общая громкость", 0, 1, 0.01, _options.MasterVolume.Value,
      value => _options.SetMasterVolume((float)value)));
    box.AddChild(SliderRow("Громкость музыки", 0, 1, 0.01, _options.MusicVolume.Value,
      value => _options.SetMusicVolume((float)value)));
    box.AddChild(SliderRow("Громкость эффектов", 0, 1, 0.01, _options.SfxVolume.Value,
      value => _options.SetSfxVolume((float)value)));
    box.AddChild(SliderRow("Чувствительность мыши", 0.2, 3, 0.05, _options.MouseSensitivity.Value,
      value => _options.SetMouseSensitivity((float)value)));

    box.AddChild(ToggleRow("Полный экран", _options.Fullscreen.Value, value => _options.SetFullscreen(value)));
    box.AddChild(ToggleRow("Вертикальная синхронизация", _options.VSync.Value, value => _options.SetVSync(value)));
    box.AddChild(ToggleRow("Показывать FPS", _options.ShowFps.Value, value => _options.SetShowFps(value)));

    box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
    box.AddChild(Ui.Button("Назад", () => _options.SetOptionsVisible(false)));

    AddChild(Ui.Center(panel));
  }

  private static HBoxContainer SliderRow(
    string label,
    double min,
    double max,
    double step,
    double value,
    System.Action<double> onChanged
  )
  {
    var row = new HBoxContainer();
    row.AddThemeConstantOverride("separation", 16);

    var text = Ui.Label(label, 18);
    text.CustomMinimumSize = new Vector2(220, 0);
    row.AddChild(text);
    row.AddChild(Ui.Slider(min, max, step, value, onChanged));

    return row;
  }

  private static HBoxContainer ToggleRow(
    string label,
    bool value,
    System.Action<bool> onChanged
  )
  {
    var row = new HBoxContainer();
    row.AddThemeConstantOverride("separation", 16);

    var text = Ui.Label(label, 18);
    text.CustomMinimumSize = new Vector2(220, 0);
    row.AddChild(text);

    var check = new CheckBox { ButtonPressed = value };
    check.Toggled += pressed => onChanged(pressed);
    row.AddChild(check);

    return row;
  }
}
