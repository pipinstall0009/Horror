namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Options;
using Shouldly;

/// <summary>Verifies the extended options: defaults, clamping and change events.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "GoDotTest invokes Cleanup after each test, including failed cases.")]
public class OptionsRepoTest : TestClass
{
  private OptionsRepo _options = null!;

  public OptionsRepoTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup() => _options = new OptionsRepo();

  [Cleanup]
  public void Cleanup() => _options.Dispose();

  [Test]
  public void ExtendedDefaultsAreSane()
  {
    _options.FieldOfView.Value.ShouldBe(75f);
    _options.InvertYAxis.Value.ShouldBeFalse();
    _options.HeadBob.Value.ShouldBeTrue();
    _options.ScreenShake.Value.ShouldBeTrue();
    _options.ShowHud.Value.ShouldBeTrue();
    _options.Difficulty.Value.ShouldBe(1);

    // Enemies are the game's content now, so they spawn unless the player opts out.
    _options.SpawnEnemies.Value.ShouldBeTrue();
  }

  [Test]
  public void FieldOfViewIsClamped()
  {
    _options.SetFieldOfView(10f);
    _options.FieldOfView.Value.ShouldBe(60f);

    _options.SetFieldOfView(500f);
    _options.FieldOfView.Value.ShouldBe(110f);

    _options.SetFieldOfView(90f);
    _options.FieldOfView.Value.ShouldBe(90f);
  }

  [Test]
  public void DifficultyIsClamped()
  {
    _options.SetDifficulty(-5);
    _options.Difficulty.Value.ShouldBe(0);

    _options.SetDifficulty(9);
    _options.Difficulty.Value.ShouldBe(2);
  }

  [Test]
  public void ChangedFiresForGameplayToggles()
  {
    var changes = 0;
    _options.Changed += () => changes++;

    _options.SetSpawnEnemies(true);
    _options.SetHeadBob(false);
    _options.SetScreenShake(false);
    _options.SetShowHud(false);
    _options.SetInvertYAxis(true);

    changes.ShouldBe(5);
  }

  [Test]
  public void SnapshotRoundTripKeepsExtendedValues()
  {
    _options.SetFieldOfView(95f);
    _options.SetInvertYAxis(true);
    _options.SetHeadBob(false);
    _options.SetScreenShake(false);
    _options.SetShowHud(false);
    _options.SetDifficulty(2);
    _options.SetSpawnEnemies(true);

    var snapshot = _options.ToSnapshot();
    snapshot.FieldOfView.ShouldBe(95f);
    snapshot.InvertYAxis.ShouldBeTrue();
    snapshot.HeadBob.ShouldBeFalse();
    snapshot.ScreenShake.ShouldBeFalse();
    snapshot.ShowHud.ShouldBeFalse();
    snapshot.Difficulty.ShouldBe(2);
    snapshot.SpawnEnemies.ShouldBeTrue();

    var restored = new OptionsRepo();
    restored.Apply(snapshot);

    restored.FieldOfView.Value.ShouldBe(95f);
    restored.Difficulty.Value.ShouldBe(2);
    restored.SpawnEnemies.Value.ShouldBeTrue();
    restored.HeadBob.Value.ShouldBeFalse();

    restored.Dispose();
  }
}
