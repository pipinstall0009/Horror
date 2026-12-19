namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Chickensoft.LogicBlocks;
using Godot;
using Horror.Game.Menu;
using Horror.Logic;
using Horror.Logic.Game;
using Shouldly;

/// <summary>Verifies the start → play → pause → quit flow of the game logic.</summary>
public sealed class GameLogicTest : TestClass, System.IDisposable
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
  public void Dispose()
  {
    _logic.Stop();
    _gameRepo.Dispose();
    _appRepo.Dispose();
  }

  [Test]
  public void RunSetupSurvivesRestoreAndDoesNotShareMutableMenuData()
  {
    var setup = new Horror.Logic.Menu.NewGameSetup { Seed = 111, LimitedSaves = true, Difficulty = Horror.Logic.Menu.Difficulty.Nightmare };
    var session = new Horror.Gameplay.Save.SessionChunkProvider();
    session.Rules.Begin(setup);
    setup.Seed = 222;
    session.Rules.TrySpendSave().ShouldBeTrue();
    var document = new Horror.Logic.Save.SaveDocument();
    session.Capture(document);
    var restored = new Horror.Gameplay.Save.SessionChunkProvider();
    restored.Restore(document);
    restored.Rules.Setup.Seed.ShouldBe(111u);
    restored.Rules.StreamSeed(2).ShouldBe(session.Rules.StreamSeed(2));
    restored.Rules.StreamSeed(2).ShouldNotBe(session.Rules.StreamSeed(1));
    restored.Rules.TrySpendSave().ShouldBeFalse();
  }

  [Test]
  public void MissingSnapshotDoesNotRequestALoad()
  {
    using var game = new GameRepo { CanQuickload = () => false };
    var requested = false;
    game.QuickloadRequested += () => requested = true;
    game.Quickload();
    requested.ShouldBeFalse();
  }

  [Test]
  public void FailedLoadFromMenuReturnsToStandby()
  {
    _gameRepo.Load("missing");
    _logic.Input(new GameLogic.Input.LoadFailed(false));
    _logic.Value.ShouldBeOfType<GameLogic.State.Standby>();
    _gameRepo.PauseMode.Value.ShouldBe(EPauseMode.NotPaused);
  }

  [Test]
  public void MenuCommandsFollowTheActiveSession()
  {
    var menu = new MenuGameBridge(_gameRepo, _appRepo);
    var pause = new PauseBridge(_gameRepo, _appRepo);
    var saves = 0;
    using var binding = _logic.Bind();
    binding.Handle((in GameLogic.Output.Quicksave _) => saves++);

    pause.Pause();
    pause.QuickSave();
    saves.ShouldBe(0);
    _logic.Value.ShouldBeOfType<GameLogic.State.Standby>();
    _appRepo.MouseReleases.Value.ShouldBe(1);

    menu.NewGame();
    _gameRepo.BroadcastReady();
    _appRepo.MouseReleases.Value.ShouldBe(0);
    for (var cycle = 1; cycle <= 100; cycle++)
    {
      pause.Pause();
      pause.Pause();
      pause.QuickSave();
      saves.ShouldBe(cycle);
      _gameRepo.PauseMode.Value.ShouldBe(EPauseMode.PausedByPlayer);
      _appRepo.MouseReleases.Value.ShouldBe(1);
      pause.Resume();
      _appRepo.MouseReleases.Value.ShouldBe(0);
      _logic.Value.ShouldBeOfType<GameLogic.State.InGame.Playing>();
    }

    _gameRepo.RequestGameOver();
    pause.QuickSave();
    pause.Pause();
    saves.ShouldBe(100);
    _logic.Value.ShouldBeOfType<GameLogic.State.InGame.Paused.Over>();
  }

  [Test]
  public void PauseLoadPreservesTheExactSlotThroughBlackout()
  {
    var bridge = new PauseBridge(_gameRepo, _appRepo);
    _gameRepo.RequestStart();
    _gameRepo.BroadcastReady();
    bridge.Pause();
    BlackoutCallback? blackout = null;
    _appRepo.BlackoutRequested += callback => blackout = callback;
    string? slot = null;
    using var binding = _logic.Bind();
    binding.Handle((in GameLogic.Output.LoadGame output) => slot = output.SaveName);

    bridge.Load("Глава 2");
    _logic.Value.ShouldBeOfType<GameLogic.State.Loading>();
    blackout.ShouldNotBeNull().Invoke();
    slot.ShouldBe("Глава 2");
  }

  [Test]
  public void EnteringPlayAfterRestoreNeverBroadcastsANewRun()
  {
    var starts = 0;
    _gameRepo.Starting += () => starts++;
    _gameRepo.Load("saved");
    _gameRepo.BroadcastReady();
    _logic.Value.ShouldBeOfType<GameLogic.State.InGame.Playing>();
    _gameRepo.RequestPause();
    _gameRepo.Resume();
    starts.ShouldBe(0);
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
