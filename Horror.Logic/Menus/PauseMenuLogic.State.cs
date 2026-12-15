namespace Horror.Logic.Menus;

using Chickensoft.LogicBlocks;
using Horror.Logic.Game;
using Horror.Logic.Options;

public partial class PauseMenuLogic
{
  public partial record State : StateLogic<State>,
    IGet<Input.OnResumePressed>,
    IGet<Input.OnOptionsPressed>,
    IGet<Input.OnQuitToMenuPressed>,
    IGet<Input.OnQuitToDesktopPressed>
  {
    public State()
    {
      OnAttach(() =>
      {
        var game = Get<IGameRepo>();
        game.PauseMode.Sync += OnGamePausedSync;
        game.Quitted += OnGameQuitted;
      });

      OnDetach(() =>
      {
        var game = Get<IGameRepo>();
        game.PauseMode.Sync -= OnGamePausedSync;
        game.Quitted -= OnGameQuitted;
      });
    }

    public Transition On(in Input.OnResumePressed input)
    {
      Get<IGameRepo>().Resume();
      return ToSelf();
    }

    public Transition On(in Input.OnOptionsPressed input)
    {
      Get<IOptionsRepo>().SetOptionsVisible(true);
      return ToSelf();
    }

    public Transition On(in Input.OnQuitToMenuPressed input)
    {
      Get<IGameRepo>().RequestQuit();
      return ToSelf();
    }

    public Transition On(in Input.OnQuitToDesktopPressed input)
    {
      Get<IAppRepo>().RequestQuit();
      return ToSelf();
    }

    private void OnGamePausedSync(EPauseMode state)
    {
      if (state == EPauseMode.PausedByPlayer)
      {
        Input(new Input.Show());
      }
      else
      {
        Input(new Input.Hide());
      }
    }

    private void OnGameQuitted() => Output(new Output.UpdateVisibility(false));
  }
}
