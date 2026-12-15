namespace Horror.Ui;

using Chickensoft.LogicBlocks;
using Godot;
using Horror.Framework;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Menus;
using Horror.Logic.Options;

/// <summary>Pause menu shown while the tree is paused.</summary>
public partial class PauseMenu : Control
{
  private readonly PauseMenuLogic _logic = new();

  private PauseMenuLogic.IBinding _binding = null!;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    ProcessMode = ProcessModeEnum.Always;
    Visible = false;
    BuildUi();

    _binding = _logic.Bind();
    _binding.Handle((in PauseMenuLogic.Output.UpdateVisibility output) => Visible = output.Visible);

    _logic.Set<IGameRepo>(Bootstrap.Instance.Services.Get<IGameRepo>());
    _logic.Set<IAppRepo>(Bootstrap.Instance.Services.Get<IAppRepo>());
    _logic.Set<IOptionsRepo>(Bootstrap.Instance.Options);
    _logic.Start();
  }

  public override void _ExitTree()
  {
    _logic.Stop();
    _binding.Dispose();
  }

  private void BuildUi()
  {
    AddChild(Ui.Background(new Color(0f, 0f, 0f, 0.65f)));

    var panel = Ui.Panel();
    var box = Ui.VBox(12);
    panel.AddChild(box);

    box.AddChild(Ui.Label("ПАУЗА", 44, Ui.AccentColor));
    box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
    box.AddChild(Ui.Button("Продолжить", () => _logic.Input(new PauseMenuLogic.Input.OnResumePressed())));
    box.AddChild(Ui.Button("Настройки", () => _logic.Input(new PauseMenuLogic.Input.OnOptionsPressed())));
    box.AddChild(Ui.Button("Выйти в меню", () => _logic.Input(new PauseMenuLogic.Input.OnQuitToMenuPressed())));
    box.AddChild(Ui.Button("Выйти из игры", () => _logic.Input(new PauseMenuLogic.Input.OnQuitToDesktopPressed())));

    AddChild(Ui.Center(panel));
  }
}
