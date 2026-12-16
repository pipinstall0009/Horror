namespace Horror.Logic.Enemies;

public partial class EnemyLogic
{
  public static class Input
  {
    /// <summary>Advances cooldowns and search timers.</summary>
    public readonly record struct Tick(double Delta);

    /// <summary>Perception snapshot, sent every physics frame by the view.</summary>
    public readonly record struct Perception(bool PlayerVisible, float Distance, float PlayerX, float PlayerZ);

    /// <summary>Answer to a patrol request: where to walk next.</summary>
    public readonly record struct PatrolTarget(float X, float Z);

    /// <summary>The enemy took damage, so it becomes aware of the player.</summary>
    public readonly record struct Aggro;

    /// <summary>Health reached zero in the repository.</summary>
    public readonly record struct OnDied;

    /// <summary>
    /// The enemy was hit hard enough to be knocked about: it stops acting for the
    /// given time. Heavy attacks and point-blank shots send this.
    /// </summary>
    public readonly record struct Stagger(double Seconds);
  }
}
