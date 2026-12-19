namespace Horror.Game.Menu;

using Horror.Logic;
using Horror.Logic.Game;

public sealed class MenuGameBridge(IGameRepo game, IAppRepo app)
{
  public void NewGame() => game.RequestStart();

  public void Continue(string? slot)
  {
    if (!string.IsNullOrWhiteSpace(slot))
    {
      Load(slot);
    }
  }

  public void Load(string slot) => game.Load(slot);
  public void Quit() => app.RequestQuit();
}
