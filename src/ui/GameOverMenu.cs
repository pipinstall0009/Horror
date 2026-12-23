namespace Horror.Ui;

using Godot;
using Horror.Framework;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Menu;
using Horror.Logic.Menus;
using Horror.UI.Menu;

/// <summary>Game over screen with retry from the last autosave.</summary>
public partial class GameOverMenu : Control
{
  private Button _retry = null!, _leave = null!;
  private MenuStage _stage = null!;
  private MenuSettings _settings = null!;
  private readonly GameOverMenuLogic _logic = new();

  private GameOverMenuLogic.IBinding _binding = null!;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    ProcessMode = ProcessModeEnum.Always;
    Visible = false;
    _settings = Bootstrap.Instance.Services.Get<MainMenuRepo>().Settings;
    BuildUi();

    _binding = _logic.Bind();
    var rules = Bootstrap.Instance.Services.Get<Horror.Logic.Session.RunRules>();
    _binding.Handle((in GameOverMenuLogic.Output.UpdateVisibility output) =>
    {
      _retry.Visible = !rules.Setup.Permadeath;
      Visible = output.Visible;
      if (Visible)
      {
        MenuTheme.SetPalette(_settings.Atmosphere.Palette, _settings.HighContrast);
        _stage.Theme = MenuTheme.Build(_settings.UiScale, _settings.BigFont, _settings.PanelOpacity);
        (_retry.Visible ? _retry : _leave).GrabFocus();
      }
    });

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
    AddChild(Ui.Background(MenuTheme.Bg with { A = 0.89f }));
    _stage = new MenuStage();
    AddChild(_stage);

    var card = MenuPresentation.Card(_stage, 400, 240, 480);
    card.AddThemeConstantOverride("separation", 14);
    card.AddChild(MenuPresentation.Text("История прервалась", MenuPresentation.Heading));
    _retry = MenuPresentation.NavButton("Повторить с контрольной точки", Button.FocusModeEnum.All);
    _retry.Pressed += () => _logic.Input(new GameOverMenuLogic.Input.OnRetryPressed());
    _leave = MenuPresentation.NavButton("В главное меню", Button.FocusModeEnum.All);
    _leave.Pressed += () => _logic.Input(new GameOverMenuLogic.Input.OnQuitToMenuPressed());
    card.AddChild(_retry);
    card.AddChild(_leave);
  }
}
