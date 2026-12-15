namespace Horror.Logic.Menus;

using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

public interface IGameOverMenuLogic : ILogicBlock<GameOverMenuLogic.State>;

/// <summary>Game over screen: shows on death, restarts from the last autosave.</summary>
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class GameOverMenuLogic : LogicBlock<GameOverMenuLogic.State>, IGameOverMenuLogic
{
  public override Transition GetInitialState() => To<State.Hidden>();
}
