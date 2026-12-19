namespace Horror.Ui;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Framework;
using Horror.Logic.Options;

/// <summary>
/// Options panel with tabs: video, audio, controls (key rebinding) and
/// gameplay. Visibility follows <see cref="IOptionsRepo.OptionsVisible"/>, so
/// any menu can open it.
/// </summary>
public partial class OptionsMenu : Control
{
  private OptionsRepo _options = null!;
  private InputBindingStore _bindings = null!;

  // Video tab
  private HSlider _fovSlider = null!;
  private CheckBox _fullscreenCheck = null!;
  private CheckBox _vsyncCheck = null!;
  private CheckBox _showFpsCheck = null!;

  // Audio tab
  private HSlider _masterSlider = null!;
  private HSlider _musicSlider = null!;
  private HSlider _sfxSlider = null!;
  private HSlider _ambienceSlider = null!;

  // Controls tab
  private HSlider _sensitivitySlider = null!;
  private CheckBox _invertYCheck = null!;
  private readonly Dictionary<string, Button> _rebindButtons = new();

  // Gameplay tab
  private CheckBox _headBobCheck = null!;
  private CheckBox _screenShakeCheck = null!;
  private CheckBox _showHudCheck = null!;
  private CheckBox _spawnEnemiesCheck = null!;
  private OptionButton _difficultyButton = null!;

  // Rebinding state: the action currently waiting for a key press.
  private string? _rebindingAction;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    ProcessMode = ProcessModeEnum.Always;
    Visible = false;

    _options = Bootstrap.Instance.Options;
    _bindings = Bootstrap.Instance.InputBindings;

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
  /// Captures the next key press while rebinding. Consumes the event so the
  /// game does not react to it.
  /// </summary>
  public override void _UnhandledInput(InputEvent @event)
  {
    if (_rebindingAction is null || @event is not InputEventKey key || !key.Pressed || key.Echo)
    {
      return;
    }

    // Escape cancels the rebinding request.
    if (key.PhysicalKeycode == Key.Escape)
    {
      _rebindingAction = null;
      SyncControls();
      GetViewport().SetInputAsHandled();
      return;
    }

    _bindings.Rebind(_rebindingAction, key.PhysicalKeycode);
    _rebindingAction = null;
    SyncControls();
    GetViewport().SetInputAsHandled();
  }

  /// <summary>
  /// Mirrors the repo values into the widgets. Uses no-signal setters so the
  /// update never echoes back into the repo (e.g. when fullscreen is toggled
  /// from the console or options are changed by another system).
  /// </summary>
  private void SyncControls()
  {
    _fovSlider.SetValueNoSignal(_options.FieldOfView.Value);
    _fullscreenCheck.SetPressedNoSignal(_options.Fullscreen.Value);
    _vsyncCheck.SetPressedNoSignal(_options.VSync.Value);
    _showFpsCheck.SetPressedNoSignal(_options.ShowFps.Value);

    _masterSlider.SetValueNoSignal(_options.MasterVolume.Value);
    _musicSlider.SetValueNoSignal(_options.MusicVolume.Value);
    _sfxSlider.SetValueNoSignal(_options.SfxVolume.Value);
    _ambienceSlider.SetValueNoSignal(_options.AmbienceVolume.Value);

    _sensitivitySlider.SetValueNoSignal(_options.MouseSensitivity.Value);
    _invertYCheck.SetPressedNoSignal(_options.InvertYAxis.Value);

    _headBobCheck.SetPressedNoSignal(_options.HeadBob.Value);
    _screenShakeCheck.SetPressedNoSignal(_options.ScreenShake.Value);
    _showHudCheck.SetPressedNoSignal(_options.ShowHud.Value);
    _spawnEnemiesCheck.SetPressedNoSignal(_options.SpawnEnemies.Value);
    _difficultyButton.Select(_options.Difficulty.Value);

    foreach (var (action, button) in _rebindButtons)
    {
      button.Text = _rebindingAction == action
        ? "Нажмите клавишу…"
        : DescribeKey(_bindings.GetBoundKey(action));
    }
  }

  private static string DescribeKey(Key? key)
    => key is { } bound ? bound.ToString() : "—";

  private void BuildUi()
  {
    AddChild(Ui.Background(new Color(0f, 0f, 0f, 0.75f)));

    var panel = Ui.Panel();
    panel.CustomMinimumSize = new Vector2(720, 0);
    var box = Ui.VBox(10);
    panel.AddChild(box);

    box.AddChild(Ui.Label("НАСТРОЙКИ", 40, Ui.AccentColor));

    var tabs = new TabContainer
    {
      CustomMinimumSize = new Vector2(640, 480),
    };
    box.AddChild(tabs);

    tabs.AddChild(BuildVideoTab());
    tabs.AddChild(BuildAudioTab());
    tabs.AddChild(BuildControlsTab());
    tabs.AddChild(BuildGameplayTab());

    box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
    box.AddChild(Ui.Button("Назад", () => _options.SetOptionsVisible(false)));

    AddChild(Ui.Center(panel));
  }

  private ScrollContainer BuildVideoTab()
  {
    var box = Ui.VBox(12);

    _fovSlider = SliderRow(box, "Угол обзора", 60, 110, 1, _options.FieldOfView.Value,
      value => _options.SetFieldOfView((float)value));
    _fullscreenCheck = ToggleRow(box, "Полный экран", _options.Fullscreen.Value,
      value => _options.SetFullscreen(value));
    _vsyncCheck = ToggleRow(box, "Вертикальная синхронизация", _options.VSync.Value,
      value => _options.SetVSync(value));
    _showFpsCheck = ToggleRow(box, "Показывать FPS", _options.ShowFps.Value,
      value => _options.SetShowFps(value));

    return WrapScroll(box, "Видео");
  }

