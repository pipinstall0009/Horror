namespace Horror.UI.Menu;

using Godot;

internal static class MenuPresentation
{
  public static readonly StringName Navigation = "MenuNavigation";
  public static readonly StringName Selected = "MenuNavigationSelected";
  public static readonly StringName Primary = "MenuPrimary";
  public static readonly StringName Eyebrow = "MenuEyebrow";
  public static readonly StringName Muted = "MenuMuted";
  public static readonly StringName Heading = "MenuHeading";

  public static Label Text(string text, StringName style) => new() { Text = text, ThemeTypeVariation = style };

  public static T Place<T>(Control parent, T child, float x, float y, float width = 0f, float height = 0f) where T : Control
  {
    child.Position = new Vector2(x, y);
    child.CustomMinimumSize = new Vector2(width, height);
    parent.AddChild(child);
    return child;
  }

  public static Button NavButton(string title, Button.FocusModeEnum focusMode = Button.FocusModeEnum.None) => new()
  {
    Text = title,
    Alignment = HorizontalAlignment.Left,
    FocusMode = focusMode,
    ThemeTypeVariation = Navigation,
    CustomMinimumSize = new Vector2(322, 44),
    MouseDefaultCursorShape = Control.CursorShape.PointingHand
  };

  public static Button NavButton(string title, MenuIcon icon)
  {
    var button = NavButton(title.ToUpperInvariant());
    button.Icon = MenuArtwork.Icon(icon);
    return button;
  }

  public static Button Utility(string title, MenuIcon icon)
    => new()
    {
      Text = title,
      Icon = MenuArtwork.Icon(icon),
      Alignment = HorizontalAlignment.Left,
      ThemeTypeVariation = "MenuUtility",
      MouseDefaultCursorShape = Control.CursorShape.PointingHand
    };

  public static void Select(Button button, bool selected)
    => button.ThemeTypeVariation = selected ? Selected : Navigation;

  public static PanelContainer Panel(Control stage, string title, string subtitle, Vector2 position, Vector2 size)
  {
    var panel = Place(stage, new PanelContainer { Visible = false }, position.X, position.Y, size.X, size.Y);
    var body = new VBoxContainer();
    body.AddThemeConstantOverride("separation", 13);
    body.AddChild(Text(title, Heading));
    if (subtitle.Length > 0)
    {
      body.AddChild(Text(subtitle, Muted));
    }

    panel.AddChild(body);
    return panel;
  }

  public static Label Wordmark(string title, int size, int tracking)
  {
    var font = new FontVariation { BaseFont = MenuArtwork.Title, SpacingGlyph = tracking };
    var label = new Label { Text = title };
    label.AddThemeFontOverride("font", font);
    label.AddThemeFontSizeOverride("font_size", size);
    label.Material = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>("res://src/ui/menu/menu_title.gdshader") };
    return label;
  }

  public static void ControlsHint(Control stage)
  {
    var hint = Text("↑ ↓  Выбор      Enter  Подтвердить      Esc  Назад", Muted);
    hint.AddThemeFontSizeOverride("font_size", 15);
    Place(stage, hint, 79, 663, 440);
  }

  public static void Rule(Control parent, float x, float y, float width, float height = 1f)
  {
    var border = new Panel { ThemeTypeVariation = "MenuRule", MouseFilter = Control.MouseFilterEnum.Ignore };
    Place(parent, border, x, y, width, height);
  }

  public static VBoxContainer Card(Control stage, float x, float y, float width)
  {
    var panel = Place(stage, new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, x, y, width);
    var body = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
    panel.AddChild(body);
    return body;
  }
}
