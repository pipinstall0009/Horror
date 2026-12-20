namespace Horror.UI.Menu;

using System;
using System.Globalization;
using Godot;

internal sealed partial class MenuCameraOverlay : Control
{
  private static readonly float[] Magnifications = [1.15f, 1.35f, 1.6f, 1.9f, 2.2f];
  private Label _clock = null!, _zoomLabel = null!;
  private Button _return = null!, _minus = null!, _plus = null!;
  private int _zoomIndex = 1;
  private long _lastSecond = -1;

  public event Action? ReturnRequested;
  public float Magnification => Magnifications[_zoomIndex];

  public override void _Ready()
  {
    Size = MenuStage.DesignSize;
    MouseFilter = MouseFilterEnum.Ignore;
    _clock = MenuPresentation.Place(this, MenuPresentation.Text("", MenuPresentation.Eyebrow), 53, 55, 330);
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

  public void Open(double elapsed)
  {
    Visible = true;
    Tick(elapsed);
    _return.GrabFocus();
  }

  public void Tick(double elapsed)
  {
    var second = (long)elapsed;
    if (_lastSecond != second)
    {
      _lastSecond = second;
      _clock.Text = $"●   КАМЕРА 07    {Timestamp(elapsed)}";
    }
  }

  public static string Timestamp(double elapsed)
    => TimeSpan.FromSeconds(elapsed).ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);

  public override void _Draw()
  {
    var light = new Color("#B7CDD0") with { A = 0.67f };
    var topLeft = new Vector2(40, 40);
    var topRight = new Vector2(1240, 40);
    var bottomLeft = new Vector2(40, 680);
    var bottomRight = new Vector2(1240, 680);
    DrawCorner(topLeft, Vector2.Right, Vector2.Down, light);
    DrawCorner(topRight, Vector2.Left, Vector2.Down, light);
    DrawCorner(bottomLeft, Vector2.Right, Vector2.Up, light);
    DrawCorner(bottomRight, Vector2.Left, Vector2.Up, light);
    var target = new Vector2(1011, 403);
    DrawLine(target - new Vector2(17, 0), target + new Vector2(17, 0), light, 1f, true);
    DrawLine(target - new Vector2(0, 17), target + new Vector2(0, 17), light, 1f, true);
  }

  private void DrawCorner(Vector2 point, Vector2 across, Vector2 down, Color color)
  {
    DrawLine(point, point + (across * 34f), color, 2f, true);
    DrawLine(point, point + (down * 34f), color, 2f, true);
  }

  private void ChangeZoom(int step)
  {
    _zoomIndex = Math.Clamp(_zoomIndex + step, 0, Magnifications.Length - 1);
    _zoomLabel.Text = $"{Magnification:0.00}×";
    _minus.Disabled = _zoomIndex == 0;
    _plus.Disabled = _zoomIndex == Magnifications.Length - 1;
  }
}
