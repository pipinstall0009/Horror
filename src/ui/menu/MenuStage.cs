namespace Horror.UI.Menu;

using Godot;

public sealed partial class MenuStage : Control
{
  public static readonly Vector2 DesignSize = new(1280, 720);

  public override void _Ready()
  {
    MouseFilter = MouseFilterEnum.Ignore;
    TextureFilter = TextureFilterEnum.Linear;
    Size = DesignSize;
    GetViewport().SizeChanged += Fit;
    Fit();
  }

  public override void _ExitTree() => GetViewport().SizeChanged -= Fit;

  private void Fit()
  {
    var viewportSize = GetViewportRect().Size;
    var scale = Mathf.Min(viewportSize.X / DesignSize.X, viewportSize.Y / DesignSize.Y);
    Scale = new Vector2(scale, scale);
    Position = (viewportSize - (DesignSize * scale)) * 0.5f;
  }
}
