namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Horror.Logic.Menu;

public sealed class MainMenuControllerTest : TestClass
{
  public MainMenuControllerTest(Godot.Node scene) : base(scene) { }
  private static void Check(bool cond, string msg)
  {
    if (!cond)
    {
      throw new System.InvalidOperationException(msg);
    }
  }

  [Test]
  public void StoryPreferencesSurviveCopyAndRejectInvalidMode()
  {
    var original = new MenuSettings { Guidance = GuidanceMode.Assisted, InstantText = true, RelaxedTimers = true };
    var copy = new MenuSettings();
    copy.CopyFrom(original);
    Check(copy.Guidance == GuidanceMode.Assisted && copy.InstantText && copy.RelaxedTimers, "story preferences lost");
    copy.Guidance = (GuidanceMode)42;
    copy.Clamp();
    Check(copy.Guidance == GuidanceMode.Standard, "invalid guidance did not fall back");
  }

  [Test]
  public void StartingAStoryResetsLegacyRulesAndUsesOneSeed()
  {
    var rules = new Horror.Logic.Session.RunRules();
    rules.Begin(new NewGameSetup { Difficulty = Difficulty.Nightmare, Permadeath = true, LimitedSaves = true }, 1);
    Check(!rules.CanSave, "test requires exhausted legacy saves");
    rules.BeginStory(101);
    Check(rules.Setup.Difficulty == Difficulty.Story && !rules.Setup.Permadeath, "stale survival rules");
    Check(rules.Setup.Seed == 101 && rules.SavesUsed == 0 && rules.CanSave && !rules.Setup.LimitedSaves, "stale progress");
  }

  [Test]
  public void NavigationWraps()
  {
    var c = new MainMenuController();
    c.SetContinueEnabled(true);
    c.SetItems(6);
    c.Navigate(-1);
    Check(c.Focus == 5, "wrap up");
    c.Navigate(1);
    Check(c.Focus == 0, "wrap down");
  }

  [Test]
  public void DisabledContinueIsSkipped()
  {
    var c = new MainMenuController();
    c.SetContinueEnabled(false);
    c.SetItems(6);
    c.Navigate(-1);
    Check(c.Focus == 5, "skip continue on wrap");
    c.SetFocus(0);
    Check(c.Focus != 0, "cannot focus disabled continue");
  }

  [Test]
  public void PanelsOpenAndBackRestoresFocus()
  {
    var c = new MainMenuController();
    c.SetContinueEnabled(true);
    c.SetFocus(3);
    c.Activate();
    Check(c.Panel == MenuPanel.Settings, "open settings");
    c.Back();
    Check(c.Panel == MenuPanel.Main && c.Focus == 3, "back restores focus");
  }

  [Test]
  public void AtmosphereReturnsToPreviousAction()
  {
    var controller = new MainMenuController();
    controller.SetContinueEnabled(false);
    controller.SetFocus(3);
    controller.OpenAtmosphere();
    Check(controller.Panel == MenuPanel.Atmosphere, "atmosphere opened");
    controller.Back();
    Check(controller.Panel == MenuPanel.Main && controller.Focus == 3, "previous action restored");
  }

  [Test]
  public void QuitConfirmRoutesActions()
  {
    var c = new MainMenuController();
    var got = MenuAction.None;
    c.ActionRequested += a => got = a;
    c.SetFocus(5);
    c.Activate();
    Check(c.Panel == MenuPanel.QuitConfirm, "quit confirm open");
    Check(c.Focus == 1, "cancel has initial focus");
    c.SetFocus(0);
    c.Activate();
    Check(got == MenuAction.ConfirmQuit, "confirm quit");
  }

  // Regression: former OnAction <-> OpenNewGameConfirm recursion caused StackOverflow when no save existed.
  [Test]
  public void NewGameWithoutSaveFiresExactlyOnce()
  {
    var c = new MainMenuController();
    c.SetContinueEnabled(false);
    var count = 0;
    var last = MenuAction.None;
    c.ActionRequested += a => { count++; last = a; };
    c.SetFocus(1);
    c.Activate();
    Check(count == 1 && last == MenuAction.NewGame, "single NewGame emission");
    c.OpenNewGameConfirm();
    Check(count == 1 && c.Panel == MenuPanel.Main, "OpenNewGameConfirm must not re-emit without a save");
  }

  [Test]
  public void NewGameWithSaveOpensConfirmWithoutEmitting()
  {
    var c = new MainMenuController();
    c.SetContinueEnabled(true);
    var count = 0;
    c.ActionRequested += _ => count++;
    c.OpenNewGameConfirm();
    Check(c.Panel == MenuPanel.NewGameConfirm && count == 0, "confirm opens, no action yet");
    c.Activate();
    Check(c.Panel == MenuPanel.NewGameConfirm && count == 1, "cancel emits Back for the shell");
    c.Back();
    Check(c.Panel == MenuPanel.NewGameSetup, "returns to setup");
    c.OpenNewGameConfirm();
    c.SetFocus(0);
    c.Activate();
    Check(count == 2, "confirm emits once");
  }

  [Test]
  public void DisablingContinueMovesFocusAndNotifies()
  {
    var c = new MainMenuController();
    c.SetContinueEnabled(true);
    c.SetFocus(0);
    var notified = -1;
    c.FocusChanged += i => notified = i;
    c.SetContinueEnabled(false);
    Check(c.Focus == 1 && notified == 1, "focus pushed off disabled continue");
  }

  [Test]
  public void FlickerIsDeterministicAndBounded()
  {
    var a = new FlickerCadence(123);
    var b = new FlickerCadence(123);
    for (var i = 0; i < 500; i++)
    {
      float x = a.Advance(0.016), y = b.Advance(0.016);
      Check(x == y, "deterministic");
      Check(x is >= 0f and <= 1f, "bounded");
    }
  }

  [Test]
  public void SettingsClamp()
  {
    var s = new MenuSettings { Master = 5f, UiScale = 9f, Grain = -1f };
    s.Clamp();
    Check(s.Master == 1f && s.UiScale == 1.5f && s.Grain == 0f, "clamp");
  }
}
