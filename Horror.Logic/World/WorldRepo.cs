namespace Horror.Logic.World;

using System;

public interface IWorldRepo
{
  event Action<string>? Transitioning;
  event Action<Transform?>? Transitioned;

  void Transition(string toLevelName);
  void BroadcastTransitioned(Transform? entrypoint);
}

public class WorldRepo : IWorldRepo
{
  public event Action<string>? Transitioning;
  public event Action<Transform?>? Transitioned;

  public void Transition(string toLevelName) => Transitioning?.Invoke(toLevelName);
  public void BroadcastTransitioned(Transform? entrypoint) => Transitioned?.Invoke(entrypoint);
}
