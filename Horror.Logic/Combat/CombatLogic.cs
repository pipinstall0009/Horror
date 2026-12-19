namespace Horror.Logic.Combat;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

public interface ICombatLogic : ILogicBlock<CombatLogic.State>;

/// <summary>
/// The player's fighting state machine: fire modes (single, automatic, burst),
/// reloading (including cancel-into-melee), melee combos with a heavy attack,
/// blocking and parrying, and hit reactions.
/// <para>
/// Everything arrives through inputs and everything the view must do leaves
/// through outputs, so the whole combat feel is unit-testable without a scene.
/// Numbers live in <see cref="WeaponStats"/> / <see cref="MeleeStats"/> and the
/// maths in <see cref="Ballistics"/>; live state lives in
/// <see cref="ICombatRepo"/>.
/// </para>
/// </summary>
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class CombatLogic : LogicBlock<CombatLogic.State>, ICombatLogic
{
  public override Transition GetInitialState() => To<State.Idle>();

  public class Data
  {
    /// <summary>Trigger state of the previous tick, for rising-edge detection.</summary>
    public bool TriggerHeld { get; set; }

    /// <summary>Stamina reported by the last tick, so attacks can be gated.</summary>
    public float Stamina { get; set; } = 100f;

    /// <summary>Lockout length of the most recent hit reaction.</summary>
    public double StaggerSeconds { get; set; } = 0.55d;

    /// <summary>Start a reload automatically when the trigger is pulled dry.</summary>
    public bool AutoReload { get; set; } = true;

    /// <summary>Melee attack the current windup will land.</summary>
    public EMeleeAttack PendingAttack { get; set; }

    /// <summary>Position in the light-attack combo, advanced when a hit lands.</summary>
    public int ComboStep { get; set; }

    /// <summary>Deterministic RNG for jam rolls.</summary>
    public Random Random { get; set; } = new(0);
  }
}
