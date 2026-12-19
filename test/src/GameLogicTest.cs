namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic;
using Horror.Logic.Game;
using Shouldly;

/// <summary>Verifies the start → play → pause → quit flow of the game logic.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "GoDotTest invokes Cleanup after each test, including failed cases.")]
public class GameLogicTest : TestClass
{
  private GameRepo _gameRepo = null!;
  private AppRepo _appRepo = null!;
  private GameLogic _logic = null!;

  public GameLogicTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    _gameRepo = new GameRepo();
    _appRepo = new AppRepo();
    _logic = new GameLogic();

    _logic.Set(new GameLogic.Data());
    _logic.Set<IGameRepo>(_gameRepo);
    _logic.Set<IAppRepo>(_appRepo);
    _logic.Start();
  }

  [Cleanup]
  public void Cleanup()
  {
    _logic.Stop();
    _gameRepo.Dispose();
    _appRepo.Dispose();
  }

  [Test]
  public void StartsInStandby()
  {
    _logic.Value.ShouldBeOfType<GameLogic.State.Standby>();
    _gameRepo.PauseMode.Value.ShouldBe(EPauseMode.NotPaused);
  }

  [Test]
  public void ReturningToMainMenuResumesTheTree()
  {
    _gameRepo.RequestStart();
    _gameRepo.BroadcastReady();
    _logic.Input(new GameLogic.Input.OnPauseUserInput());
    _gameRepo.PauseMode.Value.ShouldBe(EPauseMode.PausedByPlayer);

    BlackoutCallback? blackout = null;
    _appRepo.BlackoutRequested += callback => blackout = callback;

    _gameRepo.RequestQuit();
    blackout.ShouldNotBeNull();
    blackout!.Invoke();

    _logic.Value.ShouldBeOfType<GameLogic.State.Standby>();
    _gameRepo.PauseMode.Value.ShouldBe(EPauseMode.NotPaused);
  }

  [Test]
  public void StartAndReadyEnterPlaying()
  {
    _gameRepo.RequestStart();
    _logic.Value.ShouldBeOfType<GameLogic.State.Starting>();

    _gameRepo.BroadcastReady();
    _logic.Value.ShouldBeOfType<GameLogic.State.InGame.Playing>();
  }

  [Test]
  public void PauseAndResumeToggleBetweenPlayingAndPaused()
  {
    _gameRepo.RequestStart();
    _gameRepo.BroadcastReady();

    _logic.Input(new GameLogic.Input.OnPauseUserInput());
    _logic.Value.ShouldBeOfType<GameLogic.State.InGame.Paused>();

    _gameRepo.Resume();
    _logic.Value.ShouldBeOfType<GameLogic.State.InGame.Playing>();
  }

  [Test]
  public void QuitFromPlayingGoesThroughQuitting()
  {
    _gameRepo.RequestStart();
    _gameRepo.BroadcastReady();

    _gameRepo.RequestQuit();

    _logic.Value.ShouldBeOfType<GameLogic.State.InGame.Paused.Quitting>();
  }

  [Test]
  public void GameOverRequestsPauseAndGameOverState()
  {
    _gameRepo.RequestStart();
    _gameRepo.BroadcastReady();

    var gameOverRaised = false;
    _gameRepo.GameOver += () => gameOverRaised = true;

    _gameRepo.RequestGameOver();

    _logic.Value.ShouldBeOfType<GameLogic.State.InGame.Paused.Over>();
    gameOverRaised.ShouldBeTrue();
  }

  [Test]
  public void QuicksaveAndQuickloadGoThroughTheRepo()
  {
    _gameRepo.RequestStart();
    _gameRepo.BroadcastReady();

    var quicksaved = false;
    _gameRepo.QuicksaveRequested += () => quicksaved = true;
    _gameRepo.Quicksave();
    quicksaved.ShouldBeTrue();

    _gameRepo.Quickload();

    _logic.Value.ShouldBeOfType<GameLogic.State.Loading>();
  }
}
