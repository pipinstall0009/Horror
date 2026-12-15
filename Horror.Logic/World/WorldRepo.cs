namespace Horror.Logic.World;

using System;

public interface IWorldRepo
{
  event Action<WorldTransition>? Transitioning;
  event Action<Transform?>? Transitioned;

  void Transition(string toLevelName, string? entrypoint = null);
  void BroadcastTransitioned(Transform? entrypoint);
}

/// <summary>A world transition request: target level plus optional entrypoint.</summary>
public readonly record struct WorldTransition(string LevelName, string? Entrypoint);

public class WorldRepo : IWorldRepo
{
  public event Action<WorldTransition>? Transitioning;
  public event Action<Transform?>? Transitioned;

  public void Transition(string toLevelName, string? entrypoint = null)
    => Transitioning?.Invoke(new WorldTransition(toLevelName, entrypoint));

  public void BroadcastTransitioned(Transform? entrypoint) => Transitioned?.Invoke(entrypoint);
}
