namespace Horror.Gameplay;

/// <summary>
/// Lets global systems (console, menus) turn test enemy spawning on or off
/// while a level is already loaded.
/// </summary>
public interface IEnemySpawnController
{
  void SetEnemiesEnabled(bool enabled);
}
