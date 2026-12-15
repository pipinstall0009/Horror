namespace Horror.Logic.Game;

using Chickensoft.LogicBlocks;

public partial class GameLogic
{
  public abstract partial record State
  {
    public partial record InGame
    {
      public partial record Paused
      {
        /// <summary>The player died: the game over screen takes over.</summary>
        public partial record Over : Paused, IGet<Input.OnQuitRequested>
        {
          public Over()
          {
            this.OnEnter(() =>
            {
              var game = Get<IGameRepo>();
              game.BroadcastGameOver();
              game.Pause();
              Get<IAppRepo>().ReleaseMouse(nameof(GameLogic));
              Output(new Output.GameOver());
            });

            this.OnExit(() => Get<IAppRepo>().CaptureMouse(nameof(GameLogic)));
          }
        }
      }
    }
  }
}
