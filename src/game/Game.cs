namespace Horror.Gameplay;

using System;
using Chickensoft.LogicBlocks;
using Godot;
using Horror.Framework;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Player;
using Horror.Logic.Save;
using Horror.Ui;

/// <summary>
/// Owns the game repositories and the <see cref="GameLogic"/> state machine, and
/// wires its outputs to the world, menus and save system.
/// </summary>
public partial class Game : Node, IStateInfo
{
  private const double STUCK_LOADING_SECONDS = 12d;

  private readonly GameRepo _gameRepo = new();
  private readonly PlayerRepo _playerRepo = new();
  private readonly GameLogic _logic = new();

  private GameLogic.IBinding _binding = null!;
  private GameLogic.State _state = null!;

  private World _world = null!;
  private Hud _hud = null!;

  private double _playedSeconds;
  private double _stuckSeconds;
  private System.Collections.Generic.List<string> _flags = new();
  private bool _captureThumbnailOnNextFrame;
  private string _pendingThumbnailSlot = string.Empty;
  private bool _hudRequestedVisible;

  public string StateLabel { get; private set; } = nameof(GameLogic.State.Standby);

  public override void _EnterTree()
  {
    Bootstrap.Instance.Services.Register<IGameRepo>(_gameRepo);
    Bootstrap.Instance.Services.Register<IPlayerRepo>(_playerRepo);
  }

  public override void _Ready()
  {
    AddToGroup("state");

    _world = GetNode<World>("World");
    _hud = GetNode<Hud>("UI/Hud");

    _binding = _logic.Bind();
    _binding
      .Handle((in GameLogic.Output.QuitGame output) => OnQuitGame())
      .Handle((in GameLogic.Output.UpdateVisibility output) => OnHudVisibilityChanged(output.Visible))
      .Handle((in GameLogic.Output.SetPauseMode output) => OnPauseModeChanged(output.Paused))
      .Handle((in GameLogic.Output.SaveGame output) => OnSave(output.SaveName))
      .Handle((in GameLogic.Output.LoadGame output) => OnLoad(output.SaveName))
      .Handle((in GameLogic.Output.DeleteSave output) => OnDelete(output.SaveName))
      .Handle((in GameLogic.Output.Autosave output) => OnSave(SaveManager.AutosaveSlot))
      .Handle((in GameLogic.Output.Autoload output) => OnLoad(SaveManager.AutosaveSlot))
      .Handle((in GameLogic.Output.Quicksave output) => OnQuicksave())
      .Handle((in GameLogic.Output.Quickload output) => OnQuickload())
      .Handle((in GameLogic.Output.GameOver output) => OnGameOver());

    _binding.When<GameLogic.State>(state =>
    {
      _state = state;
      StateLabel = state.GetType().Name;
      Bootstrap.Instance.Logger.Log($"Состояние игры: {StateLabel}");
      DebugOutput.Log("[DEBUG] Game state changed: " + StateLabel);
    });

    _logic.Set(new GameLogic.Data());
    _logic.Set<IGameRepo>(_gameRepo);
    _logic.Set<IAppRepo>(Bootstrap.Instance.Services.Get<IAppRepo>());
    _logic.Start();

    Bootstrap.Instance.Options.Changed += ApplyHudVisibility;
  }

  public override void _ExitTree()
  {
    Bootstrap.Instance.Options.Changed -= ApplyHudVisibility;
    GetTree().Paused = false;
    _logic.Stop();
    _binding.Dispose();
    _playerRepo.Dispose();
    _gameRepo.Dispose();
  }

  private void OnHudVisibilityChanged(bool visible)
  {
    _hudRequestedVisible = visible;
    ApplyHudVisibility();
  }

  private void ApplyHudVisibility()
    => _hud.Visible = _hudRequestedVisible && Bootstrap.Instance.Options.ShowHud.Value;

  public override void _UnhandledInput(InputEvent @event)
  {
    if (@event.IsActionPressed("pause")
      && _state is GameLogic.State.InGame.Playing or GameLogic.State.InGame.Paused)
    {
      _logic.Input(new GameLogic.Input.OnPauseUserInput());
      GetViewport().SetInputAsHandled();
      return;
    }

    if (_state is not GameLogic.State.InGame.Playing)
    {
      return;
    }

    if (@event.IsActionPressed("quicksave"))
    {
      _gameRepo.Quicksave();
      GetViewport().SetInputAsHandled();
    }
    else if (@event.IsActionPressed("quickload"))
    {
      _gameRepo.Quickload();
      GetViewport().SetInputAsHandled();
    }
  }

  private void OnPauseModeChanged(bool paused)
  {
    DebugOutput.Log("[DEBUG] OnPauseModeChanged: paused=" + paused + ", GetTree().Paused=" + GetTree().Paused);
    GetTree().Paused = paused;
  }

