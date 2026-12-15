namespace Horror.Framework;

using System.Threading.Tasks;
using Godot;

/// <summary>
/// Full-screen fade used for level loads, game start and quitting. Lives on the
/// autoload layer so it survives scene changes.
/// </summary>
public partial class BlackoutOverlay : CanvasLayer
{
  private ColorRect _rect = null!;

  public override void _Ready()
  {
    Layer = 110;
    ProcessMode = ProcessModeEnum.Always;

    _rect = new ColorRect
    {
      Name = "Blackout",
      Color = new Color(0f, 0f, 0f, 0f),
      MouseFilter = Control.MouseFilterEnum.Ignore,
    };
    _rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    AddChild(_rect);
  }

  public bool IsOpaque => _rect.Color.A >= 0.999f;

  public async Task FadeToBlackAsync(float seconds)
  {
    await TweenAlphaAsync(1f, seconds);
  }

  public async Task FadeFromBlackAsync(float seconds)
  {
    await TweenAlphaAsync(0f, seconds);
  }

  /// <summary>Fades out, runs <paramref name="duringBlackout"/>, fades back in.</summary>
  public async Task FlashAsync(float fadeSeconds, System.Action duringBlackout)
  {
    await FadeToBlackAsync(fadeSeconds);
    duringBlackout();
    await ToSignal(GetTree().CreateTimer(0.05f), SceneTreeTimer.SignalName.Timeout);
    await FadeFromBlackAsync(fadeSeconds);
  }

  /// <summary>
  /// Fast fade used in headless runs where waiting for real seconds is
  /// undesirable; keeps the same logic flow as <see cref="FlashAsync"/>.
  /// </summary>
  public void SetImmediate(float alpha)
    => _rect.Color = new Color(0f, 0f, 0f, alpha);

  private async Task TweenAlphaAsync(float alpha, float seconds)
  {
    if (seconds <= 0f)
    {
      _rect.Color = new Color(0f, 0f, 0f, alpha);
      return;
    }

    var tween = CreateTween();
    tween.SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
    tween.TweenProperty(_rect, "color:a", alpha, seconds);
    await ToSignal(tween, Tween.SignalName.Finished);
  }
}
