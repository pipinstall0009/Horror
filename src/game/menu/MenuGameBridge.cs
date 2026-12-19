namespace Horror.Game.Menu;

using Godot;
using Horror.Framework;
using Horror.Logic.Menu;

public sealed class MenuGameBridge
{
  public string GameScenePath = "res://src/game/level/Level_01.tscn";
  private readonly Node _owner;
  public MenuGameBridge(Node owner) { _owner = owner; }

  public void NewGame() => RequestStart();
  public void NewGame(NewGameSetup setup) => RequestStart();
  public void Continue(string? slot) => Load(slot ?? string.Empty);
  public void Load(string slot)
  {
    var game = Bootstrap.Instance.Services.Get<Horror.Logic.Game.IGameRepo>();
    game.Load(slot);
  }

  private static void RequestStart()
  {
    var game = Bootstrap.Instance.Services.Get<Horror.Logic.Game.IGameRepo>();
    game.RequestStart();
  }
  public void Quit() => _owner.GetTree().Quit();
}
