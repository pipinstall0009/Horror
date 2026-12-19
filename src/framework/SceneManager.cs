namespace Horror.Framework;

using System;
using Godot;

/// <summary>
/// Owns scene switching and notifies listeners so scene-scoped services can be
/// cleared once the engine accepts the transition.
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

  public event Action? SceneChangeAccepted;

  public string CurrentScenePath { get; private set; } = string.Empty;

  public bool ChangeScene(string scenePath)
  {
    if (!ResourceLoader.Exists(scenePath) || _host.GetTree().ChangeSceneToFile(scenePath) != Error.Ok)
    {
      _logger.Warn($"Сцена недоступна: {scenePath}");
      return false;
    }

    // Godot adds the replacement scene at the end of the frame.
    CurrentScenePath = scenePath;
    try
    {
      SceneChangeAccepted?.Invoke();
    }
    catch (Exception exception)
    {
      // One bad listener must not strand the game on the old scene.
      _logger.Error(exception, "Обработчик SceneChangeAccepted упал — смена сцены продолжается.");
    }

    return true;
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
