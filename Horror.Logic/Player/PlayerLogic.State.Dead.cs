namespace Horror.Logic.Player;

using Chickensoft.LogicBlocks;
using Horror.Logic.Game;

public partial class PlayerLogic
{
  public partial record State
  {
    /// <summary>The player died.</summary>
    public partial record Dead : State, IGet<Input.Enable>
    {
      public Dead()
      {
        this.OnEnter(() =>
        {
          Output(new Output.SetEnabled(false));
          Output(new Output.Died());
          Get<IGameRepo>().RequestGameOver();
        });
      }

      public Transition On(in Input.Enable input) => To<Enabled>();
    }
  }
}
