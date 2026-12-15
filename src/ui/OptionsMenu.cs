namespace Horror.Ui;

using System;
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

  private HSlider _masterSlider = null!;
  private HSlider _musicSlider = null!;
  private HSlider _sfxSlider = null!;
  private HSlider _sensitivitySlider = null!;
  private CheckBox _fullscreenCheck = null!;
  private CheckBox _vsyncCheck = null!;
  private CheckBox _showFpsCheck = null!;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    ProcessMode = ProcessModeEnum.Always;
    Visible = false;

    _options = Bootstrap.Instance.Options;
    BuildUi();
    SyncControls();

    _options.OptionsVisible.Sync += OnOptionsVisible;
    _options.Changed += SyncControls;
  }

  public override void _ExitTree()
  {
    _options.OptionsVisible.Sync -= OnOptionsVisible;
    _options.Changed -= SyncControls;
  }

  private void OnOptionsVisible(bool visible)
  {
    Visible = visible;
    if (visible)
    {
      SyncControls();
    }
  }

  /// <summary>
  /// Mirrors the repo values into the widgets. Uses no-signal setters so the
  /// update never echoes back into the repo (e.g. when fullscreen is toggled
  /// from the console or options are changed by another system).
  /// </summary>
  private void SyncControls()
  {
    _masterSlider.SetValueNoSignal(_options.MasterVolume.Value);
    _musicSlider.SetValueNoSignal(_options.MusicVolume.Value);
    _sfxSlider.SetValueNoSignal(_options.SfxVolume.Value);
    _sensitivitySlider.SetValueNoSignal(_options.MouseSensitivity.Value);

    _fullscreenCheck.SetPressedNoSignal(_options.Fullscreen.Value);
    _vsyncCheck.SetPressedNoSignal(_options.VSync.Value);
    _showFpsCheck.SetPressedNoSignal(_options.ShowFps.Value);
  }

  private void BuildUi()
  {
    AddChild(Ui.Background(new Color(0f, 0f, 0f, 0.75f)));

    var panel = Ui.Panel();
    var box = Ui.VBox(10);
    panel.AddChild(box);

    box.AddChild(Ui.Label("НАСТРОЙКИ", 40, Ui.AccentColor));
    box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });

    _masterSlider = SliderRow(box, "Общая громкость", 0, 1, 0.01, _options.MasterVolume.Value,
      value => _options.SetMasterVolume((float)value));
    _musicSlider = SliderRow(box, "Громкость музыки", 0, 1, 0.01, _options.MusicVolume.Value,
      value => _options.SetMusicVolume((float)value));
    _sfxSlider = SliderRow(box, "Громкость эффектов", 0, 1, 0.01, _options.SfxVolume.Value,
      value => _options.SetSfxVolume((float)value));
    _sensitivitySlider = SliderRow(box, "Чувствительность мыши", 0.2, 3, 0.05, _options.MouseSensitivity.Value,
      value => _options.SetMouseSensitivity((float)value));

    _fullscreenCheck = ToggleRow(box, "Полный экран", _options.Fullscreen.Value,
      value => _options.SetFullscreen(value));
    _vsyncCheck = ToggleRow(box, "Вертикальная синхронизация", _options.VSync.Value,
      value => _options.SetVSync(value));
    _showFpsCheck = ToggleRow(box, "Показывать FPS", _options.ShowFps.Value,
      value => _options.SetShowFps(value));

    box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
    box.AddChild(Ui.Button("Назад", () => _options.SetOptionsVisible(false)));

    AddChild(Ui.Center(panel));
  }

  private static HSlider SliderRow(
    VBoxContainer parent,
    string label,
    double min,
    double max,
    double step,
    double value,
    Action<double> onChanged
  )
  {
    var row = new HBoxContainer();
    row.AddThemeConstantOverride("separation", 16);

    var text = Ui.Label(label, 18);
    text.CustomMinimumSize = new Vector2(220, 0);
    row.AddChild(text);
    var slider = Ui.Slider(min, max, step, value, onChanged);
    row.AddChild(slider);
    parent.AddChild(row);

    return slider;
  }

  private static CheckBox ToggleRow(
    VBoxContainer parent,
    string label,
    bool value,
    Action<bool> onChanged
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
    parent.AddChild(row);

    return check;
  }
}
