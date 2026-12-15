namespace Horror.Logic.World;

using Chickensoft.LogicBlocks;
using Horror.Logic.Game;

public partial class WorldLogic
{
  public abstract partial record State
  {
    /// <summary>A new level is being streamed in; the game is paused meanwhile.</summary>
    public record Transitioning : State, IGet<Input.OnTransitioned>, IGet<Input.Exit>
    {
      public Transitioning()
      {
        OnAttach(() => Get<IGameRepo>().Quitted += OnGameQuitted);
        OnDetach(() => Get<IGameRepo>().Quitted -= OnGameQuitted);

        this.OnEnter(() =>
        {
          Get<IGameRepo>().Pause();
          Output(new Output.TransitionLevel(Get<Data>().LevelToLoad));
        });

        this.OnExit(() => Get<IGameRepo>().Resume());
      }

      private void OnGameQuitted() => Input(new Input.Exit());

      public Transition On(in Input.OnTransitioned input)
      {
        Get<IWorldRepo>().BroadcastTransitioned(input.Entrypoint);
        return To<InWorld>();
      }

      public Transition On(in Input.Exit input) => To<OutOfWorld>();
    }
  }
}
