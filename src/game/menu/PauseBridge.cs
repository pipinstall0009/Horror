namespace Horror.Game.Menu;

using Horror.Logic;
using Horror.Logic.Game;

public sealed class PauseBridge(IGameRepo game, IAppRepo app)
{
  public void Pause() => game.RequestPause();
  public void Resume() => game.Resume();
  public void QuickSave() => game.Quicksave();
  public void Load(string slot) => game.Load(slot);
  public void QuitToMenu() => game.RequestQuit();
  public void QuitGame() => app.RequestQuit();
}
