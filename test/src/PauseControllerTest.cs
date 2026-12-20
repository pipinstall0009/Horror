namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Horror.Logic.Menu;

public sealed class PauseControllerTest : TestClass
{
  public PauseControllerTest(Godot.Node scene) : base(scene) { }
  private static void Check(bool cond, string msg)
  {
    if (!cond)
    {
      throw new System.InvalidOperationException(msg);
    }
  }

  [Test]
  public void NavigationWraps()
  {
    var c = new PauseController();
    c.Navigate(-1);
    Check(c.Focus == 5, "wrap up");
    c.Navigate(1);
    Check(c.Focus == 0, "wrap down");
  }

  [Test]
  public void ResumeAndSaveEmitOnce()
  {
    var c = new PauseController();
    var n = 0;
    var last = PauseAction.None;
    c.ActionRequested += a => { n++; last = a; };
    c.Activate();
    Check(n == 1 && last == PauseAction.Resume, "resume");
    c.SetFocus(1);
    c.Activate();
    Check(n == 2 && last == PauseAction.Save, "save");
  }

  [Test]
  public void SettingsOpenAndBackRestoresFocus()
  {
    var c = new PauseController();
    c.SetFocus(3);
    c.Activate();
    Check(c.Panel == PausePanel.Settings, "open settings");
    c.Back();
    Check(c.Panel == PausePanel.Main && c.Focus == 3, "back restores");
  }

  [Test]
  public void QuitConfirmRoutes()
  {
    var c = new PauseController();
    var got = PauseAction.None;
    c.ActionRequested += a => got = a;
    c.SetFocus(5);
    c.Activate();
    Check(c.Panel == PausePanel.ConfirmQuit, "confirm open");
    Check(c.Focus == 1, "cancel has initial focus");
    c.SetFocus(0);
    c.Activate();
    Check(got == PauseAction.ConfirmQuit, "confirm quit");
  }

  [Test]
  public void ConfirmCancelBacks()
  {
    var c = new PauseController();
    c.SetFocus(4);
    c.Activate();
    c.SetFocus(1);
    c.Activate();
    Check(c.Panel == PausePanel.Main && c.Focus == 4, "cancel returns");
  }

  [Test]
  public void ResetReturnsToMain()
  {
    var c = new PauseController();
    c.SetFocus(3);
    c.Activate();
    c.Reset();
    Check(c.Panel == PausePanel.Main && c.Focus == 0, "reset");
  }
}
