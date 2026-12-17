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
  private readonly GameLogger _logger;

  public SceneManager(Node host, GameLogger logger)
  {
    _host = host;
    _logger = logger;
  }

  public event Action? PreSceneChanged;

  public string CurrentScenePath { get; private set; } = string.Empty;

  public void ChangeScene(string scenePath)
  {
    try
    {
      PreSceneChanged?.Invoke();
    }
    catch (Exception exception)
    {
      // One bad listener must not strand the game on the old scene.
      _logger.Error(exception, "Обработчик PreSceneChanged упал — смена сцены продолжается.");
    }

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
