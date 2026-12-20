namespace Horror.UI.Menu;

using System.Collections.Frozen;
using System.Collections.Generic;
using Godot;
using Horror.Logic.Menu;

public readonly record struct PaletteDef(Color Bg, Color Surface, Color SurfaceHi, Color Text, Color TextDim, Color Dominant, Color Accent, Color Danger, Color Warn, Color Success, Color Info);

public static class MenuTheme
{
  public const string ArtworkUid = "uid://c7qexwhux2c1s";
  public const string PostShaderUid = "uid://cwrx1mlc6vkxk";
  private static readonly FrozenDictionary<MenuPalette, PaletteDef> Palettes = new Dictionary<MenuPalette, PaletteDef>
  {
    [MenuPalette.Ash] = new(new Color("#0B0E11"), new Color("#161B22"), new Color("#1E2630"), new Color("#E8E3D8"), new Color("#8A9199"), new Color("#3E5C5A"), new Color("#5FA8A0"), new Color("#C1121F"), new Color("#FFB000"), new Color("#7A9E4F"), new Color("#4F7A9E")),
    [MenuPalette.Blood] = new(new Color("#100708"), new Color("#1C0E10"), new Color("#2A1518"), new Color("#F0E4E2"), new Color("#9A8A8A"), new Color("#6E1216"), new Color("#FF2A36"), new Color("#E01020"), new Color("#FF7A18"), new Color("#A8B24A"), new Color("#9A6AD8")),
    [MenuPalette.Rust] = new(new Color("#0E0A06"), new Color("#1A1209"), new Color("#261A0E"), new Color("#EFE3CE"), new Color("#9C8E77"), new Color("#7A4A1E"), new Color("#FF8A1F"), new Color("#D42A16"), new Color("#FFC93C"), new Color("#8FA83E"), new Color("#4E8C8A")),
    [MenuPalette.Cold] = new(new Color("#060B10"), new Color("#0E1620"), new Color("#16222E"), new Color("#DCE8F0"), new Color("#7F929E"), new Color("#1E4A6E"), new Color("#2FA8FF"), new Color("#FF3B4E"), new Color("#FFB000"), new Color("#4FD6A8"), new Color("#6E8CFF")),
    [MenuPalette.Colorblind] = new(new Color("#08090C"), new Color("#14161C"), new Color("#1E222B"), new Color("#F2F2F0"), new Color("#A0A4AC"), new Color("#005F73"), new Color("#FFB703"), new Color("#FB8500"), new Color("#FFD166"), new Color("#118AB2"), new Color("#8338EC"))
  }.ToFrozenDictionary();

  private static PaletteDef _cur = Palettes[MenuPalette.Ash];
  private static bool _contrast;
  private static Color NavigationAccent => Current == MenuPalette.Ash && !_contrast ? new Color("#ffaf42") : Accent;
  public static MenuPalette Current { get; private set; } = MenuPalette.Ash;

  public static void SetPalette(MenuPalette p, bool highContrast = false)
  {
    if (!Palettes.TryGetValue(p, out var def))
    {
      def = Palettes[MenuPalette.Ash];
    }

    _contrast = highContrast;
    if (highContrast)
    {
      def = def with
      {
        Bg = def.Bg.Darkened(0.45f),
        Surface = def.Surface.Lightened(0.06f),
        SurfaceHi = def.SurfaceHi.Lightened(0.14f),
        Text = new Color("#FFFFFF"),
        TextDim = def.TextDim.Lightened(0.35f),
        Accent = def.Accent.Lightened(0.2f),
        Dominant = def.Dominant.Lightened(0.25f)
      };
    }

    _cur = def;
    Current = p;
  }

  public static Color Bg => _cur.Bg;
  public static Color Surface => _cur.Surface;
  public static Color SurfaceHi => _cur.SurfaceHi;
  public static Color Text => _cur.Text;
  public static Color TextDim => _cur.TextDim;
  public static Color Dominant => _cur.Dominant;
  public static Color Accent => _cur.Accent;
  public static Color Danger => _cur.Danger;
  public static Color Warn => _cur.Warn;
  public static Color Success => _cur.Success;
  public static Color Info => _cur.Info;
  public static Color Teal => _cur.Dominant;
  public static Color Red => _cur.Danger;
  public static Color Amber => _cur.Warn;
  public static Color Green => _cur.Success;
  public static Color Blue => _cur.Info;
  public static Color Scrim => new(0, 0, 0, _contrast ? 0.8f : 0.62f);

  public static Theme Build(float scale) => Build(scale, false, 0.94f);