  private void OnSave(string slot)
  {
    var document = CaptureDocument();
    Bootstrap.Instance.Saves.Write(slot, document);

    // The thumbnail is grabbed on the next idle frame: the viewport texture is
    // safe to read only after rendering has finished.
    _captureThumbnailOnNextFrame = true;
    _pendingThumbnailSlot = slot;

    _logic.Input(new GameLogic.Input.OnSaved(slot));
  }

  private void OnLoad(string slot)
  {
    var document = Bootstrap.Instance.Saves.Read(slot);
    if (document is null)
    {
      // Nothing to load: start a fresh run instead of leaving the player stuck.
      Bootstrap.Instance.Logger.Warn($"Сохранение '{slot}' не найдено — начинаем новую игру.");
      _playerRepo.Reset();
      _world.LoadLevel("Level_01");
    }
    else
    {
      RestoreFromDocument(document);
    }
  }

  private void OnQuicksave()
  {
    Bootstrap.Instance.QuickSaves.Store(CaptureDocument());
    Bootstrap.Instance.Logger.Log("Быстрое сохранение создано.");
  }

  private void OnQuickload()
  {
    var document = Bootstrap.Instance.QuickSaves.Document;
    if (document is null)
    {
      Bootstrap.Instance.Logger.Warn("Быстрое сохранение отсутствует — начинаем новую игру.");
      _playerRepo.Reset();
      _world.LoadLevel("Level_01");
      return;
    }

    RestoreFromDocument(document);
  }

  private void OnDelete(string slot) => Bootstrap.Instance.Saves.Delete(slot);

  /// <summary>Builds the chunked save document from the current run.</summary>
  private SaveDocument CaptureDocument()
  {
    var document = _world.CaptureSaveData();

    var playerChunk = new PlayerSaveChunk
    {
      Health = _playerRepo.Health.Value,
      Battery = _playerRepo.Battery.Value,
      Stamina = _playerRepo.Stamina.Value,
    };

    if (_world.TryGetPlayerTransform(out var position, out var yaw))
    {
      playerChunk.X = position.X;
      playerChunk.Y = position.Y;
      playerChunk.Z = position.Z;
      playerChunk.Yaw = yaw;
    }

    document.SetChunk("player", playerChunk);
    document.SetChunk("session", new SessionSaveChunk
    {
      PlayedSeconds = _playedSeconds,
      Flags = _flags,
    });

    return document;
  }

  /// <summary>Applies a save document to the repositories and the world.</summary>
  private void RestoreFromDocument(SaveDocument document)
  {
    var playerChunk = document.GetChunk<PlayerSaveChunk>("player");
    var sessionChunk = document.GetChunk<SessionSaveChunk>("session");

    _playerRepo.Reset();
    if (playerChunk is not null)
    {
      _playerRepo.SetHealth(playerChunk.Health);
      var missingBattery = Math.Max(_playerRepo.MaxBattery.Value - playerChunk.Battery, 0f);
      if (missingBattery > 0f)
      {
        _playerRepo.DrainBattery(missingBattery);
      }
    }

    _playedSeconds = sessionChunk?.PlayedSeconds ?? 0d;
    _flags = sessionChunk?.Flags ?? new();

    _world.LoadFromSave(document);
  }

  public override void _Process(double delta)
  {
    _playedSeconds += delta;
    TrackStuckLoading(delta);

    if (!_captureThumbnailOnNextFrame)
    {
      return;
    }

    _captureThumbnailOnNextFrame = false;
    CaptureThumbnail(_pendingThumbnailSlot);
  }

  /// <summary>
  /// Watchdog: a level that never reports "ready" would leave the tree paused
  /// behind the blackout forever, so force the loading state to finish after a
  /// generous timeout.
  /// </summary>
  private void TrackStuckLoading(double delta)
  {
    if (_state is not GameLogic.State.Loading)
    {
      _stuckSeconds = 0d;
      return;
    }

    _stuckSeconds += delta;
    if (_stuckSeconds < STUCK_LOADING_SECONDS)
    {
      return;
    }

    _stuckSeconds = 0d;
    Bootstrap.Instance.Logger.Warn("Загрузка уровня затянулась — прерываем её.");
    _logic.Input(new GameLogic.Input.Ready());
  }

  /// <summary>Stores a viewport screenshot as the slot thumbnail (best effort).</summary>
  private void CaptureThumbnail(string slot)
  {
    var viewport = GetViewport();
    var image = viewport?.GetTexture()?.GetImage();
    if (image is null)
    {
      return;
    }

    image.Resize(320, 180);
    Bootstrap.Instance.Saves.WriteThumbnail(slot, image);
  }

  private void OnQuitGame()
  {
    _world.UnloadAll();
    OnHudVisibilityChanged(false);
    _playerRepo.Reset();
  }

  private void OnGameOver()
  {
    OnHudVisibilityChanged(false);
  }
}
