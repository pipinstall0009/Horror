namespace Horror.UI.Menu;

using System;
using Godot;

internal sealed partial class MenuCameraOverlay : Control
{
  private static readonly float[] Magnifications = [1.15f, 1.35f, 1.6f, 1.9f, 2.2f];
  private Label _zoomLabel = null!;
  private Button _return = null!, _minus = null!, _plus = null!;
  private int _zoomIndex = 1;

  public event Action? ReturnRequested;
  public float Magnification => Magnifications[_zoomIndex];

  public override void _Ready()
  {
    Size = MenuStage.DesignSize;
    MouseFilter = MouseFilterEnum.Ignore;
    MenuPresentation.Place(this, MenuPresentation.Text("Вид со двора", MenuPresentation.Heading), 54, 53);
    _minus = MenuPresentation.Place(this, MenuPresentation.Utility("−", MenuIcon.Collapse), 1048, 632, 42, 42);
    _minus.Name = "ZoomOut";
    _minus.TooltipText = "Отдалить";
    _minus.Pressed += () => ChangeZoom(-1);
    _zoomLabel = MenuPresentation.Place(this, new Label { HorizontalAlignment = HorizontalAlignment.Center }, 1094, 640, 77);
    _plus = MenuPresentation.Place(this, MenuPresentation.Utility("+", MenuIcon.Expand), 1170, 632, 42, 42);
    _plus.Name = "ZoomIn";
    _plus.TooltipText = "Приблизить";
    _plus.Pressed += () => ChangeZoom(1);
    _return = MenuPresentation.Place(this, MenuPresentation.Utility("Вернуться в меню", MenuIcon.Exit), 54, 630, 225, 42);
    _return.Name = "Return";
    _return.Pressed += () => ReturnRequested?.Invoke();
    ChangeZoom(0);
  }

  public void Open()
  {
    Visible = true;
    _return.GrabFocus();
  }

  private void ChangeZoom(int step)
  {
    _zoomIndex = Math.Clamp(_zoomIndex + step, 0, Magnifications.Length - 1);
    _zoomLabel.Text = $"{Magnification:0.00}×";
    _minus.Disabled = _zoomIndex == 0;
    _plus.Disabled = _zoomIndex == Magnifications.Length - 1;
  }
}
