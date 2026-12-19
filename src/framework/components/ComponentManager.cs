namespace Horror.Framework.Components;

using System;
using Godot;

/// <summary>Copy on registration so callbacks may detach peers without shifting the running loop.</summary>
public sealed class ComponentManager
{
  private Component[] _components = [];
  private bool _ready;

  public int Count => _components.Length;

  public T Add<T>(T component) where T : Component
  {
    ArgumentNullException.ThrowIfNull(component);
    if (Array.IndexOf(_components, component) >= 0)
    {
      return component;
    }

    component.Attach(this);
    _components = [.. _components, component];
    if (_ready)
    {
      Initialize(component);
    }

    return component;
  }

  private void Initialize(Component component)
  {
    try
    {
      component.NotifyReady();
    }
    catch
    {
      Remove(component);
      throw;
    }
  }

  public void Remove(Component component)
  {
    var index = Array.IndexOf(_components, component);
    if (index < 0)
    {
      return;
    }

    _components = [.. _components.AsSpan(0, index), .. _components.AsSpan(index + 1)];
    component.Detach();
  }

  public void Ready()
  {
    _ready = true;
    var snapshot = _components;
    for (var index = snapshot.Length - 1; index >= 0; index--)
    {
      Initialize(snapshot[index]);
    }
  }

  public void Process(double delta)
  {
    var snapshot = _components;
    for (var index = snapshot.Length - 1; index >= 0; index--)
    {
      var component = snapshot[index];
      if (component.IsActive && component.Owner.CanProcess() && component.ProcessEnabled)
      {
        component.NotifyProcess(delta);
      }
    }
  }

  public void PhysicsProcess(double delta)
  {
    var snapshot = _components;
    for (var index = snapshot.Length - 1; index >= 0; index--)
    {
      var component = snapshot[index];
      if (component.IsActive && component.Owner.CanProcess() && component.PhysicsProcessEnabled)
      {
        component.NotifyPhysicsProcess(delta);
      }
    }
  }

  public void Input(InputEvent @event)
  {
    var snapshot = _components;
    for (var index = snapshot.Length - 1; index >= 0; index--)
    {
      var component = snapshot[index];
      if (component.IsActive && component.Owner.CanProcess() && component.InputEnabled)
      {
        component.NotifyInput(@event);
      }
    }
  }

  public void UnhandledInput(InputEvent @event)
  {
    var snapshot = _components;
    for (var index = snapshot.Length - 1; index >= 0; index--)
    {
      var component = snapshot[index];
      if (component.IsActive && component.Owner.CanProcess() && component.UnhandledInputEnabled)
      {
        component.NotifyUnhandledInput(@event);
      }
    }
  }

  public void Clear()
  {
    _ready = false;
    var snapshot = _components;
    _components = [];
    foreach (var component in snapshot)
    {
      component.Detach();
    }
  }
}