  public static Theme Build(float scale, bool bigFont, float panelOpacity)
  {
    var t = new Theme { DefaultFont = MenuArtwork.Body };
    var fs = scale * (bigFont ? 1.18f : 1f);
    int scaleFont(int n) => Mathf.RoundToInt(n * fs);
    t.DefaultFontSize = scaleFont(17);
    t.SetColor("font_color", "Label", Text);
    t.SetColor("font_color", "Button", Text);
    t.SetColor("font_hover_color", "Button", Text);
    t.SetColor("font_pressed_color", "Button", Accent);
    t.SetColor("font_focus_color", "Button", Text);
    t.SetColor("font_disabled_color", "Button", TextDim with { A = 0.45f });
    t.SetColor("font_color", "LineEdit", Text);
    t.SetColor("caret_color", "LineEdit", Accent);
    t.SetColor("font_placeholder_color", "LineEdit", TextDim);
    t.SetFontSize("font_size", "Button", scaleFont(19));
    t.SetFontSize("font_size", "Label", scaleFont(16));
    t.SetFontSize("font_size", "LineEdit", scaleFont(16));
    t.SetFontSize("font_size", "RichTextLabel", scaleFont(16));
    t.SetConstant("separation", "VBoxContainer", scaleFont(7));
    t.SetConstant("separation", "HBoxContainer", scaleFont(7));

    var normal = Flat(SurfaceHi with { A = 0.82f }, 1, TextDim with { A = 0.25f });
    Pad(normal, scaleFont);
    var hover = Flat(SurfaceHi.Lightened(0.13f), 1, Accent with { A = 0.55f });
    Pad(hover, scaleFont);
    var pressed = Flat(new Color(Accent.R, Accent.G, Accent.B, 0.22f));
    Pad(pressed, scaleFont);
    var disabled = Flat(Bg);
    Pad(disabled, scaleFont);
    t.SetStylebox("normal", "Button", normal);
    t.SetStylebox("hover", "Button", hover);
    t.SetStylebox("pressed", "Button", pressed);
    t.SetStylebox("disabled", "Button", disabled);
    t.SetStylebox("focus", "Button", Flat(Colors.Transparent, 2, Accent));
    AddNavigation(t, scaleFont);

    var panel = Flat(Surface with { A = panelOpacity }, _contrast ? 2 : 1, (_contrast ? Accent : Dominant) with { A = 0.6f });
    panel.ContentMarginLeft = scaleFont(16);
    panel.ContentMarginRight = scaleFont(16);
    panel.ContentMarginTop = scaleFont(12);
    panel.ContentMarginBottom = scaleFont(12);
    panel.CornerRadiusTopLeft = panel.CornerRadiusTopRight = panel.CornerRadiusBottomLeft = panel.CornerRadiusBottomRight = 4;
    t.SetStylebox("panel", "PanelContainer", panel);

    panel.ShadowColor = new Color(0, 0, 0, 0.38f);
    panel.ShadowSize = 14;
    t.SetStylebox("panel", "MenuRule", Flat(TextDim with { A = 0.38f }));

    AddLabel(t, MenuPresentation.Eyebrow, NavigationAccent, scaleFont(13));
    AddLabel(t, MenuPresentation.Muted, TextDim.Lightened(0.16f), scaleFont(15));
    AddLabel(t, MenuPresentation.Heading, Text, scaleFont(31));
    t.SetFont("font", MenuPresentation.Heading, MenuArtwork.Heading);
    AddUtility(t, scaleFont(13));

    var edit = Flat(Bg, 1, Dominant with { A = 0.7f });
    edit.ContentMarginLeft = scaleFont(8);
    edit.ContentMarginRight = scaleFont(8);
    edit.ContentMarginTop = scaleFont(4);
    edit.ContentMarginBottom = scaleFont(4);
    t.SetStylebox("normal", "LineEdit", edit);
    t.SetStylebox("focus", "LineEdit", Flat(Bg, 2, Accent));

    var track = Flat(Bg);
    var grab = Flat(Dominant);
    Round(grab, 3);
    var grabHi = Flat(Accent);
    Round(grabHi, 3);
    t.SetStylebox("scroll", "VScrollBar", track);
    t.SetStylebox("scroll", "HScrollBar", track);
    t.SetStylebox("grabber", "VScrollBar", grab);
    t.SetStylebox("grabber", "HScrollBar", grab);
    t.SetStylebox("grabber_highlight", "VScrollBar", grabHi);
    t.SetStylebox("grabber_highlight", "HScrollBar", grabHi);
    t.SetStylebox("grabber_pressed", "VScrollBar", grabHi);
    t.SetStylebox("grabber_pressed", "HScrollBar", grabHi);

    var slider = Flat(SurfaceHi);
    Round(slider, 2);
    slider.ContentMarginTop = slider.ContentMarginBottom = 2;
    var fill = Flat(Accent);
    Round(fill, 2);
    fill.ContentMarginTop = fill.ContentMarginBottom = 2;
    t.SetStylebox("slider", "HSlider", slider);
    t.SetStylebox("grabber_area", "HSlider", fill);
    t.SetStylebox("grabber_area_highlight", "HSlider", fill);

    var pop = Flat(SurfaceHi, 1, Dominant with { A = 0.7f });
    t.SetStylebox("panel", "PopupPanel", pop);
    t.SetColor("font_color", "PopupMenu", Text);
    t.SetColor("font_hover_color", "PopupMenu", Accent);
    t.SetFontSize("font_size", "PopupMenu", scaleFont(16));
    return t;
  }

