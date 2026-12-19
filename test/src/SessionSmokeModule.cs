namespace Horror.Tests;

using System.Linq;
using Godot;
using Horror.Framework.Modules;
using Horror.Game.Menu;
using Horror.Gameplay.Interaction;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Items;
using Horror.Logic.Objectives;

public sealed class SessionSmokeModule : GameModule
{
  public override string Name => "Session smoke";
  private ModuleContext? _context;
  private IGameRepo? _game;
  private int _readyCount;
  private int _frames;
  private bool _restoring;
  private int _restoredFrames;

  public override void Initialize(ModuleContext context)
  {
    if (OS.GetCmdlineUserArgs().Contains("--smoke-session"))
    {
      _context = context;
    }
  }

  public override void Process(double delta)
  {
    if (_context is not { } context)
    {
      return;
    }

    var tree = context.Host.GetTree();
    if (++_frames > 600)
    {
      Finish(tree, "Timed out waiting for the world");
      return;
    }

    if (_game is null)
    {
      if (context.Services.TryGet<IGameRepo>(out var session) && session is not null)
      {
        _game = session;
        _game.Ready += CountReady;
      }

      return;
    }

    if (_readyCount == 0 || tree.Paused)
    {
      return;
    }

    var inventory = context.Services.Get<IInventoryRepo>();
    if (!_restoring)
    {
      var pause = new PauseBridge(_game, context.Services.Get<IAppRepo>());
      if (tree.GetFirstNodeInGroup("player") is not Node3D player ||
          tree.Root.FindChild("ServiceDoor", true, false) is not IInteractable door ||
          tree.Root.FindChild("KeycardPickup", true, false) is not IInteractable card)
      {
        Finish(tree, "Level_01 is missing the player, door or card");
        return;
      }

      var objectives = context.Services.Get<IObjectiveRepo>();
      door.Interact(player);
      if (objectives.HasFlag("door_opened"))
      {
        Finish(tree, "Door opened without a keycard");
        return;
      }

      card.Interact(player);
      door.Interact(player);
      if (!objectives.HasFlag("door_opened"))
      {
        Finish(tree, "Keycard failed to open the door");
        return;
      }

      pause.Pause();
      pause.QuickSave();
      if (!tree.Paused || context.Bootstrap.QuickSaves.Document is null)
      {
        Finish(tree, "Pause or capture failed");
        return;
      }

      pause.Resume();
      inventory.Clear();
      _restoring = true;
      _readyCount = 0;
      _game.Quickload();
      return;
    }

    if (!inventory.Has("keycard"))
    {
      Finish(tree, "Restored inventory lost the keycard");
      return;
    }

    // Exercise a full second of resumed physics after the world is replaced.
    if (++_restoredFrames >= 60)
    {
      var respawned = tree.Root.FindChild("ServiceDoor", true, false) is not null ||
        tree.Root.FindChild("KeycardPickup", true, false) is not null;
      Finish(tree, respawned ? "Collected object respawned" : null);
    }
  }

  private void CountReady() => _readyCount++;

  private void Finish(SceneTree tree, string? error)
  {
    _context = null;
    GD.Print(error is null ? "SMOKE PASS" : $"SMOKE FAIL {error}");
    tree.Quit(error is null ? 0 : 1);
  }

  public override void Dispose()
  {
    _game?.Ready -= CountReady;
    base.Dispose();
  }
}
