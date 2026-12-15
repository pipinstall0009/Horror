namespace Horror.Logic.Game;

public partial class GameLogic
{
  public static class Output
  {
    public readonly record struct SetPauseMode(bool Paused);
    public readonly record struct UpdateVisibility(bool Visible);
    public readonly record struct QuitGame;
    public readonly record struct SaveGame(string SaveName);
    public readonly record struct LoadGame(string SaveName);
    public readonly record struct DeleteSave(string SaveName);
    public readonly record struct Autosave;
    public readonly record struct Autoload;
    public readonly record struct Quicksave;
    public readonly record struct Quickload;
    public readonly record struct GameOver;
  }
}
