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
using Horror.Logic.World;

public sealed class SessionSmokeModule : GameModule
{
  public override string Name => "Session smoke";
  private ModuleContext? _context;
  private IGameRepo? _game;
  private int _readyCount;
  private int _frames;
  private bool _restoring;
  private int _restoredFrames;
  private bool _retrying;
  private int _pauseTicks;
  private bool _visitedHome;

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

    if (_pauseTicks > 0)
    {
      if (!tree.Paused || tree.GetFirstNodeInGroup("player") is not Node playerNode || playerNode.CanProcess())
      {
        Finish(tree, "Player continued processing during pause");
        return;
      }

      if (--_pauseTicks == 0)
      {
        var pauseMenu = tree.Root.FindChild("PauseMenu", true, false) as CanvasLayer;
        if (pauseMenu?.Visible != true)
        {
          Finish(tree, "Pause UI was not visible");
          return;
        }

        using var accept = new InputEventAction { Action = "ui_accept", Pressed = true };
        tree.Root.PushInput(accept);
        if (tree.Paused || pauseMenu.Visible)
        {
          Finish(tree, "Pause UI did not resume from keyboard input");
          return;
        }

        context.Services.Get<IInventoryRepo>().Clear();
        _restoring = true;
        _readyCount = 0;
        _game.Quickload();
      }

      return;
    }

    if (_readyCount == 0 || tree.Paused)
    {
      return;
    }

    if (!_visitedHome)
    {
      if (tree.GetFirstNodeInGroup("player") is not Gameplay.Player { ExplorationOnly: true, Combat: null } child ||
          tree.Root.FindChild("FrontDoor", true, false) is not HingedDoor { CanInteract: true } frontDoor ||
          !Mathf.IsEqualApprox(child.Head.Position.Y, 1.32f))
      {
        Finish(tree, "Missing childhood spawn or locked front door");
        return;
      }

      frontDoor.Interact(child);
      if (frontDoor.CanInteract || !context.Services.Get<IObjectiveRepo>().HasFlag("home.front_door"))
      {
        Finish(tree, "Front door did not persist the opening");
        return;
      }

      _visitedHome = true;
      _readyCount = 0;
      context.Services.Get<IWorldRepo>().Transition("Level_01");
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

      _game.Quickload();
      if (tree.Paused || !inventory.Has("keycard"))
      {
        Finish(tree, "Empty quickload changed session state");
        return;
      }

      pause.Pause();
      pause.QuickSave();
      if (!tree.Paused || context.Bootstrap.QuickSaves.Document is null)
      {
        Finish(tree, "Pause or capture failed");
        return;
      }

      _pauseTicks = 120;
      return;
    }

    if (_retrying)
    {
      if (++_restoredFrames < 120)
      {
        return;
      }

      Finish(tree, tree.GetFirstNodeInGroup("player") is Horror.Gameplay.Player { IsAlive: true }
        ? null : "Retry did not restore a living player");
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
      if (respawned)
      {
        Finish(tree, "Collected object respawned");
        return;
      }

      _readyCount = 0;
      _retrying = true;
      var health = context.Services.Get<Horror.Logic.Player.IPlayerRepo>();
      health.Damage(health.Health.Value);
      if (!tree.Paused || health.Health.Value != 0)
      {
        Finish(tree, "Lethal damage did not cause game over");
        return;
      }

      _game.Autoload();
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
