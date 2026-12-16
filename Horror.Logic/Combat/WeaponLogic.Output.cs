namespace Horror.Logic.Combat;

public partial class WeaponLogic
{
  public static class Output
  {
    /// <summary>A shot goes off: the view traces it and applies the damage.</summary>
    public readonly record struct Fire(int Damage, float Range);

    /// <summary>Trigger pulled with an empty magazine.</summary>
    public readonly record struct DryFire;

    public readonly record struct ReloadStarted;

    public readonly record struct ReloadFinished;
  }
}
