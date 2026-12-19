namespace Horror.Logic.Game;

using System;
using Chickensoft.Collections;

/// <summary>
/// Game-wide commands and notifications. UI nodes talk to the repository, the
/// game logic block listens to it and emits outputs for the view layer.
/// </summary>
public interface IGameRepo
{
  event Action? PauseRequested;
  event Action? Start;
  event Action? Starting;
  event Action? Ready;
  event Action? QuitRequested;
  event Action? Quitted;
  event Action? GameOverRequested;
  event Action? GameOver;
  event Action<string>? SaveRequested;
  event Action<string>? LoadRequested;
  event Action<string>? DeleteRequested;
  event Action<string>? Saved;
  event Action<string>? SaveDeleted;
  event Action? AutosaveRequested;
  event Action? AutoloadRequested;
  event Action? QuicksaveRequested;
  event Action? QuickloadRequested;

  IAutoProp<EPauseMode> PauseMode { get; }

  void RequestPause();
  void RequestStart();
  void BroadcastStarting();
  void BroadcastReady();
  void RequestQuit();
  void BroadcastQuitted();
  void RequestGameOver();
  void BroadcastGameOver();
  void Pause(bool pausedByPlayer = false);
  void Resume();
  void Save(string saveName);
  void Load(string saveName);
  void Delete(string saveName);
  void BroadcastSaved(string saveName);
  void BroadcastSaveDeleted(string saveName);
  void Autosave();
  void Autoload();
  void Quicksave();
  void Quickload();
}

public class GameRepo : IGameRepo, IDisposable
{
  private readonly AutoProp<EPauseMode> _pauseMode = new(EPauseMode.NotPaused);

  public event Action? PauseRequested;
  public event Action? Start;
  public event Action? Starting;
  public event Action? Ready;
  public event Action? QuitRequested;
  public event Action? Quitted;
  public event Action? GameOverRequested;
  public event Action? GameOver;
  public event Action<string>? SaveRequested;
  public event Action<string>? LoadRequested;
  public event Action<string>? DeleteRequested;
  public event Action<string>? Saved;
  public event Action<string>? SaveDeleted;
  public event Action? AutosaveRequested;
  public event Action? AutoloadRequested;
  public event Action? QuicksaveRequested;
  public event Action? QuickloadRequested;

  public IAutoProp<EPauseMode> PauseMode => _pauseMode;

  public void RequestPause() => PauseRequested?.Invoke();
  public void RequestStart() => Start?.Invoke();
  public void BroadcastStarting() => Starting?.Invoke();
  public void BroadcastReady() => Ready?.Invoke();
  public void RequestQuit() => QuitRequested?.Invoke();
  public void BroadcastQuitted() => Quitted?.Invoke();
  public void RequestGameOver() => GameOverRequested?.Invoke();
  public void BroadcastGameOver() => GameOver?.Invoke();

  public void Pause(bool pausedByPlayer = false)
    => _pauseMode.OnNext(pausedByPlayer ? EPauseMode.PausedByPlayer : EPauseMode.Paused);

  public void Resume() => _pauseMode.OnNext(EPauseMode.NotPaused);

  public void Save(string saveName) => SaveRequested?.Invoke(saveName);
  public void Load(string saveName) => LoadRequested?.Invoke(saveName);
  public void Delete(string saveName) => DeleteRequested?.Invoke(saveName);
  public void BroadcastSaved(string saveName) => Saved?.Invoke(saveName);
  public void BroadcastSaveDeleted(string saveName) => SaveDeleted?.Invoke(saveName);
  public void Autosave() => AutosaveRequested?.Invoke();
  public void Autoload() => AutoloadRequested?.Invoke();
  public void Quicksave() => QuicksaveRequested?.Invoke();
  public System.Func<bool>? CanQuickload { get; init; }

  public void Quickload()
  {
    if (CanQuickload?.Invoke() != false)
    {
      QuickloadRequested?.Invoke();
    }
  }

  public void Dispose()
  {
    _pauseMode.OnCompleted();
    _pauseMode.Dispose();

    GC.SuppressFinalize(this);
  }
}
