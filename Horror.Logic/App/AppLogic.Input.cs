namespace Horror.Logic;

public partial class AppLogic
{
  public static class Input
  {
    public readonly record struct BlackoutRequested(BlackoutCallback Callback);
    public readonly record struct BlackoutFinished;
  }
}
