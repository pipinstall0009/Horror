namespace Horror.Framework.Modules;

using Godot;

/// <summary>
/// Everything a <see cref="IGameModule"/> may touch while it boots: the host
/// node, the service registry and the logger. Passed to every lifecycle method
/// so modules never have to reach for the <see cref="Bootstrap"/> singleton
/// directly.
/// </summary>
public sealed class ModuleContext
{
  public ModuleContext(Bootstrap bootstrap)
  {
    Bootstrap = bootstrap;
  }

  public Bootstrap Bootstrap { get; }

  public Node Host => Bootstrap;

  public IServiceRegistry Services => Bootstrap.Services;

  public GameLogger Logger => Bootstrap.Logger;
}
