namespace Horror.Game.Menu;

using Godot;
using Horror.Framework;
using Horror.UI.Menu;

// Pause seam: quick-save / load via existing controllers (duck-typed, compile-safe), quit paths, loading overlay fallback.
public sealed class PauseBridge
{
  public string GameScenePath = "res://src/game/level/Level_01.tscn";
  private readonly Node _owner;
  public PauseBridge(Node owner) { _owner = owner; }

  public bool QuickSave()
  {
    foreach (var n in Candidates())
    {
      foreach (var m in new[] { "QuickSave", "SaveGame", "Save", "save" })
      {
        if (!n.HasMethod(m))
        {
          continue;
        }

        n.Call(m);
        DebugOutput.Log($"[pause] сохранение через {n.Name}.{m}");
        return true;
      }
    }

    return false;
  }

  public void Load(string slot)
  {
    using (var f = FileAccess.Open("user://menu_launch.json", FileAccess.ModeFlags.Write))
    {
      f?.StoreString($"{{\\\"slot\\\":\\\"{slot}\\\"}}");
    }

    foreach (var n in Candidates())
    {
      foreach (var m in new[] { "LoadGame", "LoadSlot", "Load", "load" })
      {
        if (!n.HasMethod(m))
        {
          continue;
        }

        n.Call(m, slot);
        DebugOutput.Log($"[pause] загрузка через {n.Name}.{m}");
        return;
      }
    }

    var overlay = new LoadingOverlay();
    _owner.GetTree().Root.AddChild(overlay);
    overlay.Begin(GameScenePath);
  }

  public void QuitToMenu()
  {
    _owner.GetTree().Paused = false;
    _owner.GetTree().ChangeSceneToFile(ProjectSettings.GetSetting("application/run/main_scene").AsString());
  }

  public void QuitGame() { _owner.GetTree().Paused = false; _owner.GetTree().Quit(); }

  private System.Collections.Generic.IEnumerable<Node> Candidates()
  {
    var tree = _owner.GetTree();
    foreach (var g in new[] { "game", "app", "world" })
    {
      foreach (var n in tree.GetNodesInGroup(g))
      {
        yield return n;
      }
    }

    if (tree.Root != null)
    {
      foreach (var n in tree.Root.GetChildren())
      {
        if (n.Name == "Game" || n.Name == "App")
        {
          yield return n;
        }
      }
    }
  }
}
