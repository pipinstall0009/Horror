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
  private readonly GameRepo _gameRepo = new();
  private readonly PlayerRepo _playerRepo = new();
  private readonly GameLogic _logic = new();

  private GameLogic.IBinding _binding = null!;
  private GameLogic.State _state = null!;

  private World _world = null!;
  private Hud _hud = null!;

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
      .Handle((in GameLogic.Output.UpdateVisibility output) => _hud.Visible = output.Visible)
      .Handle((in GameLogic.Output.SetPauseMode output) => OnPauseModeChanged(output.Paused))
      .Handle((in GameLogic.Output.SaveGame output) => OnSave(output.SaveName))
      .Handle((in GameLogic.Output.LoadGame output) => OnLoad(output.SaveName))
      .Handle((in GameLogic.Output.DeleteSave output) => OnDelete(output.SaveName))
      .Handle((in GameLogic.Output.Autosave output) => OnSave(SaveManager.AutosaveSlot))
      .Handle((in GameLogic.Output.Autoload output) => OnLoad(SaveManager.AutosaveSlot))
      .Handle((in GameLogic.Output.Quicksave output) => OnSave(SaveManager.QuicksaveSlot))
      .Handle((in GameLogic.Output.Quickload output) => OnLoad(SaveManager.QuicksaveSlot))
      .Handle((in GameLogic.Output.GameOver output) => OnGameOver());

    _binding.When<GameLogic.State>(state =>
    {
      _state = state;
      StateLabel = state.GetType().Name;
      Bootstrap.Instance.Logger.Log($"Game state: {StateLabel}");
    });

    _logic.Set(new GameLogic.Data());
    _logic.Set<IGameRepo>(_gameRepo);
    _logic.Set<IAppRepo>(Bootstrap.Instance.Services.Get<IAppRepo>());
    _logic.Start();
  }

  public override void _ExitTree()
  {
    GetTree().Paused = false;
    _logic.Stop();
    _binding.Dispose();
    _playerRepo.Dispose();
    _gameRepo.Dispose();
  }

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
    GetTree().Paused = paused;
  }

  private void OnSave(string slot)
  {
    var data = _world.CaptureSaveData();
    data.Health = _playerRepo.Health.Value;
    data.Battery = _playerRepo.Battery.Value;
    Bootstrap.Instance.Saves.Write(slot, data);
    _logic.Input(new GameLogic.Input.OnSaved(slot));
  }

  private void OnLoad(string slot)
  {
    var data = Bootstrap.Instance.Saves.Read(slot);
    if (data is null)
    {
      // Nothing to load: start a fresh run instead of leaving the player stuck.
      Bootstrap.Instance.Logger.Warn($"Сохранение '{slot}' не найдено — начинаем новую игру.");
      _playerRepo.Reset();
      _world.LoadLevel("Level_01");
    }
    else
    {
      _world.LoadFromSave(data);
      _playerRepo.Reset();
      _playerRepo.SetHealth(data.Health);
      var missingBattery = Math.Max(_playerRepo.MaxBattery.Value - data.Battery, 0f);
      if (missingBattery > 0f)
      {
        _playerRepo.DrainBattery(missingBattery);
      }
    }
  }

  private void OnDelete(string slot) => Bootstrap.Instance.Saves.Delete(slot);

  private void OnQuitGame()
  {
    GetTree().Paused = false;
    _world.UnloadAll();
    _hud.Visible = false;
    _playerRepo.Reset();
  }

  private void OnGameOver()
  {
    _hud.Visible = false;
  }
}
