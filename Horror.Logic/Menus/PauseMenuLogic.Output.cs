namespace Horror.Logic.Menus;

public partial class PauseMenuLogic
{
  public static class Output
  {
    public readonly record struct UpdateVisibility(bool Visible);
  }
}
