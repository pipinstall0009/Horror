namespace Horror.Logic.Player;

public partial class PlayerLogic
{
  public static class Output
  {
    public readonly record struct SetEnabled(bool Enabled);
    public readonly record struct SetSpeedMultiplier(float Multiplier);
    public readonly record struct SetCrouched(bool Crouched);
    public readonly record struct SetFlashlight(bool On);
    public readonly record struct PlayFootstep;
    public readonly record struct Damaged(int Health);
    public readonly record struct Healed(int Health);
    public readonly record struct Died;
  }
}
