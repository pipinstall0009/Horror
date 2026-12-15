namespace Horror.Logic.Player;

using Chickensoft.LogicBlocks;

public partial class PlayerLogic
{
  public partial record State
  {
    /// <summary>Player exists but input is not processed (cutscenes, menus).</summary>
    public partial record Disabled : State, IGet<Input.Enable>
    {
      public Disabled()
      {
        this.OnEnter(() => Output(new Output.SetEnabled(false)));
      }

      public Transition On(in Input.Enable input) => To<Enabled>();
    }
  }
}
