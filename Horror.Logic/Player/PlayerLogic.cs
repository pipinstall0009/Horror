namespace Horror.Logic.Player;

using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

public interface IPlayerLogic : ILogicBlock<PlayerLogic.State>;

/// <summary>
/// Player state machine: disabled / enabled (idle, walking, airborne) and dead.
/// The physics controller in the Godot layer feeds inputs and reads outputs.
/// </summary>
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class PlayerLogic : LogicBlock<PlayerLogic.State>, IPlayerLogic
{
  public override Transition GetInitialState() => To<State.Disabled>();

  public class Data
  {
    public float MoveDirectionX { get; set; }
    public float MoveDirectionZ { get; set; }
    public bool WantsToSprint { get; set; }
    public bool WantsToCrouch { get; set; }
    public bool IsGrounded { get; set; }
    public bool FlashlightOn { get; set; }
  }
}
