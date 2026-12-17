namespace Horror.Logic.Enemies;

using System;

/// <summary>
/// Decides when an enemy samples its own line of sight, and remembers the answer
/// between samples.
/// <para>
/// A physics frame is far more often than an enemy needs to look. Tracing a ray per
/// enemy per frame is a cost that grows with the number of enemies in the level, so
/// sight is sampled a few times a second instead; the view keeps using the last
/// answer in between, which is what makes the throttle invisible in play.
/// </para>
/// <para>
/// The phase offset spreads the samples of different enemies across the interval, so
/// a room full of them does not trace every ray on the same frame.
/// </para>
/// </summary>
public sealed class PerceptionCadence
{
  /// <summary>Samples are never closer together than this, whatever is passed in.</summary>
  public const double MinimumInterval = 0.01d;

  private readonly double _interval;
  private double _remaining;

  /// <param name="interval">Seconds between samples.</param>
  /// <param name="phase">
  /// Where inside the interval this instance starts, 0..1. Two enemies that pass
  /// 0.5 and 0.0 sample half an interval apart.
  /// </param>
  public PerceptionCadence(double interval = 0.15d, double phase = 0d)
  {
    _interval = Math.Max(interval, MinimumInterval);
    _remaining = _interval * Math.Clamp(phase, 0d, 1d);
  }

  /// <summary>How many samples have been taken, for diagnostics and tests.</summary>
  public int Samples { get; private set; }

  /// <summary>The last sampled answer, kept until the next sample is due.</summary>
  public bool Visible { get; private set; }

  /// <summary>Advances the clock and reports whether a sample is due now.</summary>
  public bool Advance(double delta)
  {
    _remaining -= delta;
    if (_remaining > 0d)
    {
      return false;
    }

    // Re-arm from now, not from the missed tick: a long stall (level load, a hitch)
    // owes one sample, not a burst of them.
    _remaining = _interval;
    Samples++;
    return true;
  }

  /// <summary>Records what the sample found.</summary>
  public void Sample(bool visible) => Visible = visible;

  /// <summary>Drops the last answer at once, for when the target is gone.</summary>
  public void Forget() => Visible = false;
}
