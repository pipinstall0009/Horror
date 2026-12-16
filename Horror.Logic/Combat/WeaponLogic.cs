namespace Horror.Logic.Combat;

using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

public interface IWeaponLogic : ILogicBlock<WeaponLogic.State>;

/// <summary>
/// Weapon timing as a state machine: ready, cooling down between shots, reloading
/// and empty. Ammo counts live in <see cref="IWeaponRepo"/>; the block decides
/// when a shot or a reload is allowed, which makes the fire-rate rules unit
/// testable without a scene.
/// </summary>
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class WeaponLogic : LogicBlock<WeaponLogic.State>, IWeaponLogic
{
  public override Transition GetInitialState() => To<State.Idle>();

  public class Data
  {
    public float FireInterval { get; set; } = 0.25f;
    public double ReloadSeconds { get; set; } = 1.6d;
    public int Damage { get; set; } = 22;
    public float Range { get; set; } = 60f;
  }
}
