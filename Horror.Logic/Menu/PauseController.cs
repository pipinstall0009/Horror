namespace Horror.Logic.Menu;

public enum PausePanel { Main, Load, Settings, ConfirmMenu, ConfirmQuit }
public enum PauseAction { None, Resume, Save, ConfirmMenu, ConfirmQuit, Back }

// Pure pause navigation. No Godot. Mirrors MainMenuController discipline: actions emitted once, panels never re-emit.
public sealed class PauseController
{
  public const int ItemCount = 6; // Resume, Save, Load, Settings, QuitToMenu, QuitGame
  private int _focus;
  private int _items = ItemCount;
  private PausePanel _panel = PausePanel.Main;
  public PausePanel Panel => _panel;
  public int Focus => _focus;

  public event Action<int>? FocusChanged;
  public event Action<PausePanel>? PanelChanged;
  public event Action<PauseAction>? ActionRequested;
  public event Action<string>? SoundRequested;

  public void Navigate(int dir)
  {
    if (_items <= 1)
    {
      return;
    }

    var next = (_focus + dir + _items) % _items;
    if (next != _focus)
    { _focus = next; SoundRequested?.Invoke("menu_hover"); FocusChanged?.Invoke(_focus); }
  }

  public void SetFocus(int index)
  {
    index = Math.Clamp(index, 0, _items - 1);
    if (index != _focus)
    { _focus = index; SoundRequested?.Invoke("menu_hover"); FocusChanged?.Invoke(_focus); }
  }

  public void Activate()
  {
    SoundRequested?.Invoke("menu_select");
    switch (_panel)
    {
      case PausePanel.Main:
        switch (_focus)
        {
          case 0:
            ActionRequested?.Invoke(PauseAction.Resume);
            break;
          case 1:
            ActionRequested?.Invoke(PauseAction.Save);
            break;
          case 2:
            Open(PausePanel.Load);
            break;
          case 3:
            Open(PausePanel.Settings);
            break;
          case 4:
            Open(PausePanel.ConfirmMenu);
            break;
          case 5:
            Open(PausePanel.ConfirmQuit);
            break;
        }
        break;
      case PausePanel.ConfirmMenu:
        if (_focus == 0)
        {
          ActionRequested?.Invoke(PauseAction.ConfirmMenu);
        }
        else
        {
          Back();
        }

        break;
      case PausePanel.ConfirmQuit:
        if (_focus == 0)
        {
          ActionRequested?.Invoke(PauseAction.ConfirmQuit);
        }
        else
        {
          Back();
        }

        break;
    }
  }

  public void Back()
  {
    if (_panel == PausePanel.Main)
    {
      return;
    }

    SoundRequested?.Invoke("menu_back");
    var from = _panel;
    _panel = PausePanel.Main;
    _items = ItemCount;
    _focus = from switch { PausePanel.Load => 2, PausePanel.Settings => 3, PausePanel.ConfirmMenu => 4, PausePanel.Main => 0, PausePanel.ConfirmQuit => 5, _ => 5 };
    PanelChanged?.Invoke(_panel);
    FocusChanged?.Invoke(_focus);
  }

  public void Reset() { _panel = PausePanel.Main; _items = ItemCount; _focus = 0; PanelChanged?.Invoke(_panel); FocusChanged?.Invoke(_focus); }

  private void Open(PausePanel panel)
  {
    _panel = panel;
    _items = panel is PausePanel.ConfirmMenu or PausePanel.ConfirmQuit ? 2 : 1;
    _focus = panel is PausePanel.ConfirmMenu or PausePanel.ConfirmQuit ? 1 : 0;
    SoundRequested?.Invoke("menu_open");
    PanelChanged?.Invoke(_panel);
    FocusChanged?.Invoke(_focus);
  }
}
