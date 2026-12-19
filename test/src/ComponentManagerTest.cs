namespace Horror.Tests;

using System;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Framework.Components;
using Shouldly;

public sealed class ComponentManagerTest : TestClass
{
  private readonly Node _scene;

  public ComponentManagerTest(Node scene) : base(scene)
  {
    _scene = scene;
  }

  [Test]
  public void DispatchRespectsOwnerProcessMode()
  {
    var manager = new ComponentManager();
    var owner = new Node { ProcessMode = Node.ProcessModeEnum.Disabled };
    _scene.AddChild(owner);
    var probe = manager.Add(new Probe(owner));
    manager.Ready();
    manager.Process(1);
    probe.Frames.ShouldBe(0);
    owner.ProcessMode = Node.ProcessModeEnum.Always;
    manager.Process(1);
    probe.Frames.ShouldBe(1);
    manager.Clear();
    owner.QueueFree();
  }

  [Test]
  public void RemovingPeersDuringDispatchDoesNotRepeatOrSkipLiveComponents()
  {
    var manager = new ComponentManager();
    var first = manager.Add(new Probe(_scene));
    var second = manager.Add(new Probe(_scene));
    var last = manager.Add(new Probe(_scene));
    manager.Ready();
    last.OnFrame = () => manager.Remove(first);
    manager.Process(0.01);
    first.Frames.ShouldBe(0);
    second.Frames.ShouldBe(1);
    last.Frames.ShouldBe(1);
    manager.Clear();
    manager.Clear();
    first.Exits.ShouldBe(1);
    last.Exits.ShouldBe(1);
  }

  [Test]
  public void LateAttachSeesConstructedFieldsAndFailedAttachRollsBack()
  {
    var manager = new ComponentManager();
    manager.Ready();
    var probe = manager.Add(new Probe(_scene));
    manager.Add(probe);
    manager.Ready();
    probe.Starts.ShouldBe(1);
    var broken = new Probe(_scene) { FailOnStart = true };
    Should.Throw<InvalidOperationException>(() => manager.Add(broken));
    manager.Count.ShouldBe(1);
    broken.Exits.ShouldBe(1);
    manager.Clear();
  }

  [Test]
  public void OwnerExitUnregistersItsComponents()
  {
    var manager = new ComponentManager();
    var owner = new Node();
    _scene.AddChild(owner);
    var probe = manager.Add(new Probe(owner));
    manager.Ready();
    _scene.RemoveChild(owner);
    owner.QueueFree();
    manager.Count.ShouldBe(0);
    probe.Exits.ShouldBe(1);
  }
}

sealed file class Probe(Node owner) : Component(owner)
{
  public Action? OnFrame { get; set; }
  public bool FailOnStart { get; init; }
  public int Frames { get; private set; }
  public int Starts { get; private set; }
  public int Exits { get; private set; }

  protected override void Ready()
  {
    if (FailOnStart)
    {
      throw new InvalidOperationException("Simulated setup failure");
    }

    Starts++;
    SetProcess(true);
  }

  protected override void Process(double delta)
  {
    Frames++;
    OnFrame?.Invoke();
  }

  protected override void ExitTree() => Exits++;
}
