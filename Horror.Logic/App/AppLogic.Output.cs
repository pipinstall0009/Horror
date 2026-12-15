namespace Horror.Logic;

public partial class AppLogic
{
  public static class Output
  {
    public readonly record struct QuitApp;
    public readonly record struct SetMouseCaptured(bool Captured);
    public readonly record struct SetBlackout(bool On);
  }
}
