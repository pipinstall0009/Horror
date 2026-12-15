namespace Horror.Framework.Components;

using Godot;

/// <summary>
/// Autoload child that pumps engine callbacks into the shared component manager.
/// </summary>
public partial class GameComponentManager : Node
{
  public ComponentManager Manager { get; } = new();

  public override void _EnterTree()
  {
    ComponentManager.Current = Manager;
  }

  public override void _Ready()
  {
    Manager.Ready();
  }

  public override void _Process(double delta)
  {
    Manager.Process(delta);
  }

  public override void _PhysicsProcess(double delta)
  {
    Manager.PhysicsProcess(delta);
  }

  public override void _Input(InputEvent @event)
  {
    Manager.Input(@event);
  }

  public override void _UnhandledInput(InputEvent @event)
  {
    Manager.UnhandledInput(@event);
  }

  public override void _ExitTree()
  {
    Manager.Clear();
    if (ComponentManager.Current == Manager)
    {
      ComponentManager.Current = null;
    }
  }
}
