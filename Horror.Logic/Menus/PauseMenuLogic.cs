namespace Horror.Logic.Menus;

using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

public interface IPauseMenuLogic : ILogicBlock<PauseMenuLogic.State>;

/// <summary>Pause menu: follows the game pause mode and forwards button intents.</summary>
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class PauseMenuLogic : LogicBlock<PauseMenuLogic.State>, IPauseMenuLogic
{
  public override Transition GetInitialState() => To<State.Hidden>();
}
