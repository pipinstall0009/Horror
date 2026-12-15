namespace Horror.Logic.World;

using Chickensoft.LogicBlocks;
using Horror.Logic.Game;

public partial class WorldLogic
{
  public abstract partial record State
  {
    /// <summary>No level is loaded.</summary>
    public record OutOfWorld : State, IGet<Input.Transition>
    {
      public OutOfWorld()
      {
        OnAttach(() =>
        {
          Get<IGameRepo>().Starting += OnGameStarting;
          Get<IWorldRepo>().Transitioning += OnWorldTransitioning;
        });

        OnDetach(() =>
        {
          Get<IGameRepo>().Starting -= OnGameStarting;
          Get<IWorldRepo>().Transitioning -= OnWorldTransitioning;
        });

        this.OnEnter(() => Output(new Output.Clear()));
      }

      private void OnGameStarting()
        => Input(new Input.Transition(Get<Data>().DefaultLevel, null));

      // Direct level transitions (e.g. loading a save from the main menu) also
      // need to work while no level is loaded yet.
      private void OnWorldTransitioning(WorldTransition transition)
        => Input(new Input.Transition(transition.LevelName, null, transition.Entrypoint));

      public Transition On(in Input.Transition input)
      {
        var data = Get<Data>();
        data.PreviousLevelName = input.FromLevelName;
        data.LevelToLoad = input.ToLevelName;
        data.Entrypoint = input.Entrypoint;
        return To<Transitioning>();
      }
    }
  }
}
