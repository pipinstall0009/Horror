using System;

namespace Horror.Logic.Menu;

// Pure loading timeline: smoothed progress, minimum display time, tip rotation. Unit-testable, no Godot.
public sealed class LoadingTimeline
{
  private double _elapsed;
  private float _shown;
  private float _target;
  public double MinDisplay { get; }

  public LoadingTimeline(double minDisplaySeconds = 1.2) { MinDisplay = Math.Max(0, minDisplaySeconds); }

  public float Shown => _shown;
  public double Elapsed => _elapsed;
  public bool CanComplete => _elapsed >= MinDisplay && _target >= 1f && _shown > 0.995f;

  public void SetTarget(float t) => _target = Math.Clamp(t, 0f, 1f);

  public void Advance(double delta)
  {
    if (delta <= 0) return;
    _elapsed += delta;
    _shown += (_target - _shown) * (float)Math.Min(1.0, delta * 6.0);
    if (_target >= 1f && _shown > 0.999f) _shown = 1f;
  }

  public int TipIndex(double tipSeconds) => tipSeconds <= 0 ? 0 : (int)(_elapsed / tipSeconds);
}