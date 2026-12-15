namespace Horror.Logic.Player;

using Chickensoft.LogicBlocks;

public partial class PlayerLogic
{
  public partial record State
  {
    public partial record Enabled
    {
      /// <summary>Standing still on the ground.</summary>
      public partial record Idle : Enabled
      {
        public Idle()
        {
          this.OnEnter(() => Output(new Output.SetSpeedMultiplier(1f)));
        }
      }
    }
  }
}
