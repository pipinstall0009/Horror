namespace Horror.Logic.Menus;

using Chickensoft.LogicBlocks;

public partial class PauseMenuLogic
{
  public partial record State
  {
    public partial record Visible : State, IGet<Input.Hide>, IGet<Input.Show>
    {
      public Visible()
      {
        this.OnEnter(() =>
        {
          Output(new Output.UpdateVisibility(true));
          Get<IAppRepo>().ReleaseMouse(nameof(PauseMenuLogic));
        });

        this.OnExit(() => Get<IAppRepo>().CaptureMouse(nameof(PauseMenuLogic)));
      }

      public Transition On(in Input.Hide input) => To<Hidden>();
      public Transition On(in Input.Show input) => ToSelf();
    }
  }
}
