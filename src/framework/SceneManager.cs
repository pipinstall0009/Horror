namespace Horror.Framework;

using System;
using Godot;

/// <summary>
/// Owns scene switching and notifies listeners so scene-scoped services can be
/// cleared before the old scene is unloaded.
/// </summary>
public sealed class SceneManager
{
  private readonly Node _host;

  public SceneManager(Node host)
  {
    _host = host;
  }

  public event Action? PreSceneChanged;

  public string CurrentScenePath { get; private set; } = string.Empty;

  public void ChangeScene(string scenePath)
  {
    PreSceneChanged?.Invoke();
    CurrentScenePath = scenePath;
    _host.GetTree().ChangeSceneToFile(scenePath);
  }

  public void ReloadCurrentScene()
  {
    var path = _host.GetTree().CurrentScene?.SceneFilePath ?? string.Empty;
    if (!string.IsNullOrEmpty(path))
    {
      ChangeScene(path);
    }
  }
}
