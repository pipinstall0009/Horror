namespace Horror.UI.Menu;

using System;
using Godot;
using Horror.Logic.Menu;

// Skippable boot cinematic: studio card, title assembly, film burn. Drives off the pure IntroTimeline.
public partial class BootIntro : CanvasLayer
{
  private IntroTimeline _tl = null!;
  private MenuSoundBank _sound = null!;
  private Label _studio = null!;
  private HBoxContainer _title = null!;
  private ColorRect _rule = null!, _burn = null!;
  private Label _hint = null!;
  private bool _stung;
  public event Action? Completed;

  public void Setup(MenuSoundBank sound, bool includeStudio)
  {
    _sound = sound;
    _tl = new IntroTimeline(includeStudio);
  }

  public override void _Ready()
  {
    if (_tl is null || _sound is null)
    {
      GD.PushError("BootIntro.Setup() must be called before adding the intro to the scene tree.");
      CallDeferred(Node.MethodName.QueueFree);
      return;
    }

    Layer = 90;
    ProcessMode = ProcessModeEnum.Always;

    var bg = new ColorRect { Color = MenuTheme.Bg, MouseFilter = Control.MouseFilterEnum.Stop };
    bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
    AddChild(bg);
    MoveChild(bg, 0);

    _studio = new Label { Text = "PIPINSTALL0009", HorizontalAlignment = HorizontalAlignment.Center, Modulate = Colors.Transparent };
    _studio.AddThemeFontSizeOverride("font_size", 26);
    _studio.AddThemeColorOverride("font_color", MenuTheme.TextDim);
    _studio.AnchorLeft = _studio.AnchorRight = _studio.AnchorTop = _studio.AnchorBottom = 0.5f;
    _studio.OffsetLeft = -300;
    _studio.OffsetRight = 300;
    _studio.OffsetTop = -20;
    _studio.OffsetBottom = 20;
    AddChild(_studio);

    _title = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Modulate = Colors.Transparent };
    _title.AddThemeConstantOverride("separation", 8);
    _title.AnchorLeft = _title.AnchorRight = _title.AnchorTop = _title.AnchorBottom = 0.5f;
    _title.OffsetLeft = -400;
    _title.OffsetRight = 400;
    _title.OffsetTop = -70;
    _title.OffsetBottom = 40;
    foreach (var c in "HORROR")
    {
      var l = new Label { Text = c.ToString(), PivotOffset = new Vector2(30, 50) };
      l.AddThemeFontSizeOverride("font_size", 96);
      l.AddThemeColorOverride("font_color", MenuTheme.Text);
      _title.AddChild(l);
    }
    AddChild(_title);

    _rule = new ColorRect { Color = MenuTheme.Red, CustomMinimumSize = new Vector2(0, 3) };
    _rule.AnchorLeft = _rule.AnchorRight = _rule.AnchorTop = _rule.AnchorBottom = 0.5f;
    _rule.OffsetLeft = 0;
    _rule.OffsetRight = 0;
    _rule.OffsetTop = 52;
    _rule.OffsetBottom = 55;
    AddChild(_rule);

    _burn = new ColorRect { Color = new Color(1f, 0.96f, 0.9f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
    _burn.SetAnchorsPreset(Control.LayoutPreset.FullRect);
    AddChild(_burn);

    _hint = new Label { Text = "Любая клавиша — пропустить", HorizontalAlignment = HorizontalAlignment.Center };
    _hint.AddThemeFontSizeOverride("font_size", 15);
    _hint.AddThemeColorOverride("font_color", MenuTheme.TextDim);
    _hint.AnchorLeft = _hint.AnchorRight = 0.5f;
    _hint.AnchorTop = _hint.AnchorBottom = 1f;
    _hint.OffsetLeft = -240;
    _hint.OffsetRight = 240;
    _hint.OffsetTop = -64;
    _hint.OffsetBottom = -32;
    AddChild(_hint);
  }

  public override void _Process(double delta)
  {
    if (_tl == null || _tl.IsDone)
    {
      return;
    }

    _tl.Advance(delta);
    var p = _tl.PhaseProgress;
    switch (_tl.Phase)
    {
      case IntroPhase.Studio:
        _studio.Modulate = new Color(1, 1, 1, MathF.Sin(p * MathF.PI));
        _title.Modulate = Colors.Transparent;
        break;
      case IntroPhase.Title:
        if (!_stung)
        { _stung = true; _sound.Play("menu_sting"); }
        _studio.Modulate = Colors.Transparent;
        _title.Modulate = Colors.White;
        var n = _title.GetChildCount();
        for (var i = 0; i < n; i++)
        {
          var l = _title.GetChild<Label>(i);
          var local = Math.Clamp((p * n) - i, 0f, 1f);
          l.Modulate = new Color(1, 1, 1, local);
          l.Scale = Vector2.One * (1.18f - (0.18f * local));
        }
        var half = 210f * p;
        _rule.OffsetLeft = -half;
        _rule.OffsetRight = half;
        break;
      case IntroPhase.Burn:
        _burn.Color = new Color(1f, 0.96f, 0.9f, (1f - p) * 0.8f);
        _hint.Modulate = new Color(1, 1, 1, 1f - p);
        break;
      case IntroPhase.Done:
        if (!IsInsideTree())
        {
          return;
        }

        Completed?.Invoke();
        QueueFree();
        break;
    }
  }

  public override void _Input(InputEvent @event)
  {
    if (!IsInsideTree() || _tl == null || _tl.IsDone || _tl.Elapsed < 0.15)
    {
      return;
    }

    var skip = @event is InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true };
    if (!skip)
    {
      return;
    }

    _tl.Skip();
    GetViewport().SetInputAsHandled();
    Completed?.Invoke();
    QueueFree();
  }
}
