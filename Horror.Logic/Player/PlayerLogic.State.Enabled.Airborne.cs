namespace Horror.Logic.Player;

using Chickensoft.LogicBlocks;

public partial class PlayerLogic
{
  public partial record State
  {
    public partial record Enabled
    {
      /// <summary>Not touching the ground.</summary>
      public partial record Airborne : Enabled
      {
        public Airborne()
        {
          this.OnEnter(() => Output(new Output.SetSpeedMultiplier(1f)));
        }
      }
    }
  }
}
