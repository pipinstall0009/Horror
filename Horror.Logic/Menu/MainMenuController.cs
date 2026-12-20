namespace Horror.Logic.Menu;

// Pure navigation/panel state machine. No Godot. Decisions live here; the node shell only feeds inputs and renders outputs.
public sealed class MainMenuController
{
  public const int MainItemCount = 6; // Continue, NewGame, Load, Settings, Credits, Quit
  public const int ContinueIndex = 0;

  private int _focus;
  private int _atmosphereReturnFocus;
  private int _items = MainItemCount;
  private bool _continueEnabled;
  private MenuPanel _panel = MenuPanel.Main;

  public MenuPanel Panel => _panel;
  public int Focus => _focus;

  public event Action<int>? FocusChanged;
  public event Action<MenuPanel>? PanelChanged;
  public event Action<MenuAction>? ActionRequested;
  public event Action<string>? SoundRequested;

  public void SetItems(int count) { _items = Math.Max(1, count); _focus = Math.Clamp(_focus, 0, _items - 1); }
  public void SetContinueEnabled(bool enabled)
  {
    _continueEnabled = enabled;
    if (!enabled && _panel == MenuPanel.Main && _focus == ContinueIndex)
    { _focus = 1; FocusChanged?.Invoke(_focus); }
  }

  public void Navigate(int dir)
  {
    if (_items <= 1)
    {
      return;
    }

    var next = _focus;
    for (var i = 0; i < _items; i++)
    {
      next = (next + dir + _items) % _items;
      if (_panel == MenuPanel.Main && !_continueEnabled && next == ContinueIndex)
      {
        continue;
      }

      break;
    }
    if (next != _focus)
    { _focus = next; SoundRequested?.Invoke("menu_hover"); FocusChanged?.Invoke(_focus); }
  }

  public void SetFocus(int index)
  {
    index = Math.Clamp(index, 0, _items - 1);
    if (_panel == MenuPanel.Main && !_continueEnabled && index == ContinueIndex)
    {
      return;
    }

    if (index != _focus)
    { _focus = index; SoundRequested?.Invoke("menu_hover"); FocusChanged?.Invoke(_focus); }
  }

  public void Activate()
  {
    SoundRequested?.Invoke("menu_select");
    switch (_panel)
    {
      case MenuPanel.Main:
        switch (_focus)
        {
          case 0:
            if (_continueEnabled)
            {
              ActionRequested?.Invoke(MenuAction.Continue);
            }

            break;
          case 1:
            ActionRequested?.Invoke(MenuAction.NewGame);
            break;
          case 2:
            Open(MenuPanel.Load);
            break;
          case 3:
            Open(MenuPanel.Settings);
            break;
          case 4:
            Open(MenuPanel.Credits);
            break;
          case 5:
            Open(MenuPanel.QuitConfirm);
            break;
        }
        break;
      case MenuPanel.QuitConfirm:
        ActionRequested?.Invoke(_focus == 0 ? MenuAction.ConfirmQuit : MenuAction.Back);
        break;
      case MenuPanel.NewGameConfirm:
        ActionRequested?.Invoke(_focus == 0 ? MenuAction.ConfirmNewGame : MenuAction.Back);
        break;
    }
  }

  // Opens the confirm panel only when a save exists; never emits an action, so the shell cannot loop.
  public void OpenNewGameConfirm()
  {
    if (_continueEnabled)
    {
      Open(MenuPanel.NewGameConfirm);
    }
  }

  public void OpenNewGameSetup() => Open(MenuPanel.NewGameSetup);
  public void OpenAtmosphere()
  {
    if (_panel == MenuPanel.Main)
    {
      _atmosphereReturnFocus = _focus;
      Open(MenuPanel.Atmosphere);
    }
  }

  public void Back()
  {
    if (_panel == MenuPanel.Main)
    {
      return;
    }

    SoundRequested?.Invoke("menu_back");
    var from = _panel;
    _panel = from == MenuPanel.NewGameConfirm ? MenuPanel.NewGameSetup : MenuPanel.Main;
    _items = _panel == MenuPanel.Main ? MainItemCount : 1;
    _focus = from switch { MenuPanel.Load => 2, MenuPanel.Settings => 3, MenuPanel.Credits => 4, MenuPanel.Main => 5, MenuPanel.QuitConfirm => 5, MenuPanel.NewGameConfirm => 0, MenuPanel.NewGameSetup => 1, MenuPanel.Atmosphere => _atmosphereReturnFocus, _ => 5 };
    if (!_continueEnabled && _focus == ContinueIndex)
    {
      _focus = 1;
    }

    PanelChanged?.Invoke(_panel);
    FocusChanged?.Invoke(_focus);
  }

  private void Open(MenuPanel panel)
  {
    _panel = panel;
    _items = panel is MenuPanel.QuitConfirm or MenuPanel.NewGameConfirm ? 2 : 1;
    _focus = panel is MenuPanel.QuitConfirm or MenuPanel.NewGameConfirm ? 1 : 0;
    SoundRequested?.Invoke("menu_open");
    PanelChanged?.Invoke(_panel);
    FocusChanged?.Invoke(_focus);
  }
}
