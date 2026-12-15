namespace Horror.Ui;

using Chickensoft.LogicBlocks;
using Godot;
using Horror.Framework;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Menus;

/// <summary>Game over screen with retry from the last autosave.</summary>
public partial class GameOverMenu : Control
{
  private readonly GameOverMenuLogic _logic = new();

  private GameOverMenuLogic.IBinding _binding = null!;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    ProcessMode = ProcessModeEnum.Always;
    Visible = false;
    BuildUi();

    _binding = _logic.Bind();
    _binding.Handle((in GameOverMenuLogic.Output.UpdateVisibility output) => Visible = output.Visible);

    _logic.Set<IGameRepo>(Bootstrap.Instance.Services.Get<IGameRepo>());
    _logic.Set<IAppRepo>(Bootstrap.Instance.Services.Get<IAppRepo>());
    _logic.Start();
  }

  public override void _ExitTree()
  {
    _logic.Stop();
    _binding.Dispose();
  }

  private void BuildUi()
  {
    AddChild(Ui.Background(new Color(0.12f, 0.01f, 0.01f, 0.85f)));

    var panel = Ui.Panel();
    var box = Ui.VBox(12);
    panel.AddChild(box);

    box.AddChild(Ui.Label("ВЫ ПОГИБЛИ", 64, Ui.AccentColor));
    box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
    box.AddChild(Ui.Button("Повторить", () => _logic.Input(new GameOverMenuLogic.Input.OnRetryPressed())));
    box.AddChild(Ui.Button("Выйти в меню", () => _logic.Input(new GameOverMenuLogic.Input.OnQuitToMenuPressed())));

    AddChild(Ui.Center(panel));
  }
}
