namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic;
using Shouldly;

/// <summary>Verifies the application blackout flow drives its callback once.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "GoDotTest invokes Cleanup after each test, including failed cases.")]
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
  public void MouseReleasesAreTrackedPerOwner()
  {
    _repo.ReleaseMouse("menu");
    _repo.ReleaseMouse("menu");
    _repo.MouseReleases.Value.ShouldBe(1);

    _repo.ReleaseMouse("pause");
    _repo.MouseReleases.Value.ShouldBe(2);

    _repo.CaptureMouse("pause");
    _repo.MouseReleases.Value.ShouldBe(1);

    // A repeated capture from the same owner must not steal another owner's release.
    _repo.CaptureMouse("pause");
    _repo.MouseReleases.Value.ShouldBe(1);

    _repo.CaptureMouse("menu");
    _repo.MouseReleases.Value.ShouldBe(0);
  }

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
