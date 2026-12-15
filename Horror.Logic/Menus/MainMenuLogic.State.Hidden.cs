namespace Horror.Logic.Menus;

using Chickensoft.LogicBlocks;
using Horror.Logic.Game;

public partial class MainMenuLogic
{
  public partial record State
  {
    public partial record Hidden : State, IGet<Input.Show>, IGet<Input.Hide>
    {
      public Hidden()
      {
        OnAttach(() => Get<IGameRepo>().Quitted += OnGameQuitted);
        OnDetach(() => Get<IGameRepo>().Quitted -= OnGameQuitted);

        this.OnEnter(() => Output(new Output.UpdateVisibility(false)));
      }

      private void OnGameQuitted() => Input(new Input.Show());

      public Transition On(in Input.Show input) => To<Visible>();
      public Transition On(in Input.Hide input) => ToSelf();
    }
  }
}
