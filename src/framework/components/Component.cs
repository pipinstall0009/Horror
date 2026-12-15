namespace Horror.Framework.Components;

using Godot;

/// <summary>
/// Base class for game components. Lifecycle methods deliberately do not start
/// with an underscore: the owning <see cref="ComponentManager"/> drives them.
/// </summary>
public abstract class Component
{
  private readonly ComponentManager? _manager;

  protected Component(Node owner)
  {
    Owner = owner;
    _manager = ComponentManager.Current;

    if (_manager is null)
    {
      GD.PushError(
        $"Component '{GetType().Name}' was created before the ComponentManager autoload was ready."
      );
      return;
    }

    _manager.Add(this);
    Owner.TreeExiting += OnOwnerExiting;
  }

  public Node Owner { get; }

  public bool ProcessEnabled { get; private set; }
  public bool PhysicsProcessEnabled { get; private set; }
  public bool InputEnabled { get; private set; }
  public bool UnhandledInputEnabled { get; private set; }

  protected T GetOwner<T>() where T : Node => (T)Owner;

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

  internal void NotifyReady() => Ready();
  internal void NotifyProcess(double delta) => Process(delta);
  internal void NotifyPhysicsProcess(double delta) => PhysicsProcess(delta);
  internal void NotifyInput(InputEvent @event) => Input(@event);
  internal void NotifyUnhandledInput(InputEvent @event) => UnhandledInput(@event);

  private void OnOwnerExiting()
  {
    ExitTree();
    _manager?.Remove(this);
    Owner.TreeExiting -= OnOwnerExiting;
  }
}
