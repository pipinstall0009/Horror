namespace Horror.UI.Menu;

using System;
using Godot;
using Horror.Logic.Menu;

public sealed partial class BootIntro : CanvasLayer
{
  private IntroTimeline _timeline = null!;
  private MenuSoundBank _sound = null!;
  private ColorRect _curtain = null!;
  private Control _studio = null!, _title = null!;
  private const float AccentWidth = 330f;
  private Label _wordmark = null!, _camera = null!;
  private TextureRect _accent = null!;
  private Vector2 _wordmarkRest;
  private bool _reducedMotion;
  private bool _stung, _completed;
  public event Action? Completed;

  public void Setup(MenuSoundBank sound, bool includeStudio, bool reducedMotion)
  {
    _sound = sound;
    _timeline = new IntroTimeline(includeStudio);
    _reducedMotion = reducedMotion;
  }

  public override void _Ready()
  {
    if (_timeline is null || _sound is null)
    {
      GD.PushError("BootIntro.Setup() must be called before adding the intro to the scene tree.");
      QueueFree();
      return;
    }

    Layer = 90;
    ProcessMode = ProcessModeEnum.Always;
    _curtain = new ColorRect
    {
      Color = Colors.Black,
      MouseFilter = Control.MouseFilterEnum.Stop
    };
    AddChild(_curtain);
    _curtain.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

    var stage = new MenuStage { Theme = MenuTheme.Build(1f) };
    AddChild(stage);
    _studio = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = Colors.Transparent };
    stage.AddChild(_studio);
    MenuPresentation.Place(_studio, Centered("PIPINSTALL0009", MenuArtwork.Heading, 52, new Color("#E6E0D3")), 0, 270, 1280, 80);
    MenuPresentation.Place(_studio, Centered("ПРЕДСТАВЛЯЕТ", MenuArtwork.Body, 15, new Color("#D7AD72")), 0, 367, 1280);

    _title = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = Colors.Transparent };
    stage.AddChild(_title);
    MenuPresentation.Place(_title, MenuPresentation.Text("◇    КАРАНТИННАЯ ЗОНА", MenuPresentation.Eyebrow), 93, 227);
    MenuPresentation.Rule(_title, 294, 237, 143);
    MenuPresentation.Place(_title, MenuPresentation.Text("///", MenuPresentation.Eyebrow), 445, 227);
    _wordmark = MenuPresentation.Place(_title, MenuPresentation.Wordmark("HORROR", 130, 7), 87, 238);
    _wordmarkRest = _wordmark.Position;
    _camera = MenuPresentation.Place(_title, MenuPresentation.Text("●   КАМЕРА 07", MenuPresentation.Eyebrow), 1045, 624);
    _camera.Modulate = Colors.Transparent;
    _accent = MenuPresentation.Place(_title, new TextureRect
    {
      MouseFilter = Control.MouseFilterEnum.Ignore,
      ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
      Modulate = Colors.Transparent,
      Texture = new GradientTexture2D
      {
        Width = 256,
        Height = 2,
        Gradient = new Gradient
        {
          Offsets = [0f, 0.18f, 0.68f, 1f],
          Colors = [new Color("#E6A75E"), new Color("#B47D46"), new Color("#49708080"), new Color("#49708000")]
        }
      }
    }, 93, 418, 0, 2);
    _accent.Size = new Vector2(_reducedMotion ? AccentWidth : 0f, 2f);
  }

  private static Label Centered(string text, Font font, int size, Color color)
  {
    var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
    label.AddThemeFontOverride("font", font);
    label.AddThemeFontSizeOverride("font_size", size);
    label.AddThemeColorOverride("font_color", color);
    return label;
  }

  public override void _Process(double delta)
  {
    if (_completed || _timeline is null)
    {
      return;
    }

    _timeline.Advance(delta);
    var progress = _timeline.PhaseProgress;
    switch (_timeline.Phase)
    {
      case IntroPhase.Studio:
        _studio.Modulate = Colors.White with { A = Mathf.SmoothStep(0f, 0.26f, progress) * (1f - Mathf.SmoothStep(0.74f, 1f, progress)) };
        SetBackdropVisibility(Mathf.SmoothStep(0.6f, 1f, progress) * 0.62f);
        break;
      case IntroPhase.Title:
        _studio.Modulate = Colors.Transparent;
        RevealTitle(progress);
        SetBackdropVisibility(Mathf.Lerp(_timeline.StudioDuration > 0 ? 0.62f : 0f, 1f, Mathf.SmoothStep(0f, 0.43f, progress)));
        if (!_stung && progress >= 0.12f)
        {
          _stung = true;
          _sound.Play("menu_sting");
        }

        break;
      case IntroPhase.Burn:
        var remaining = 1f - Mathf.SmoothStep(0f, 1f, progress);
        RevealTitle(1f, remaining);
        SetBackdropVisibility(1f);
        break;
      case IntroPhase.Done:
        Finish();
        break;
    }
  }

  private void RevealTitle(float progress, float opacity = 1f)
  {
    var reveal = Mathf.SmoothStep(0.06f, 0.38f, progress);
    _title.Modulate = Colors.White with { A = reveal * opacity };
    _camera.Modulate = Colors.White with { A = Mathf.SmoothStep(0.28f, 0.55f, progress) };

    var trace = Mathf.SmoothStep(0.15f, 0.49f, progress);
    _accent.Modulate = Colors.White with { A = trace };
    if (!_reducedMotion)
    {
      _wordmark.Position = _wordmarkRest + new Vector2(0f, 9f * (1f - reveal));
      _accent.Size = new Vector2(AccentWidth * trace, 2f);
    }
  }

  public override void _Input(InputEvent @event)
  {
    if (@event is InputEventKey or InputEventMouseButton or InputEventJoypadButton or InputEventJoypadMotion)
    {
      GetViewport().SetInputAsHandled();
    }
  }

  private void SetBackdropVisibility(float visibility) => _curtain.Color = Colors.Black with { A = 1f - visibility };

  private void Finish()
  {
    _completed = true;
    SetProcess(false);
    SetProcessInput(false);
    Completed?.Invoke();
    QueueFree();
  }
}
