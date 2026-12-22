namespace Horror.Logic.World;

using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

public interface IWorldLogic : ILogicBlock<WorldLogic.State>;

/// <summary>
/// Owns level streaming: which level is loaded, transitions and clearing.
/// </summary>
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class WorldLogic : LogicBlock<WorldLogic.State>, IWorldLogic
{
  public override Transition GetInitialState() => To<State.OutOfWorld>();

  public class Data
  {
    public string? PreviousLevelName { get; set; }
    public string LevelToLoad { get; set; } = "FamilyHome";
    public string DefaultLevel { get; set; } = "FamilyHome";

    /// <summary>Named entrypoint to spawn the player at inside the loaded level.</summary>
    public string? Entrypoint { get; set; }
  }
}
