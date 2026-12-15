namespace Horror.Logic;

using System;
using Chickensoft.Collections;

public delegate void BlackoutCallback();

/// <summary>
/// Application-level state shared between the app logic block and the Godot
/// nodes: quitting, mouse capture bookkeeping and screen blackouts.
/// </summary>
public interface IAppRepo
{
  event Action? QuitRequested;
  event Action<BlackoutCallback>? BlackoutRequested;

  IAutoProp<int> MouseReleases { get; }

  void RequestQuit();
  void CaptureMouse();
  void ReleaseMouse();
  void RequestBlackout(BlackoutCallback callback);
}

public class AppRepo : IAppRepo, IDisposable
{
  private readonly AutoProp<int> _mouseReleases = new(0);

  public event Action? QuitRequested;
  public event Action<BlackoutCallback>? BlackoutRequested;

  public IAutoProp<int> MouseReleases => _mouseReleases;

  public void RequestQuit() => QuitRequested?.Invoke();
  public void CaptureMouse() => _mouseReleases.OnNext(Math.Max(0, _mouseReleases.Value - 1));
  public void ReleaseMouse() => _mouseReleases.OnNext(_mouseReleases.Value + 1);
  public void RequestBlackout(BlackoutCallback callback) => BlackoutRequested?.Invoke(callback);

  public void Dispose()
  {
    _mouseReleases.OnCompleted();
    _mouseReleases.Dispose();

    GC.SuppressFinalize(this);
  }
}
