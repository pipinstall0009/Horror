namespace Horror.Logic.Menus;

using Chickensoft.LogicBlocks;

public partial class GameOverMenuLogic
{
  public partial record State
  {
    public partial record Hidden : State, IGet<Input.Show>, IGet<Input.Hide>
    {
      public Hidden()
      {
        this.OnEnter(() => Output(new Output.UpdateVisibility(false)));
      }

      public Transition On(in Input.Show input) => To<Visible>();
      public Transition On(in Input.Hide input) => ToSelf();
    }
  }
}
