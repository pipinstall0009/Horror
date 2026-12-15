namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic;
using Shouldly;

/// <summary>Verifies the application blackout flow drives its callback once.</summary>
public class AppLogicTest : TestClass
{
  private AppRepo _repo = null!;
  private AppLogic _logic = null!;

  public AppLogicTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    _repo = new AppRepo();
    _logic = new AppLogic();
    _logic.Set(new AppLogic.Data());
    _logic.Set<IAppRepo>(_repo);
    _logic.Start();
  }

  [Cleanup]
  public void Cleanup()
  {
    _logic.Stop();
    _repo.Dispose();
  }

  [Test]
  public void StartsInIdleState()
    => _logic.Value.ShouldBeOfType<AppLogic.State>();

  [Test]
  public void BlackoutInvokesCallbackAfterFinishing()
  {
    var invoked = false;

    _repo.RequestBlackout(() => invoked = true);

    _logic.Value.ShouldBeOfType<AppLogic.State.BlackingOut>();
    invoked.ShouldBeFalse();

    _logic.Input(new AppLogic.Input.BlackoutFinished());

    invoked.ShouldBeTrue();
    _logic.Value.ShouldBeOfType<AppLogic.State>();
  }
}
