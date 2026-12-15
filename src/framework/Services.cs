namespace Horror.Framework;

using System;
using System.Collections.Generic;

/// <summary>
/// Scene-scoped service registry. Services are registered by nodes that enter
/// the tree and are cleared whenever the active scene changes, which prevents
/// stale references between levels.
/// </summary>
public sealed class Services
{
  private readonly Dictionary<Type, object> _services = new();

  public void Register<T>(T service) where T : class
    => _services[typeof(T)] = service;

  public void Unregister<T>() where T : class
    => _services.Remove(typeof(T));

  public T Get<T>() where T : class
  {
    if (_services.TryGetValue(typeof(T), out var service))
    {
      return (T)service;
    }

    throw new InvalidOperationException(
      $"Service '{typeof(T).Name}' is not registered for the current scene."
    );
  }

  public bool TryGet<T>(out T? service) where T : class
  {
    if (_services.TryGetValue(typeof(T), out var found))
    {
      service = (T)found;
      return true;
    }

    service = null;
    return false;
  }

  public void Clear() => _services.Clear();
}
