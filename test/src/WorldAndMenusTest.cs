namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Menus;
using Horror.Logic.Options;
using Horror.Logic.World;
using Shouldly;

/// <summary>Verifies world streaming and the game-over menu retry path.</summary>
public class WorldAndMenusTest : TestClass
{
  private GameRepo _gameRepo = null!;
  private AppRepo _appRepo = null!;
  private OptionsRepo _options = null!;

  public WorldAndMenusTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    _gameRepo = new GameRepo();
    _appRepo = new AppRepo();
    _options = new OptionsRepo();
  }

  [Cleanup]
  public void Cleanup()
  {
    _gameRepo.Dispose();
    _appRepo.Dispose();
    _options.Dispose();
  }

  [Test]
  public void WorldCanTransitionDirectlyFromOutOfWorld()
  {
    var worldRepo = new WorldRepo();
    var logic = new WorldLogic();
    logic.Set(new WorldLogic.Data());
    logic.Set<IWorldRepo>(worldRepo);
    logic.Set<IGameRepo>(_gameRepo);
    logic.Set<IAppRepo>(_appRepo);
    logic.Start();

    logic.Value.ShouldBeOfType<WorldLogic.State.OutOfWorld>();

    // Loading a save from the main menu goes through the repo directly.
    worldRepo.Transition("Level_01");
    logic.Value.ShouldBeOfType<WorldLogic.State.Transitioning>();

    logic.Input(new WorldLogic.Input.OnTransitioned(null));
    logic.Value.ShouldBeOfType<WorldLogic.State.InWorld>();

    logic.Stop();
  }

  [Test]
  public void RetryingAfterGameOverHidesTheGameOverMenu()
  {
    var menu = new GameOverMenuLogic();
    menu.Set<IGameRepo>(_gameRepo);
    menu.Set<IAppRepo>(_appRepo);
    menu.Set<IOptionsRepo>(_options);
    menu.Start();

    _gameRepo.BroadcastGameOver();
    menu.Value.ShouldBeOfType<GameOverMenuLogic.State.Visible>();

    menu.Input(new GameOverMenuLogic.Input.OnRetryPressed());
    menu.Value.ShouldBeOfType<GameOverMenuLogic.State.Hidden>();

    menu.Stop();
  }
}
