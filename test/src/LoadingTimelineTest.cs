namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Horror.Logic.Menu;

public sealed class LoadingTimelineTest : TestClass
{
  public LoadingTimelineTest(Godot.Node scene) : base(scene) { }
  private static void Check(bool cond, string msg)
  {
    if (!cond)
    {
      throw new System.InvalidOperationException(msg);
    }
  }

  [Test]
  public void ProgressIsMonotonicAndBounded()
  {
    var tl = new LoadingTimeline(0);
    tl.SetTarget(1f);
    var prev = 0f;
    for (var i = 0; i < 300; i++)
    { tl.Advance(0.016); Check(tl.Shown >= prev && tl.Shown <= 1f, "monotonic bounded"); prev = tl.Shown; }
    Check(tl.Shown == 1f, "reaches 1");
  }

  [Test]
  public void MinDisplayGatesCompletion()
  {
    var tl = new LoadingTimeline(1.0);
    tl.SetTarget(1f);
    for (var i = 0; i < 30; i++)
    {
      tl.Advance(0.016); // ~0.48s
    }

    Check(!tl.CanComplete, "cannot complete before min display");
    for (var i = 0; i < 120; i++)
    {
      tl.Advance(0.016);
    }

    Check(tl.CanComplete, "completes after min display and full progress");
  }

  [Test]
  public void TargetClamped()
  {
    var tl = new LoadingTimeline(0);
    tl.SetTarget(5f);
    for (var i = 0; i < 300; i++)
    {
      tl.Advance(0.016);
    }

    Check(tl.Shown <= 1f, "clamped");
  }

  [Test]
  public void TipsRotate()
  {
    var tl = new LoadingTimeline(0);
    Check(tl.TipIndex(3) == 0, "tip 0");
    for (var i = 0; i < 200; i++)
    {
      tl.Advance(0.016); // ~3.2s
    }

    Check(tl.TipIndex(3) == 1, "tip rotated");
  }
}
