namespace Horror.Logic.Menus;

using Chickensoft.LogicBlocks;
using Horror.Logic.Game;

public partial class GameOverMenuLogic
{
  public partial record State : StateLogic<State>,
    IGet<Input.OnRetryPressed>,
    IGet<Input.OnQuitToMenuPressed>
  {
    public State()
    {
      OnAttach(() =>
      {
        var game = Get<IGameRepo>();
        game.GameOver += OnGameOver;
        game.Quitted += OnGameQuitted;
      });

      OnDetach(() =>
      {
        var game = Get<IGameRepo>();
        game.GameOver -= OnGameOver;
        game.Quitted -= OnGameQuitted;
      });
    }

    private void OnGameOver() => Input(new Input.Show());
    private void OnGameQuitted() => Input(new Input.Hide());

    public Transition On(in Input.OnRetryPressed input)
    {
      Get<IGameRepo>().Autoload();
      return To<Hidden>();
    }

    public Transition On(in Input.OnQuitToMenuPressed input)
    {
      Get<IGameRepo>().RequestQuit();
      return ToSelf();
    }
  }
}
