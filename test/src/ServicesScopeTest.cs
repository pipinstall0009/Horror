namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Framework;
using Horror.Logic.Audio;
using Shouldly;

/// <summary>
/// Verifies the scoped service registry: scene services shadow app services,
/// clearing the scene keeps app services, and missing dependencies are reported
/// by name instead of throwing mid-game.
/// </summary>
public class ServicesScopeTest : TestClass
{
  private Services _services = null!;

  public ServicesScopeTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup() => _services = new Services();

  [Test]
  public void DuplicateRegistrationDoesNotOverwriteTheOwner()
  {
    var owner = new AudioRepo();
    _services.RegisterScene(owner);
    Should.Throw<System.InvalidOperationException>(() => _services.RegisterScene(new AudioRepo()));
    _services.Get<AudioRepo>().ShouldBeSameAs(owner);
  }

  [Test]
  public void AppServicesSurviveClearingTheScene()
  {
    _services.RegisterApp<IAudioRepo>(new AudioRepo());

    _services.ClearScene();

    _services.Contains<IAudioRepo>().ShouldBeTrue();
  }

  [Test]
  public void SceneServicesAreDroppedWithTheScene()
  {
    _services.RegisterScene(new AudioRepo());

    _services.ClearScene();

    _services.Contains<AudioRepo>().ShouldBeFalse();
  }

  [Test]
  public void SceneScopeShadowsAppScope()
  {
    var app = new AudioRepo();
    var scene = new AudioRepo();

    _services.RegisterApp<IAudioRepo>(app);
    _services.RegisterScene<IAudioRepo>(scene);

    _services.Get<IAudioRepo>().ShouldBeSameAs(scene);
  }

  [Test]
  public void TryGetFallsBackToAppScope()
  {
    var app = new AudioRepo();
    _services.RegisterApp<IAudioRepo>(app);

    _services.TryGet<IAudioRepo>(out var found).ShouldBeTrue();
    found.ShouldBeSameAs(app);
  }

  [Test]
  public void GetThrowsWithTheServiceName()
  {
    var exception = Should.Throw<System.InvalidOperationException>(
      () => _services.Get<IAudioRepo>());

    exception.Message.ShouldContain(nameof(IAudioRepo));
  }

  [Test]
  public void ValidateReportsMissingRequirements()
  {
    _services.Require<IAudioRepo>();

    var missing = _services.Validate();

    missing.Count.ShouldBe(1);
    missing[0].ShouldBe(nameof(IAudioRepo));
  }

  [Test]
  public void ValidatePassesOnceRegistered()
  {
    _services.Require<IAudioRepo>();
    _services.RegisterApp<IAudioRepo>(new AudioRepo());

    _services.Validate().ShouldBeEmpty();
  }

  [Test]
  public void ContributionsCoexistUnderOneType()
  {
    _services.Contribute<IAudioRepo>(new AudioRepo());
    _services.Contribute<IAudioRepo>(new AudioRepo());

    _services.GetAll<IAudioRepo>().Count.ShouldBe(2);
  }

  [Test]
  public void ContributionsKeepTheOrderTheyWereAddedIn()
  {
    var first = new AudioRepo();
    var second = new AudioRepo();

    _services.Contribute<IAudioRepo>(first);
    _services.Contribute<IAudioRepo>(second);

    var contributions = _services.GetAll<IAudioRepo>();

    contributions[0].ShouldBeSameAs(first);
    contributions[1].ShouldBeSameAs(second);
  }

  [Test]
  public void AskingForContributionsNobodyMadeIsEmpty()
    => _services.GetAll<IAudioRepo>().ShouldBeEmpty();

  [Test]
  public void ContributionsAreDroppedWithTheScene()
  {
    _services.Contribute<IAudioRepo>(new AudioRepo());

    _services.ClearScene();

    _services.GetAll<IAudioRepo>().ShouldBeEmpty();
  }

  [Test]
  public void ContributionsDoNotShadowARegisteredService()
  {
    var registered = new AudioRepo();
    _services.RegisterApp<IAudioRepo>(registered);
    _services.Contribute<IAudioRepo>(new AudioRepo());

    _services.Get<IAudioRepo>().ShouldBeSameAs(
      registered,
      "a contribution extends a collection, it does not replace the service"
    );
  }
}
