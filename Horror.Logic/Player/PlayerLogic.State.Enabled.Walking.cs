namespace Horror.Logic.Player;

using Chickensoft.LogicBlocks;

public partial class PlayerLogic
{
  public partial record State
  {
    public partial record Enabled
    {
      /// <summary>Moving on the ground; speed depends on sprint / crouch.</summary>
      public partial record Walking : Enabled
      {
        public Walking()
        {
          this.OnEnter(UpdateWalkingSpeed);
        }
      }
    }
  }
}