  private static void AddLabel(Theme theme, StringName variation, Color color, int size)
  {
    theme.SetTypeVariation(variation, "Label");
    theme.SetColor("font_color", variation, color);
    theme.SetFontSize("font_size", variation, size);
  }

  private static void AddNavigation(Theme theme, System.Func<int, int> scaleFont)
  {
    var passive = new StyleBoxEmpty { ContentMarginLeft = 18, ContentMarginRight = 14 };
    var active = FadeAccent(NavigationAccent, 0.31f);
    var hover = FadeAccent(NavigationAccent, 0.43f);
    foreach (var variation in new[] { MenuPresentation.Navigation, MenuPresentation.Selected, MenuPresentation.Primary })
    {
      theme.SetTypeVariation(variation, "Button");
      theme.SetFont("font", variation, MenuArtwork.Heading);
      theme.SetFontSize("font_size", variation, Mathf.Min(29, scaleFont(23)));
      theme.SetConstant("icon_max_width", variation, 22);
      theme.SetConstant("h_separation", variation, 17);
      theme.SetColor("font_color", variation, variation == MenuPresentation.Navigation ? Text : NavigationAccent);
      theme.SetColor("font_hover_color", variation, NavigationAccent);
      theme.SetColor("icon_normal_color", variation, variation == MenuPresentation.Navigation ? TextDim.Lightened(0.27f) : NavigationAccent);
      theme.SetColor("icon_hover_color", variation, NavigationAccent);
      theme.SetColor("icon_disabled_color", variation, TextDim with { A = 0.34f });
      theme.SetStylebox("normal", variation, variation == MenuPresentation.Navigation ? passive : active);
      theme.SetStylebox("hover", variation, hover);
      theme.SetStylebox("pressed", variation, active);
      theme.SetStylebox("disabled", variation, passive);
    }
  }

  private static StyleBoxTexture FadeAccent(Color tint, float opacity)
  {
    var gradient = new Gradient
    {
      Offsets = [0f, 0.009f, 0.011f, 0.27f, 0.72f, 1f],
      Colors = [tint, tint, tint with { A = opacity }, tint.Darkened(0.26f) with { A = opacity }, tint.Darkened(0.35f) with { A = 0.07f }, tint with { A = 0f }]
    };
    return new StyleBoxTexture
    {
      Texture = new GradientTexture2D { Gradient = gradient, Width = 384, Height = 4 },
      ContentMarginLeft = 18,
      ContentMarginRight = 14,
      ContentMarginTop = 3,
      ContentMarginBottom = 3
    };
  }

  private static void AddUtility(Theme theme, int size)
  {
    const string variation = "MenuUtility";
    theme.SetTypeVariation(variation, "Button");
    theme.SetFontSize("font_size", variation, Mathf.Min(17, size));
    theme.SetConstant("icon_max_width", variation, 21);
    theme.SetConstant("h_separation", variation, 9);
    theme.SetColor("font_hover_color", variation, NavigationAccent);
    theme.SetStylebox("normal", variation, new StyleBoxEmpty { ContentMarginLeft = 5, ContentMarginRight = 5 });
    theme.SetStylebox("hover", variation, new StyleBoxEmpty { ContentMarginLeft = 5, ContentMarginRight = 5 });
  }

  private static void Pad(StyleBoxFlat s, System.Func<int, int> scaleFont)
  {
    s.ContentMarginLeft = scaleFont(12);
    s.ContentMarginRight = scaleFont(12);
    s.ContentMarginTop = scaleFont(6);
    s.ContentMarginBottom = scaleFont(6);
  }
  private static void Round(StyleBoxFlat s, int r) => s.CornerRadiusTopLeft = s.CornerRadiusTopRight = s.CornerRadiusBottomLeft = s.CornerRadiusBottomRight = r;
  private static StyleBoxFlat Flat(Color c, int border = 0, Color? borderColor = null)
    => new() { BgColor = c, BorderWidthLeft = border, BorderWidthRight = border, BorderWidthTop = border, BorderWidthBottom = border, BorderColor = borderColor ?? Colors.Transparent };
}
