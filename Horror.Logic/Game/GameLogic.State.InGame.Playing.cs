namespace Horror.Logic.Game;

using Chickensoft.LogicBlocks;

public partial class GameLogic
{
  public partial record State
  {
    public abstract partial record InGame
    {
      /// <summary>The game runs, input is captured and the HUD is visible.</summary>
      public record Playing : InGame,
        IGet<Input.OnPauseUserInput>,
        IGet<Input.Quicksave>,
        IGet<Input.Quickload>
      {
        public Playing()
        {
          OnAttach(() =>
          {
            var game = Get<IGameRepo>();
            game.PauseRequested += OnPauseRequested;
            game.QuicksaveRequested += OnQuicksaveRequested;
            game.QuickloadRequested += OnQuickloadRequested;
          });

          OnDetach(() =>
          {
            var game = Get<IGameRepo>();
            game.PauseRequested -= OnPauseRequested;
            game.QuicksaveRequested -= OnQuicksaveRequested;
            game.QuickloadRequested -= OnQuickloadRequested;
          });

          this.OnEnter(() =>
          {
            var game = Get<IGameRepo>();
            game.Resume();
            Output(new Output.UpdateVisibility(true));
          });
        }

        private void OnPauseRequested() => Input(new Input.OnPauseUserInput());
        private void OnQuicksaveRequested() => Input(new Input.Quicksave());
        private void OnQuickloadRequested() => Input(new Input.Quickload());

        public Transition On(in Input.OnPauseUserInput input) => To<Paused>();

        public Transition On(in Input.Quicksave input)
        {
          Output(new Output.Quicksave());
          return ToSelf();
        }

        public Transition On(in Input.Quickload input)
        {
          Get<Data>().LoadType = ELoadType.Quick;
          return To<Loading>();
        }
      }
    }
  }
}
