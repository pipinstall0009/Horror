namespace Horror.Logic.Combat;

public partial class WeaponLogic
{
  public static class Input
  {
    public readonly record struct Tick(double Delta);

    public readonly record struct TriggerDown;

    public readonly record struct Reload;
  }
}
