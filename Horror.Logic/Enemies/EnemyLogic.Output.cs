namespace Horror.Logic.Enemies;

public partial class EnemyLogic
{
  public static class Output
  {
    /// <summary>Walk toward an absolute world position at the given speed.</summary>
    public readonly record struct MoveTo(float X, float Z, float Speed);

    /// <summary>Stop moving.</summary>
    public readonly record struct Stop;

    /// <summary>Turn to face a world position.</summary>
    public readonly record struct FaceTo(float X, float Z);

    /// <summary>Deal damage to whatever is in front.</summary>
    public readonly record struct Attack(int Damage);

    /// <summary>The enemy just noticed the player.</summary>
    public readonly record struct Alerted;

    /// <summary>The enemy lost track of the player and is searching.</summary>
    public readonly record struct LostPlayer;

    /// <summary>Asks the view for the next patrol destination.</summary>
    public readonly record struct RequestPatrolTarget;

    /// <summary>The enemy died.</summary>
    public readonly record struct Died;
  }
}
