namespace Horror.Logic.Game;

public partial class GameLogic
{
  public static class Input
  {
    public readonly record struct Ready;
    public readonly record struct LoadFailed(bool ResumePrevious);
    public readonly record struct OnPauseUserInput;
    public readonly record struct OnQuitRequested;
    public readonly record struct Start;
    public readonly record struct OnGameOverTriggered;
    public readonly record struct Save(string SaveName);
    public readonly record struct Load(string SaveName);
    public readonly record struct DeleteSave(string SaveName);
    public readonly record struct Autosave;
    public readonly record struct Autoload;
    public readonly record struct Quicksave;
    public readonly record struct Quickload;
    public readonly record struct OnSaved(string SaveName);
    public readonly record struct QuittingTransitionFinished;
  }
}
