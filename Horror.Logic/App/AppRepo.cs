namespace Horror.Logic;

using System;
using System.Collections.Generic;

public delegate void BlackoutCallback();

/// <summary>
/// Application-level state shared between the app logic block and the Godot
/// nodes: quitting, mouse capture bookkeeping and screen blackouts.
/// </summary>
public interface IAppRepo
{
  event Action? QuitRequested;
  event Action<BlackoutCallback>? BlackoutRequested;

  /// <summary>Number of owners currently holding the mouse cursor visible.</summary>
  IReadOnlyValue<int> MouseReleases { get; }

  void RequestQuit();
  void CaptureMouse(string owner);
  void ReleaseMouse(string owner);
  void RequestBlackout(BlackoutCallback callback);
}

public class AppRepo : IAppRepo, IDisposable
{
  private readonly ObservableValue<int> _mouseReleases = new(0);
  private readonly HashSet<string> _mouseReleaseOwners = new();

  public event Action? QuitRequested;
  public event Action<BlackoutCallback>? BlackoutRequested;

  public IReadOnlyValue<int> MouseReleases => _mouseReleases;

  public void RequestQuit() => QuitRequested?.Invoke();

  public void CaptureMouse(string owner)
  {
    // Only the owner that released the cursor can take it back; repeated calls
    // are ignored so one system cannot cancel another system's release.
    if (_mouseReleaseOwners.Remove(owner))
    {
      _mouseReleases.Set(_mouseReleaseOwners.Count);
    }
  }

  public void ReleaseMouse(string owner)
  {
    if (_mouseReleaseOwners.Add(owner))
    {
      _mouseReleases.Set(_mouseReleaseOwners.Count);
    }
  }

  public void RequestBlackout(BlackoutCallback callback) => BlackoutRequested?.Invoke(callback);

  public void Dispose()
  {
    _mouseReleaseOwners.Clear();
    _mouseReleases.Dispose();

    GC.SuppressFinalize(this);
  }
}
