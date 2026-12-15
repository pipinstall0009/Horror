namespace Horror.Logic.World;

using Chickensoft.LogicBlocks;

public partial class WorldLogic
{
  public abstract partial record State : StateLogic<State>
  {
  }
}
