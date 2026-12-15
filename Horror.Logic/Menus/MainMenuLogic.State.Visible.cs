namespace Horror.Logic.Menus;

using Chickensoft.LogicBlocks;
using Horror.Logic.Game;

public partial class MainMenuLogic
{
  public partial record State
  {
    public partial record Visible : State, IGet<Input.Hide>, IGet<Input.Show>
    {
      public Visible()
      {
        OnAttach(() => Get<IGameRepo>().Starting += OnGameStarting);
        OnDetach(() => Get<IGameRepo>().Starting -= OnGameStarting);

        this.OnEnter(() =>
        {
          Output(new Output.UpdateVisibility(true));
          Get<IAppRepo>().ReleaseMouse(nameof(MainMenuLogic));
        });

        this.OnExit(() => Get<IAppRepo>().CaptureMouse(nameof(MainMenuLogic)));
      }

      private void OnGameStarting() => Input(new Input.Hide());

      public Transition On(in Input.Hide input) => To<Hidden>();
      public Transition On(in Input.Show input) => ToSelf();
    }
  }
}
