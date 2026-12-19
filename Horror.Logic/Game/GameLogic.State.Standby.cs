namespace Horror.Logic.Game;

using Chickensoft.LogicBlocks;

public partial class GameLogic
{
  public abstract partial record State
  {
    /// <summary>Nothing is loaded, the main menu is in charge.</summary>
    public partial record Standby : State, IGet<Input.Start>
    {
      public Standby()
      {
        OnAttach(() => Get<IGameRepo>().Start += OnGameStartRequested);
        OnDetach(() => Get<IGameRepo>().Start -= OnGameStartRequested);

        // The main menu lives outside the paused game tree: do not freeze the
        // scene tree here, so menu animations and world systems keep running.
        this.OnEnter(() =>
        {
          Get<IAppRepo>().ReleaseMouse(nameof(Standby));
          Get<IGameRepo>().Resume();
        });
        this.OnExit(() => Get<IAppRepo>().CaptureMouse(nameof(Standby)));
      }

      private void OnGameStartRequested() => Input(new Input.Start());

      public Transition On(in Input.Start input) => To<Starting>();
    }
  }
}
