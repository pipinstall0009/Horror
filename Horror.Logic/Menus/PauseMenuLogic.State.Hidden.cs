namespace Horror.Logic.Menus;

using Chickensoft.LogicBlocks;
using Horror.Logic.Options;

public partial class PauseMenuLogic
{
  public partial record State
  {
    public partial record Hidden : State, IGet<Input.Show>, IGet<Input.Hide>
    {
      public Hidden()
      {
        this.OnEnter(() =>
        {
          Output(new Output.UpdateVisibility(false));
          Get<IOptionsRepo>().SetOptionsVisible(false);
        });
      }

      public Transition On(in Input.Show input) => To<Visible>();
      public Transition On(in Input.Hide input) => ToSelf();
    }
  }
}
