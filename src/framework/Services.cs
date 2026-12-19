namespace Horror.Framework;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Scoped service registry used by the framework and by scene-scoped systems.
/// <para>
/// Two scopes exist:
/// <list type="bullet">
/// <item><b>App scope</b> — registered by <see cref="IGameModule"/>s at boot and
/// kept for the whole process (logging, audio, saves, options…).</item>
/// <item><b>Scene scope</b> — registered by nodes that enter the tree (repos owned
/// by App/Game/World). Cleared automatically when the active scene changes so a
/// stale repo can never leak into the next scene.</item>
/// </list>
/// </para>
/// Dependencies can be declared with <see cref="Require{T}"/> and checked with
/// <see cref="Validate"/> so a missing registration is reported once, by name,
/// instead of throwing in the middle of gameplay.
/// </summary>
public interface IServiceRegistry
{
  /// <summary>Registers a service that lives for the whole application run.</summary>
  void RegisterApp<T>(T service) where T : class;

  /// <summary>Registers a service owned by the current scene.</summary>
  void RegisterScene<T>(T service) where T : class;

  /// <summary>Back-compat alias for <see cref="RegisterScene{T}"/>.</summary>
  void Register<T>(T service) where T : class;

  /// <summary>
  /// Adds a contribution of a type. Unlike <see cref="Register{T}"/>, several may
  /// coexist, which is how an independent system extends a collection without the
  /// owner of that collection knowing about it (save chunks, for instance).
  /// </summary>
  void Contribute<T>(T contribution) where T : class;

  /// <summary>Every contribution of a type, in the order they were added.</summary>
  IReadOnlyList<T> GetAll<T>() where T : class;

  void UnregisterScene<T>() where T : class;

  /// <summary>Resolves from the scene scope, then the app scope.</summary>
  T Get<T>() where T : class;

  /// <summary>Resolves from the scene scope, then the app scope.</summary>
  bool TryGet<T>(out T? service) where T : class;

  /// <summary>Resolves strictly from the app scope.</summary>
  T GetApp<T>() where T : class;

  bool Contains<T>() where T : class;

  /// <summary>Declares a dependency that must be present before the scene runs.</summary>
  void Require<T>() where T : class;

  void ClearScene();

  void ClearAll();

  /// <summary>Names of every required service that is currently missing.</summary>
  IReadOnlyList<string> Validate();

  IEnumerable<Type> RegisteredTypes { get; }
}

public sealed class Services : IServiceRegistry
{
  private readonly Dictionary<Type, object> _app = new();
  private readonly Dictionary<Type, object> _scene = new();
  private readonly Dictionary<Type, List<object>> _contributions = new();
  private readonly HashSet<Type> _required = new();

  public void RegisterApp<T>(T service) where T : class
  {
    ArgumentNullException.ThrowIfNull(service);
    if (!_app.TryAdd(typeof(T), service))
    {
      throw new InvalidOperationException($"Duplicate app service: {typeof(T).Name}");
    }
  }

  public void RegisterScene<T>(T service) where T : class
  {
    ArgumentNullException.ThrowIfNull(service);
    if (!_scene.TryAdd(typeof(T), service))
    {
      throw new InvalidOperationException($"Duplicate scene service: {typeof(T).Name}");
    }
  }

  public void Register<T>(T service) where T : class => RegisterScene(service);

  public void Contribute<T>(T contribution) where T : class
  {
    ArgumentNullException.ThrowIfNull(contribution);

    if (!_contributions.TryGetValue(typeof(T), out var list))
    {
      list = new List<object>();
      _contributions[typeof(T)] = list;
    }

    list.Add(contribution);
  }

  public IReadOnlyList<T> GetAll<T>() where T : class
  {
    if (!_contributions.TryGetValue(typeof(T), out var list) || list.Count == 0)
    {
      return Array.Empty<T>();
    }

    var contributions = new T[list.Count];
    for (var index = 0; index < list.Count; index++)
    {
      contributions[index] = (T)list[index];
    }

    return contributions;
  }

  public void UnregisterScene<T>() where T : class => _scene.Remove(typeof(T));

  public T Get<T>() where T : class
  {
    if (TryGet<T>(out var service))
    {
      return service!;
    }

    throw new InvalidOperationException(
      $"Сервис '{typeof(T).Name}' не зарегистрирован (ни в области сцены, ни в области приложения)."
    );
  }

  public bool TryGet<T>(out T? service) where T : class
  {
    if (_scene.TryGetValue(typeof(T), out var sceneService))
    {
      service = (T)sceneService;
      return true;
    }

    if (_app.TryGetValue(typeof(T), out var appService))
    {
      service = (T)appService;
      return true;
    }

    service = null;
    return false;
  }

  public T GetApp<T>() where T : class
  {
    if (_app.TryGetValue(typeof(T), out var service))
    {
      return (T)service;
    }

    throw new InvalidOperationException(
      $"Сервис приложения '{typeof(T).Name}' не зарегистрирован."
    );
  }

  public bool Contains<T>() where T : class => TryGet<T>(out _);

  public void Require<T>() where T : class => _required.Add(typeof(T));

  public void ClearScene()
  {
    _scene.Clear();
    _contributions.Clear();
  }

  public void ClearAll()
  {
    _app.Clear();
    _scene.Clear();
    _contributions.Clear();
    _required.Clear();
  }

  public IReadOnlyList<string> Validate()
    => _required
      .Where(type => !_scene.ContainsKey(type) && !_app.ContainsKey(type))
      .Select(type => type.Name)
      .OrderBy(name => name, StringComparer.Ordinal)
      .ToList();

  public IEnumerable<Type> RegisteredTypes => _app.Keys.Concat(_scene.Keys);
}
