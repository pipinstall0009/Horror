namespace Horror.Tests;

using System.IO;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Framework;
using Horror.Logic.Options;
using Shouldly;

/// <summary>
/// The framework edges that used to fail without saying so: a key binding for an
/// action that no longer exists, and a settings file that cannot be written. A
/// silent no-op there is the kind of bug that surfaces months later as "my
/// settings reset themselves".
/// </summary>
public class FrameworkGuardsTest : TestClass
{
  private const string TempDir = "user://test_tmp";
  private const string MissingAction = "__no_such_action__";

  private readonly GameLogger _logger = new();

  public FrameworkGuardsTest(Node testScene) : base(testScene) { }

  [Test]
  public void RebindingKeepsNonKeyboardEvents()
  {
    const string action = "unit_test_multidevice";
    InputMap.AddAction(action);
    try
    {
      using var mouse = new InputEventMouseButton { ButtonIndex = MouseButton.Left };
      InputMap.ActionAddEvent(action, mouse);
      InputBindingStore.ReplaceKey(action, Key.E);
      InputBindingStore.ReplaceKey(action, Key.F);
      InputMap.ActionHasEvent(action, mouse).ShouldBeTrue();
      new InputBindingStore(_logger).GetBoundKey(action).ShouldBe(Key.F);
    }
    finally
    {
      InputMap.EraseAction(action);
    }
  }

  [Test]
  public void RebindingAnActionThatDoesNotExistChangesNothing()
  {
    var store = new InputBindingStore(_logger);

    InputMap.HasAction(MissingAction).ShouldBeFalse();

    // This used to erase the events of an action that does not exist and then
    // persist the result.
    Should.NotThrow(() => store.Rebind(MissingAction, Key.F9));

    InputMap.HasAction(MissingAction).ShouldBeFalse();
  }

  [Test]
  public void ResettingAnActionThatDoesNotExistChangesNothing()
  {
    var store = new InputBindingStore(_logger);

    Should.NotThrow(() => store.ResetAction(MissingAction));
    InputMap.HasAction(MissingAction).ShouldBeFalse();
  }

  [Test]
  public void TheRebindableActionsAllExist()
  {
    // The options menu offers exactly these; a rename in project.godot that misses
    // one would otherwise show up as a dead button.
    foreach (var action in InputBindingStore.RebindableActions)
    {
      InputMap.HasAction(action).ShouldBeTrue($"'{action}' is offered in the options menu");
    }
  }

  [Test]
  public void SavingSettingsReportsSuccess()
  {
    var path = $"{TempDir}/options_test.json";
    Directory.CreateDirectory(ProjectSettings.GlobalizePath(TempDir));
    var store = new OptionsStore(_logger, path);

    try
    {
      store.Save(new OptionsSnapshot { FieldOfView = 88f }).ShouldBeTrue();
      store.Load()!.FieldOfView.ShouldBe(88f);
    }
    finally
    {
      Remove(path);
    }
  }

  [Test]
  public void SavingSettingsReportsFailure()
  {
    // A directory that does not exist cannot be opened for writing: the caller has
    // to be told, because the alternative is losing the player's settings quietly.
    var store = new OptionsStore(_logger, $"{TempDir}/no_such_dir/options.json");

    store.Save(new OptionsSnapshot()).ShouldBeFalse();
  }

  [Test]
  public void AFirstRunWithoutASettingsFileMeansDefaults()
  {
    // No file at all is the normal first run: the defaults are the right answer.
    var store = new OptionsStore(_logger, $"{TempDir}/absent/options.json");

    store.Load().ShouldNotBeNull();
  }

  [Test]
  public void AnUnreadableSettingsFileIsNotSilentlyReplacedByDefaults()
  {
    var path = $"{TempDir}/options_broken.json";
    Directory.CreateDirectory(ProjectSettings.GlobalizePath(TempDir));
    File.WriteAllText(ProjectSettings.GlobalizePath(path), "{ this is not json");

    try
    {
      // Null, not a defaults snapshot. Returning defaults here is what let the next
      // save write them over the player's file — FOV and difficulty reset to their
      // floors, with nothing said.
      new OptionsStore(_logger, path).Load().ShouldBeNull();
    }
    finally
    {
      Remove(path);
    }
  }

  private static void Remove(string path)
  {
    var absolute = ProjectSettings.GlobalizePath(path);
    if (File.Exists(absolute))
    {
      File.Delete(absolute);
    }
  }
}
