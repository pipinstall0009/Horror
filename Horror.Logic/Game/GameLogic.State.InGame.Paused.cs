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
        public Paused()
        {
          OnAttach(() => Get<IGameRepo>().PauseMode.Changed += OnGamePausedChanged);
          OnDetach(() => Get<IGameRepo>().PauseMode.Changed -= OnGamePausedChanged);

          this.OnEnter(() =>
          {
            Get<IGameRepo>().Pause(true);
            Output(new Output.UpdateVisibility(false));
          });
        }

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
