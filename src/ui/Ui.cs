namespace Horror.Ui;

using System;
using Godot;

/// <summary>Small helpers that keep the code-built menus consistent.</summary>
internal static class Ui
{
  public static readonly Color TextColor = new(0.86f, 0.86f, 0.9f);
  public static readonly Color AccentColor = new(0.72f, 0.15f, 0.15f);
  public static readonly Color PanelColor = new(0.05f, 0.05f, 0.07f, 0.92f);

  public static ColorRect Background(Color color)
  {
    var rect = new ColorRect
    {
      Color = color,
      MouseFilter = Control.MouseFilterEnum.Stop,
    };
    rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    return rect;
  }

  public static Label Label(string text, int fontSize = 18, Color? color = null)
  {
    var label = new Label { Text = text };
    label.AddThemeFontSizeOverride("font_size", fontSize);
    label.AddThemeColorOverride("font_color", color ?? TextColor);
    return label;
  }

  public static Button Button(string text, Action onPressed, int fontSize = 22)
  {
    var button = new Button
    {
      Text = text,
      CustomMinimumSize = new Vector2(320, 52),
      FocusMode = Control.FocusModeEnum.All,
    };
    button.AddThemeFontSizeOverride("font_size", fontSize);
    button.Pressed += onPressed;
    return button;
  }

  public static PanelContainer Panel()
  {
    var panel = new PanelContainer();
    var style = new StyleBoxFlat
    {
      BgColor = PanelColor,
      ContentMarginLeft = 32,
      ContentMarginRight = 32,
      ContentMarginTop = 24,
      ContentMarginBottom = 24,
      CornerRadiusTopLeft = 6,
      CornerRadiusTopRight = 6,
      CornerRadiusBottomLeft = 6,
      CornerRadiusBottomRight = 6,
    };
    panel.AddThemeStyleboxOverride("panel", style);
    return panel;
  }

  public static VBoxContainer VBox(int separation = 12)
  {
    var box = new VBoxContainer();
    box.AddThemeConstantOverride("separation", separation);
    return box;
  }

  public static Control Center(Control content)
  {
    var center = new CenterContainer();
    center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    center.AddChild(content);
    return center;
  }

  public static HSlider Slider(
    double min,
    double max,
    double step,
    double value,
    Action<double> onChanged
  )
  {
    var slider = new HSlider
    {
      MinValue = min,
      MaxValue = max,
      Step = step,
      Value = value,
      CustomMinimumSize = new Vector2(260, 24),
    };
    slider.ValueChanged += value => onChanged(value);
    return slider;
  }
}
