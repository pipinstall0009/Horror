namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Enemies;
using Shouldly;

/// <summary>
/// Verifies the sight-sampling throttle: an enemy looks a few times a second instead
/// of tracing a ray every physics frame, keeps the last answer in between, and
/// different enemies stagger so they do not all look on the same frame.
/// </summary>
public class PerceptionCadenceTest : TestClass
{
  public PerceptionCadenceTest(Node testScene) : base(testScene) { }

  [Test]
  public void SamplesOnTheIntervalRatherThanEveryFrame()
  {
    var cadence = new PerceptionCadence(0.2d);

    cadence.Advance(0.05d).ShouldBeTrue("the first sample is due straight away");
    cadence.Advance(0.05d).ShouldBeFalse();
    cadence.Advance(0.1d).ShouldBeFalse();
    cadence.Advance(0.1d).ShouldBeTrue();

    cadence.Samples.ShouldBe(2);
  }

  [Test]
  public void TheLastAnswerIsKeptBetweenSamples()
  {
    var cadence = new PerceptionCadence(0.15d);

    cadence.Advance(0d).ShouldBeTrue();
    cadence.Sample(true);

    cadence.Advance(0.1d).ShouldBeFalse();
    cadence.Visible.ShouldBeTrue("between samples the enemy keeps using the last answer");

    cadence.Advance(0.1d).ShouldBeTrue();
    cadence.Sample(false);

    cadence.Visible.ShouldBeFalse();
  }

  [Test]
  public void EnemiesStaggerTheirSamples()
  {
    var prompt = new PerceptionCadence(0.2d, phase: 0d);
    var staggered = new PerceptionCadence(0.2d, phase: 0.5d);

    prompt.Advance(0.01d).ShouldBeTrue();
    staggered.Advance(0.01d).ShouldBeFalse("a staggered enemy is not due yet");

    staggered.Advance(0.1d).ShouldBeTrue();
  }

  [Test]
  public void ALongStallOwesOneSampleRatherThanABurst()
  {
    var cadence = new PerceptionCadence(0.15d);

    cadence.Advance(0d).ShouldBeTrue();
    cadence.Advance(10d).ShouldBeTrue();
    cadence.Advance(0.01d)
      .ShouldBeFalse("the schedule resumes from the missed tick, not from behind it");

    cadence.Samples.ShouldBe(2);
  }

  [Test]
  public void TheIntervalHasAFloor()
  {
    var cadence = new PerceptionCadence(0d);

    cadence.Advance(PerceptionCadence.MinimumInterval).ShouldBeTrue();
    cadence.Advance(PerceptionCadence.MinimumInterval).ShouldBeTrue();
  }

  [Test]
  public void ForgettingTheTargetClearsTheAnswerAtOnce()
  {
    var cadence = new PerceptionCadence(0.15d);

    cadence.Advance(0d);
    cadence.Sample(true);
    cadence.Visible.ShouldBeTrue();

    cadence.Forget();

    cadence.Visible.ShouldBeFalse("a lost target must not stay visible until the next sample");
  }
}
