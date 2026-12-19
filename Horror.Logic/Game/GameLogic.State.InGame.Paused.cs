namespace Horror.Logic.Game;

using Chickensoft.LogicBlocks;

public partial class GameLogic
{
  public partial record State
  {
    public abstract partial record InGame
    {
      /// <summary>The game is paused by the player.</summary>
      public partial record Paused : InGame, IGet<Input.OnPauseUserInput>
      {
        // Death and the quit transition also freeze the world but own different UI.
        public bool IsPlayerPause => GetType() == typeof(Paused);

        public Paused()
        {
          OnAttach(() => Get<IGameRepo>().PauseMode.Changed += OnGamePausedChanged);
          OnDetach(() => Get<IGameRepo>().PauseMode.Changed -= OnGamePausedChanged);

          this.OnEnter(() =>
          {
            if (IsPlayerPause)
            {
              Get<IAppRepo>().ReleaseMouse(nameof(Paused));
              Get<IGameRepo>().QuicksaveRequested += OnQuicksave;
            }

            Get<IGameRepo>().Pause(true);
            Output(new Output.UpdateVisibility(false));
          });

          this.OnExit(() =>
          {
            if (IsPlayerPause)
            {
              Get<IGameRepo>().QuicksaveRequested -= OnQuicksave;
              Get<IAppRepo>().CaptureMouse(nameof(Paused));
            }
          });
        }

        private void OnQuicksave() => Output(new Output.Quicksave());

        public Transition On(in Input.OnPauseUserInput input) => To<Playing>();

        private void OnGamePausedChanged(EPauseMode state)
        {
          if (state == EPauseMode.NotPaused)
          {
            Input(new Input.OnPauseUserInput());
          }
        }
      }
    }
  }
}
