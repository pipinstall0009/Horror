using System.Text.Json;
using Godot;
using Horror.Framework;
using Horror.Logic.Menu;
using Horror.UI.Menu;

namespace Horror.Game.Menu;

// Launch seam. Tries existing Game/App controllers first (duck-typed, compile-safe); otherwise routes through the loading overlay.
// Point GameScenePath at your game root if the duck-typed path does not match your controllers.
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

  private void RequestStart()
  {
    var game = Bootstrap.Instance.Services.Get<Horror.Logic.Game.IGameRepo>();
    game.RequestStart();
  }
  public void Quit() => _owner.GetTree().Quit();

  private void Launch(string? slot, string[] methods)
  {
    if (slot != null)
    {
      using var f = FileAccess.Open("user://menu_launch.json", FileAccess.ModeFlags.Write);
      f?.StoreString($"{{\\\"slot\\\":\\\"{slot}\\\"}}");
    }
    foreach (var n in Candidates())
    {
      foreach (var m in methods)
      {
        if (!n.HasMethod(m)) continue;
        if (slot != null) n.Call(m, slot); else n.Call(m);
        DebugOutput.Log($"[menu] запуск через {n.Name}.{m}");
        return;
      }
    }
    var overlay = new LoadingOverlay();
    _owner.GetTree().Root.AddChild(overlay);
    overlay.Begin(GameScenePath);
  }

  private void LaunchSetup(NewGameSetup setup, string[] methods)
  {
    using var f = FileAccess.Open("user://new_game_setup.json", FileAccess.ModeFlags.Write);
    f?.StoreString(JsonSerializer.Serialize(setup, new JsonSerializerOptions { WriteIndented = true }));
    foreach (var n in Candidates())
    {
      foreach (var m in methods)
      {
        if (!n.HasMethod(m)) continue;
        n.Call(m, JsonSerializer.Serialize(setup, new JsonSerializerOptions { WriteIndented = true }));
        DebugOutput.Log($"[menu] новый запуск через {n.Name}.{m}");
        return;
      }
    }
    var overlay = new LoadingOverlay();
    _owner.GetTree().Root.AddChild(overlay);
    overlay.Begin(GameScenePath);
  }

  private System.Collections.Generic.IEnumerable<Node> Candidates()
  {
    var tree = _owner.GetTree();
    foreach (var g in new[] { "game", "app", "world" })
      foreach (Node n in tree.GetNodesInGroup(g)) yield return n;
    if (tree.Root != null)
      foreach (Node n in tree.Root.GetChildren())
        if (n.Name == "Game" || n.Name == "App") yield return n;
  }
}
