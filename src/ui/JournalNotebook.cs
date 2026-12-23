namespace Horror.UI;

using System;
using Godot;
using Horror.Framework;
using Horror.Gameplay.Interaction;

internal sealed partial class JournalNotebook : Control
{
  private const string Artwork = "res://assets/ui/narrative/journal-notebook.png";
  private static readonly Color Ink = new("272d2c");
  private static readonly Color Graphite = new("4c5045");
  private static readonly Color Rule = new("71624a");
  private readonly ScrollContainer _scroll;
  private readonly Label _title;
  private readonly Label _text;
  private readonly Label _page;
  private readonly Button _history;
  private readonly Button _notes;
  private readonly Button _reflect;
  private readonly Button _close;
  private readonly Button _previous;
  private readonly Button _next;
  private Tween? _opening;

  public JournalNotebook(Action<bool> selectSection, Action<int> turnPage, Action close, Action reflect)
  {
    Name = "JournalNotebook";
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    MouseFilter = MouseFilterEnum.Ignore;
    Hide();

    var frame = new AspectRatioContainer
    {
      Ratio = 940f / 1280f,
      AlignmentHorizontal = AspectRatioContainer.AlignmentMode.End,
      MouseFilter = MouseFilterEnum.Ignore
    };
    AddChild(frame);
    Place(frame, 0.48f, 0.04f, 0.985f, 0.965f);
    var book = new TextureRect
    {
      Texture = GD.Load<Texture2D>(Artwork) ?? throw new InvalidOperationException($"Missing {Artwork}"),
      ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
      MouseFilter = MouseFilterEnum.Stop
    };
    frame.AddChild(book);

    var layout = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
    layout.AddThemeConstantOverride("separation", 14);
    book.AddChild(layout);
    Place(layout, 0.218f, 0.094f, 0.91f, 0.9f);

    var header = Row();
    layout.AddChild(header);
    var heading = Caption("ЛИЧНЫЙ ЖУРНАЛ", 24, Ink);
    heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
    header.AddChild(heading);
    _close = Command("", close);
    header.AddChild(_close);
    var tabs = Row();
    layout.AddChild(tabs);
    _history = Command("Разговоры", () => selectSection(true));
    _notes = Command("Заметки", () => selectSection(false));
    tabs.AddChild(_history);
    tabs.AddChild(_notes);

    _title = Caption("", 30, Ink);
    _title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    layout.AddChild(_title);

    _scroll = new ScrollContainer
    {
      HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
      SizeFlagsVertical = SizeFlags.ExpandFill
    };
    layout.AddChild(_scroll);
    _text = Caption("", 23, Ink);
    _text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
    _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    _text.AddThemeConstantOverride("line_spacing", 10);
    _scroll.AddChild(_text);

    _reflect = Command("", reflect);
    _reflect.Hide();
    layout.AddChild(_reflect);
    var footer = Row();
    layout.AddChild(footer);
    _previous = Command("‹  Назад", () => turnPage(-1));
    _next = Command("Дальше  ›", () => turnPage(1));
    _page = Caption("", 17, Graphite);
    _page.HorizontalAlignment = HorizontalAlignment.Center;
    _page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
    footer.AddChild(_previous);
    footer.AddChild(_page);
    footer.AddChild(_next);
  }

  public void OfferReflection(string? prompt)
  {
    _reflect.Visible = prompt is not null;
    _reflect.Text = prompt ?? "";
  }

  public void Present(bool history, string title, string text, int index, int count)
  {
    _close.Text = $"Закрыть  {InputPrompt.KeyName(InputBindingStore.Journal)}";
    var opening = !Visible;
    Show();
    _title.Text = title;
    if (_text.Text != text)
    {
      _text.Text = text;
      _scroll.ScrollVertical = 0;
    }
    _page.Text = count == 0 ? "Нет записей" : $"{index + 1} / {count}";
    _previous.Disabled = index <= 0;
    _next.Disabled = index + 1 >= count;
    ApplyStyle(_history, history);
    ApplyStyle(_notes, !history);
    if (opening)
    {
      _opening?.Kill();
      Modulate = new Color(1, 1, 1, 0);
      _opening = CreateTween();
      _opening.TweenProperty(this, "modulate", Colors.White, 0.17);
      (history ? _history : _notes).GrabFocus();
    }
    else if ((_previous.Disabled && _previous.HasFocus()) || (_next.Disabled && _next.HasFocus()))
    {
      (history ? _history : _notes).GrabFocus();
    }
  }

  private static void Place(Control control, float left, float top, float right, float bottom)
  {
    control.SetAnchor(Side.Left, left);
    control.SetAnchor(Side.Top, top);
    control.SetAnchor(Side.Right, right);
    control.SetAnchor(Side.Bottom, bottom);
    control.OffsetLeft = control.OffsetRight = control.OffsetTop = control.OffsetBottom = 0;
  }

  private static HBoxContainer Row()
  {
    var row = new HBoxContainer();
    row.AddThemeConstantOverride("separation", 12);
    return row;
  }

  private static Label Caption(string text, int size, Color color)
  {
    var label = new Label { Text = text };
    label.AddThemeColorOverride("font_color", color);
    label.AddThemeFontSizeOverride("font_size", size);
    return label;
  }

  private static Button Command(string text, Action action)
  {
    var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 39) };
    button.AddThemeFontSizeOverride("font_size", 18);
    foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
    {
      button.AddThemeColorOverride(state, Ink);
    }
    button.AddThemeColorOverride("font_disabled_color", new Color("77766c"));
    ApplyStyle(button, false);
    button.AddThemeStyleboxOverride("hover", ButtonSurface(new Color("9d80563a"), 1));
    button.AddThemeStyleboxOverride("pressed", ButtonSurface(new Color("9d805660"), 2));
    button.AddThemeStyleboxOverride("focus", ButtonSurface(Colors.Transparent, 1));
    button.AddThemeStyleboxOverride("disabled", ButtonSurface(Colors.Transparent, 0));
    button.Pressed += action;
    return button;
  }

  private static void ApplyStyle(Button button, bool selected) =>
    button.AddThemeStyleboxOverride("normal", ButtonSurface(selected ? new Color("ab8d5744") : Colors.Transparent, selected ? 2 : 0));

  private static StyleBoxFlat ButtonSurface(Color fill, int underline) => new()
  {
    BgColor = fill,
    BorderColor = Rule,
    BorderWidthBottom = underline,
    ContentMarginLeft = 12,
    ContentMarginRight = 12
  };
}
