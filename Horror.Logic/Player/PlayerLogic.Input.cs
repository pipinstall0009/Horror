namespace Horror.Logic.Player;

public partial class PlayerLogic
{
  public static class Input
  {
    public readonly record struct Move(float X, float Z);
    public readonly record struct Sprint(bool Wants);
    public readonly record struct Crouch(bool Wants);
    public readonly record struct OnGrounded(bool IsGrounded);
    public readonly record struct ToggleFlashlight;
    public readonly record struct TakeDamage(int Amount);
    public readonly record struct Heal(int Amount);
    public readonly record struct Die;
    public readonly record struct Enable;
    public readonly record struct Disable;
    public readonly record struct PhysicsTick(double Delta);
  }
}
