namespace Horror.Logic.Menu;

public enum IntroPhase { Studio, Title, Burn, Done }

// Pure intro sequencing. Deterministic, skippable, unit-testable without the engine.
public sealed class IntroTimeline
{
  public double StudioDuration { get; }
  public double TitleDuration { get; }
  public double BurnDuration { get; }
  private double _t;

  public IntroTimeline(bool includeStudio = true, double title = 2.6, double burn = 0.7)
  {
    StudioDuration = includeStudio ? 2.2 : 0.0;
    TitleDuration = Math.Max(0.1, title);
    BurnDuration = Math.Max(0.05, burn);
  }

  public double Total => StudioDuration + TitleDuration + BurnDuration;
  public double Elapsed => _t;
  public bool IsDone => Phase == IntroPhase.Done;

  public IntroPhase Phase
  {
    get
    {
      if (_t >= Total)
      {
        return IntroPhase.Done;
      }

      if (_t < StudioDuration)
      {
        return IntroPhase.Studio;
      }

      if (_t < StudioDuration + TitleDuration)
      {
        return IntroPhase.Title;
      }

      return IntroPhase.Burn;
    }
  }

  public float PhaseProgress => Phase switch
  {
    IntroPhase.Studio => StudioDuration <= 0 ? 1f : (float)(_t / StudioDuration),
    IntroPhase.Title => (float)((_t - StudioDuration) / TitleDuration),
    IntroPhase.Burn => (float)((_t - StudioDuration - TitleDuration) / BurnDuration),
    IntroPhase.Done => 1f,
    _ => 1f,
  };

  public void Advance(double delta)
  {
    if (delta > 0)
    {
      _t += delta;
    }
  }
  public void Skip() => _t = Total;
}
