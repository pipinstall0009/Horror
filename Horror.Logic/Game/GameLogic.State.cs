namespace Horror.Logic.Game;

using Chickensoft.LogicBlocks;

public partial class GameLogic
{
  public abstract partial record State : StateLogic<State>,
    IGet<Input.LoadFailed>,
    IGet<Input.Load>,
    IGet<Input.OnSaved>,
    IGet<Input.DeleteSave>
  {
    protected State()
    {
      OnAttach(() =>
      {
        var game = Get<IGameRepo>();
        game.PauseMode.Sync += OnGamePausedSync;
        game.QuitRequested += OnGameQuitRequested;
        game.LoadRequested += OnGameLoadRequested;
        game.DeleteRequested += OnGameDeleteRequested;
      });

      OnDetach(() =>
      {
        var game = Get<IGameRepo>();
        game.PauseMode.Sync -= OnGamePausedSync;
        game.QuitRequested -= OnGameQuitRequested;
        game.LoadRequested -= OnGameLoadRequested;
        game.DeleteRequested -= OnGameDeleteRequested;
      });
    }

    private void OnGameDeleteRequested(string saveName) => Input(new Input.DeleteSave(saveName));
    private void OnGameLoadRequested(string saveName) => Input(new Input.Load(saveName));
    private void OnGameQuitRequested() => Input(new Input.OnQuitRequested());

    protected virtual void OnGamePausedSync(EPauseMode state)
      => Output(new Output.SetPauseMode(state != EPauseMode.NotPaused));

    public Transition On(in Input.LoadFailed input)
    {
      if (input.ResumePrevious)
      {
        return To<InGame.Playing>();
      }

      Get<IGameRepo>().BroadcastQuitted();
      Output(new Output.UpdateVisibility(false));
      return To<Standby>();
    }

    public Transition On(in Input.Load input)
    {
      var data = Get<Data>();
      data.SaveName = input.SaveName;
      data.LoadType = ELoadType.Manual;
      return To<Loading>();
    }

    public Transition On(in Input.OnSaved input)
    {
      Get<IGameRepo>().BroadcastSaved(input.SaveName);
      return ToSelf();
    }

    public Transition On(in Input.DeleteSave input)
    {
      Output(new Output.DeleteSave(input.SaveName));
      Get<IGameRepo>().BroadcastSaveDeleted(input.SaveName);
      return ToSelf();
    }
  }
}
