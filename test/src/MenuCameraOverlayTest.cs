namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.UI.Menu;
using Shouldly;

public sealed class MenuCameraOverlayTest : TestClass
{
  private readonly Node _scene;

  public MenuCameraOverlayTest(Node scene) : base(scene)
  {
    _scene = scene;
  }

  [Test]
  public void CameraLimitsZoomAndSignalsReturn()
  {
    var overlay = new MenuCameraOverlay();
    _scene.AddChild(overlay);
    try
    {
      overlay.Open();
      overlay.Visible.ShouldBeTrue();

      var plus = overlay.GetNode<Button>("ZoomIn");
      var minus = overlay.GetNode<Button>("ZoomOut");
      for (var i = 0; i < 10; i++)
      {
        plus.EmitSignal(BaseButton.SignalName.Pressed);
      }

      overlay.Magnification.ShouldBe(2.2f);
      plus.Disabled.ShouldBeTrue();

      for (var i = 0; i < 10; i++)
      {
        minus.EmitSignal(BaseButton.SignalName.Pressed);
      }

      overlay.Magnification.ShouldBe(1.15f);
      minus.Disabled.ShouldBeTrue();

      var returned = false;
      overlay.ReturnRequested += () => returned = true;
      overlay.GetNode<Button>("Return").EmitSignal(BaseButton.SignalName.Pressed);
      returned.ShouldBeTrue();
    }
    finally
    {
      overlay.QueueFree();
    }
  }
}
