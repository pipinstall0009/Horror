namespace Horror.Logic.World;

public partial class WorldLogic
{
  public static class Input
  {
    public readonly record struct Transition(string ToLevelName, string? FromLevelName = null, string? Entrypoint = null);
    public readonly record struct LoadLevel(string LevelName);
    public readonly record struct UnloadLevel(string LevelName);
    public readonly record struct OnTransitioned(Transform? Entrypoint = null);
    public readonly record struct Exit;
  }
}
