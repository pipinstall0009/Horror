namespace Horror.Logic.World;

public partial class WorldLogic
{
  public static class Output
  {
    public readonly record struct TransitionLevel(string LevelName, string? FromLevelName = null, string? Entrypoint = null);
    public readonly record struct Clear;
  }
}
