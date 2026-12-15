namespace Horror.Logic.Menus;

public partial class MainMenuLogic
{
  public static class Input
  {
    public readonly record struct OnStartGamePressed;
    public readonly record struct OnLoadGamePressed(string SaveName);
    public readonly record struct OnOptionsPressed;
    public readonly record struct OnQuitPressed;
    public readonly record struct Hide;
    public readonly record struct Show;
  }
}
