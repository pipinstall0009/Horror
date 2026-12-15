namespace Horror.Logic.Menus;

public partial class PauseMenuLogic
{
  public static class Input
  {
    public readonly record struct Show;
    public readonly record struct Hide;
    public readonly record struct OnResumePressed;
    public readonly record struct OnOptionsPressed;
    public readonly record struct OnQuitToMenuPressed;
    public readonly record struct OnQuitToDesktopPressed;
  }
}
