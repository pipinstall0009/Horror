namespace Horror.Logic.Menus;

public partial class GameOverMenuLogic
{
  public static class Input
  {
    public readonly record struct Show;
    public readonly record struct Hide;
    public readonly record struct OnRetryPressed;
    public readonly record struct OnQuitToMenuPressed;
  }
}
