namespace Horror.UI.Menu;

using Godot;

// Design-space container for the main menu (1280x720 virtual canvas, scales to viewport).
public partial class MenuStage : Control
{
  public override void _Ready()
  {
    MouseFilter = Control.MouseFilterEnum.Ignore;
    SetAnchorsPreset(Control.LayoutPreset.FullRect);
  }
}
