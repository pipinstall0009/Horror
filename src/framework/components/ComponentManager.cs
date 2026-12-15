namespace Horror.Framework.Components;

using System.Collections.Generic;
using Godot;

/// <summary>
/// Forwards Godot lifecycle callbacks into a single <see cref="ComponentManager"/>
/// so that thousands of components do not each pay for their own engine
/// callbacks. This is the centralized component pattern from the
/// CSharpGodotTools template.
/// </summary>
public sealed class ComponentManager
{
  public static ComponentManager? Current { get; internal set; }

  private readonly List<Component> _components = new();
  private bool _ready;

  public int Count => _components.Count;

  public void Add(Component component)
  {
    if (_components.Contains(component))
    {
      return;
    }

    _components.Add(component);

    // Components created after the manager was ready (e.g. a player spawned
    // when a level loads) still need their Ready callback.
    if (_ready)
    {
      component.NotifyReady();
    }
  }

  public void Remove(Component component) => _components.Remove(component);

  public void Ready()
  {
    _ready = true;
    // Iterate backwards so components removed during a callback do not shift
    // the indices of the remaining ones.
    for (var i = _components.Count - 1; i >= 0; i--)
    {
      _components[i].NotifyReady();
    }
  }

  public void Process(double delta)
  {
    for (var i = _components.Count - 1; i >= 0; i--)
    {
      if (_components[i].ProcessEnabled)
      {
        _components[i].NotifyProcess(delta);
      }
    }
  }

  public void PhysicsProcess(double delta)
  {
    for (var i = _components.Count - 1; i >= 0; i--)
    {
      if (_components[i].PhysicsProcessEnabled)
      {
        _components[i].NotifyPhysicsProcess(delta);
      }
    }
  }

  public void Input(InputEvent @event)
  {
    for (var i = _components.Count - 1; i >= 0; i--)
    {
      if (_components[i].InputEnabled)
      {
        _components[i].NotifyInput(@event);
      }
    }
  }

  public void UnhandledInput(InputEvent @event)
  {
    for (var i = _components.Count - 1; i >= 0; i--)
    {
      if (_components[i].UnhandledInputEnabled)
      {
        _components[i].NotifyUnhandledInput(@event);
      }
    }
  }

  public void Clear()
  {
    _components.Clear();
    _ready = false;
  }
}
