namespace Horror.Framework.Components;

using Godot;

/// <summary>
/// Base class for game components. Lifecycle methods deliberately do not start
/// with an underscore: the owning <see cref="ComponentManager"/> drives them.
/// </summary>
public abstract class Component
{
  private ComponentManager? _manager;
  private bool _initialized;

  protected Component(Node owner)
  {
    Owner = owner;
  }

  internal void Attach(ComponentManager manager)
  {
    if (_manager is not null)
    {
      throw new System.InvalidOperationException("Component already attached.");
    }

    _manager = manager;
    Owner.TreeExiting += OnOwnerExiting;
  }

  internal void Detach()
  {
    Owner.TreeExiting -= OnOwnerExiting;
    _manager = null;
    if (_initialized)
    {
      _initialized = false;
      ExitTree();
    }
  }

  internal bool IsActive => _initialized && _manager is not null;

  public Node Owner { get; }

  public bool ProcessEnabled { get; private set; }
  public bool PhysicsProcessEnabled { get; private set; }
  public bool InputEnabled { get; private set; }
  public bool UnhandledInputEnabled { get; private set; }

  protected void SetProcess(bool enabled) => ProcessEnabled = enabled;
  protected void SetPhysicsProcess(bool enabled) => PhysicsProcessEnabled = enabled;
  protected void SetInput(bool enabled) => InputEnabled = enabled;
  protected void SetUnhandledInput(bool enabled) => UnhandledInputEnabled = enabled;

  protected virtual void Ready() { }
  protected virtual void Process(double delta) { }
  protected virtual void PhysicsProcess(double delta) { }
  protected virtual void Input(InputEvent @event) { }
  protected virtual void UnhandledInput(InputEvent @event) { }
  protected virtual void ExitTree() { }

  internal void NotifyReady()
  {
    if (!_initialized && _manager is not null)
    {
      _initialized = true;
      Ready();
    }
  }
  internal void NotifyProcess(double delta) => Process(delta);
  internal void NotifyPhysicsProcess(double delta) => PhysicsProcess(delta);
  internal void NotifyInput(InputEvent @event) => Input(@event);
  internal void NotifyUnhandledInput(InputEvent @event) => UnhandledInput(@event);

  private void OnOwnerExiting() => _manager?.Remove(this);
}
