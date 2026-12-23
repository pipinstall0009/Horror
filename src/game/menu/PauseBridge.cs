namespace Horror.Game.Menu;

using Horror.Logic;
using Horror.Logic.Game;

public sealed class PauseBridge(IGameRepo game, IAppRepo app)
{
  public void Pause() => game.RequestPause();
  public void Resume() => game.Resume();
  public bool SaveStory(string slot)
  {
    // The game acknowledges a successful disk write synchronously through Saved.
    var saved = false;
    void onSaved(string id) => saved |= id == slot;
    game.Saved += onSaved;
    try
    {
      game.Save(slot);
      return saved;
    }
    finally
    {
      game.Saved -= onSaved;
    }
  }

  public void QuickSave() => game.Quicksave();
  public void Load(string slot) => game.Load(slot);
  public void QuitToMenu() => game.RequestQuit();
  public void QuitGame() => app.RequestQuit();
}
