namespace Horror.Framework.Modules;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Owns the ordered module list and drives the boot/lifecycle phases. Keeps
/// <see cref="Bootstrap"/> free of per-system wiring.
/// </summary>
public sealed class ModuleHost : IDisposable
{
  private readonly List<IGameModule> _modules;

  public ModuleHost(IEnumerable<IGameModule> modules)
  {
    _modules = modules.OrderBy(module => module.Order).ToList();
  }

  public IReadOnlyList<IGameModule> Modules => _modules;

  public T Get<T>() where T : class, IGameModule
    => _modules.OfType<T>().FirstOrDefault()
      ?? throw new InvalidOperationException($"Модуль '{typeof(T).Name}' не зарегистрирован.");

  public void RegisterServices(ModuleContext context)
  {
    foreach (var module in _modules)
    {
      module.RegisterServices(context);
    }
  }

  public void Initialize(ModuleContext context)
  {
    foreach (var module in _modules)
    {
      module.Initialize(context);
    }
  }

  public void RegisterCommands(GameConsole console, ModuleContext context)
  {
    foreach (var module in _modules)
    {
      module.RegisterCommands(console, context);
    }
  }

  public void Process(double delta)
  {
    for (var i = 0; i < _modules.Count; i++)
    {
      _modules[i].Process(delta);
    }
  }

  public void Dispose()
  {
    // Reverse order so later modules release before their dependencies.
    for (var i = _modules.Count - 1; i >= 0; i--)
    {
      _modules[i].Dispose();
    }
  }
}
