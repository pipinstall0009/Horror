namespace Horror.Logic;

using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

public interface IAppLogic : ILogicBlock<AppLogic.State>;

/// <summary>
/// Top-level application state machine: owns quitting and screen blackouts.
/// </summary>
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class AppLogic : LogicBlock<AppLogic.State>, IAppLogic
{
  public override Transition GetInitialState() => To<State>();

  public class Data
  {
    public BlackoutCallback? Callback;
  }
}
