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
          this.OnEnter(() =>
          {
            var data = Get<Data>();
            Output(new Output.SetSpeedMultiplier(
              data.WantsToCrouch ? 0.45f : data.WantsToSprint ? 1.7f : 1f
            ));
          });
        }
      }
    }
  }
}
