namespace Horror.Logic.Game;

using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

public interface IGameLogic : ILogicBlock<GameLogic.State>;

/// <summary>
/// Game-wide flow: starting, loading, playing, pausing and quitting.
/// </summary>
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class GameLogic : LogicBlock<GameLogic.State>, IGameLogic
{
  public override Transition GetInitialState() => To<State.Standby>();
}