  private ScrollContainer BuildAudioTab()
  {
    var box = Ui.VBox(12);

    _masterSlider = SliderRow(box, "Общая громкость", 0, 1, 0.01, _options.MasterVolume.Value,
      value => _options.SetMasterVolume((float)value));
    _musicSlider = SliderRow(box, "Громкость музыки", 0, 1, 0.01, _options.MusicVolume.Value,
      value => _options.SetMusicVolume((float)value));
    _sfxSlider = SliderRow(box, "Громкость эффектов", 0, 1, 0.01, _options.SfxVolume.Value,
      value => _options.SetSfxVolume((float)value));
    _ambienceSlider = SliderRow(box, "Громкость обстановки", 0, 1, 0.01, _options.AmbienceVolume.Value,
      value => _options.SetAmbienceVolume((float)value));

    return WrapScroll(box, "Аудио");
  }

  private ScrollContainer BuildControlsTab()
  {
    var box = Ui.VBox(12);

    _sensitivitySlider = SliderRow(box, "Чувствительность мыши", 0.2, 3, 0.05,
      _options.MouseSensitivity.Value, value => _options.SetMouseSensitivity((float)value));
    _invertYCheck = ToggleRow(box, "Инвертировать ось Y", _options.InvertYAxis.Value,
      value => _options.SetInvertYAxis(value));

    box.AddChild(Ui.Label("Клавиши", 20, Ui.AccentColor));

    var labels = new Dictionary<string, string>
    {
      ["move_forward"] = "Вперёд",
      ["move_back"] = "Назад",
      ["move_left"] = "Влево",
      ["move_right"] = "Вправо",
      ["jump"] = "Прыжок",
      ["sprint"] = "Бег",
      ["crouch"] = "Присесть",
      ["interact"] = "Взаимодействие",
      ["flashlight"] = "Фонарь",
      ["reload"] = "Перезарядка",
      ["melee"] = "Быстрый удар",
      ["heavy"] = "Тяжёлая атака",
      ["weapon_next"] = "Сменить оружие",
    };

    foreach (var action in InputBindingStore.RebindableActions)
    {
      // Fall back to the raw action name so adding a rebindable action without a
      // translation here can never break the menu.
      var label = labels.TryGetValue(action, out var translated) ? translated : action;
      var button = new Button
      {
        CustomMinimumSize = new Vector2(180, 40),
        Text = DescribeKey(_bindings.GetBoundKey(action)),
      };

      var captured = action;
      button.Pressed += () =>
      {
        _rebindingAction = captured;
        SyncControls();
      };

      var row = new HBoxContainer();
      row.AddThemeConstantOverride("separation", 16);
      var text = Ui.Label(label, 18);
      text.CustomMinimumSize = new Vector2(220, 0);
      row.AddChild(text);
      row.AddChild(button);
      box.AddChild(row);

      _rebindButtons[action] = button;
    }

    var resetRow = new HBoxContainer();
    resetRow.AddThemeConstantOverride("separation", 16);
    resetRow.AddChild(Ui.Button("Сбросить управление по умолчанию", () =>
    {
      _rebindingAction = null;
      _bindings.ResetAll();
      SyncControls();
    }, 16));
    box.AddChild(resetRow);

    return WrapScroll(box, "Управление");
  }

  private ScrollContainer BuildGameplayTab()
  {
    var box = Ui.VBox(12);

    var difficultyRow = new HBoxContainer();
    difficultyRow.AddThemeConstantOverride("separation", 16);
    var difficultyText = Ui.Label("Сложность", 18);
    difficultyText.CustomMinimumSize = new Vector2(220, 0);
    difficultyRow.AddChild(difficultyText);

    _difficultyButton = new OptionButton { CustomMinimumSize = new Vector2(180, 40) };
    _difficultyButton.AddItem("Лёгкая");
    _difficultyButton.AddItem("Обычная");
    _difficultyButton.AddItem("Тяжёлая");
    _difficultyButton.ItemSelected += index => _options.SetDifficulty((int)index);
    difficultyRow.AddChild(_difficultyButton);
    box.AddChild(difficultyRow);

    _headBobCheck = ToggleRow(box, "Покачивание камеры", _options.HeadBob.Value,
      value => _options.SetHeadBob(value));
    _screenShakeCheck = ToggleRow(box, "Тряска камеры", _options.ScreenShake.Value,
      value => _options.SetScreenShake(value));
    _showHudCheck = ToggleRow(box, "Показывать HUD", _options.ShowHud.Value,
      value => _options.SetShowHud(value));
    _spawnEnemiesCheck = ToggleRow(box, "Враги в уровне", _options.SpawnEnemies.Value,
      value => _options.SetSpawnEnemies(value));

    return WrapScroll(box, "Геймплей");
  }

  /// <summary>
  /// Wraps a tab's content in a scroll container. The container's node name is
  /// used as the tab title, so it must be the human readable label.
  /// </summary>
  private static ScrollContainer WrapScroll(Control content, string title)
  {
    content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
    var scroll = new ScrollContainer
    {
      Name = title,
      HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
      VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
    };
    scroll.AddChild(content);
    return scroll;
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
