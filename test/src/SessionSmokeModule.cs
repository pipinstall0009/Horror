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
  private bool _retrying;
  private int _pauseTicks;
  private bool _visitedHome;
  private bool _visitedFriend;
  private bool _returnedHome;
  private int _narrativeFrames;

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
    if (++_frames > 850)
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

      if (!ExerciseNarrative(tree, child, context))
      {
        return;
      }

      frontDoor.Interact(child);
      if (frontDoor.CanInteract || !context.Services.Get<IObjectiveRepo>().HasFlag("home.front_door"))
      {
        Finish(tree, "Front door did not persist the opening");
        return;
      }

      var narrative = context.Services.Get<Horror.Logic.Narrative.NarrativeSession>();
      if (!narrative.Enter("home.yard") || !Pick(narrative, "listen") || !Pick(narrative, "done")
        || !narrative.Enter("home.friend") || !Pick(narrative, "tell") || !Pick(narrative, "done")
        || tree.Root.FindChild("VisitFriend", true, false) is not IInteractable route || !route.CanInteract)
      {
        Finish(tree, "The yard did not expose the route to the friend's home");
        return;
      }
      _visitedHome = true;
      _readyCount = 0;
      route.Interact(child);
      return;
    }

    if (!_visitedFriend)
    {
      var narrative = context.Services.Get<Horror.Logic.Narrative.NarrativeSession>();
      if (tree.GetFirstNodeInGroup("player") is not Node3D visitor
        || tree.Root.FindChild("GreetFriend", true, false) is not IInteractable greet
        || tree.Root.FindChild("FriendBySofa", true, false) is not Node3D { Visible: true } sofa
        || tree.Root.FindChild("FriendByWindow", true, false) is not Node3D { Visible: false } window)
      {
        Finish(tree, "The visit or its initial staging did not load");
        return;
      }

      greet.Interact(visitor);
      if (narrative.View is not { Entry: "visit.arrival", Echoes.Count: 1 } hello
        || narrative.Pages.Any(page => page.Id == "friend.response") || !Pick(narrative, hello.Options[0].Id)
        || !Pick(narrative, "go_window") || sofa.Visible || !window.Visible
        || tree.Root.FindChild("WindowActivity", true, false) is not IInteractable check || !check.CanInteract)
      {
        Finish(tree, "The heard clue did not move the conversation to the window");
        return;
      }

      check.Interact(visitor);
      if (narrative.View?.Line?.Tone != "whisper" || !Pick(narrative, "listen") || !Pick(narrative, "finish")
        || !narrative.Knows("friend", "yard.heard_voice")
        || tree.Root.FindChild("ReturnHome", true, false) is not IInteractable back)
      {
        Finish(tree, "The window conversation or the return route was unavailable");
        return;
      }

      _visitedFriend = true;
      _readyCount = 0;
      back.Interact(visitor);
      return;
    }

    if (!_returnedHome)
    {
      var narrative = context.Services.Get<Horror.Logic.Narrative.NarrativeSession>();
      if (tree.GetFirstNodeInGroup("player") is not Node3D returned
        || tree.Root.FindChild("NextConversation", true, false) is not IInteractable talk || !talk.CanInteract)
      {
        Finish(tree, "The return did not unlock the conversation at home");
        return;
      }

      talk.Interact(returned);
      if (!Pick(narrative, "explain") || !narrative.Knows("mother", "yard.heard_voice"))
      {
        Finish(tree, "The visit did not change the conversation with the mother");
        return;
      }

      _returnedHome = true;
    }

    var inventory = context.Services.Get<IInventoryRepo>();
    if (!_restoring)
    {
      var pause = new PauseBridge(_game, context.Services.Get<IAppRepo>());
      if (!inventory.Add("battery", 2))
      {
        Finish(tree, "Could not prepare inventory for the house save");
        return;
      }

      _game.Quickload();
      if (tree.Paused || inventory.Count("battery") != 2)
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

    if (inventory.Count("battery") != 2)
    {
      Finish(tree, "Restored house save lost the batteries");
      return;
    }

    // Exercise a full second of resumed physics after the world is replaced.
    if (++_restoredFrames >= 60)
    {
      var narrative = context.Services.Get<Horror.Logic.Narrative.NarrativeSession>();
      if (tree.Root.FindChild("FrontDoor", true, false) is not HingedDoor { CanInteract: false }
        || !context.Services.Get<IObjectiveRepo>().HasFlag("home.front_door")
        || !narrative.Knows("mother", "yard.heard_voice"))
      {
        Finish(tree, "Reload lost the house door or the outcome of the visit");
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

  private static bool Pick(Horror.Logic.Narrative.NarrativeSession session, string option)
    => session.View is { } view && session.Choose(view.Revision, option);

  private bool ExerciseNarrative(SceneTree tree, Gameplay.Player child, ModuleContext context)
  {
    var narrative = context.Services.Get<Horror.Logic.Narrative.NarrativeSession>();
    var panel = tree.Root.FindChild("NarrativePanel", true, false) as CanvasLayer;
    if (_narrativeFrames++ == 0)
    {
      if (tree.Root.FindChild("KitchenTalk", true, false) is not IInteractable kitchen || !kitchen.CanInteract)
      {
        Finish(tree, "Home is missing the kitchen conversation");
        return false;
      }

      kitchen.Interact(child);
      if (panel?.Visible != true || child.InputEnabled || narrative.View is not { } view
        || !narrative.Choose(view.Revision, "boundary"))
      {
        Finish(tree, "Kitchen conversation did not open or resolve the attempted answer");
      }
      return false;
    }

    if (_narrativeFrames is > 1 and < 20)
    {
      return false;
    }

    if (_narrativeFrames == 20)
    {
      if (DisplayServer.GetName() != "headless")
      {
        var box = panel?.GetChildren().OfType<PanelContainer>().FirstOrDefault();
        if (box is null || !box.IsVisibleInTree() || box.Size.X < tree.Root.GetVisibleRect().Size.X * 0.5f)
        {
          Finish(tree, "The dialogue HUD did not fill its anchored area");
          return false;
        }
      }

      if (OS.GetCmdlineUserArgs().Contains("--capture-dialogue") && DisplayServer.GetName() != "headless")
      {
        using var frame = tree.Root.GetTexture().GetImage();
        const string target = "user://dialogue-smoke.png";
        if (frame.SavePng(target) == Error.Ok)
        {
          GD.Print($"DIALOGUE CAPTURE {ProjectSettings.GlobalizePath(target)}");
        }
      }
      using var cancel = new InputEventAction { Action = "pause", Pressed = true };
      tree.Root.PushInput(cancel);
      if (panel?.Visible == true || narrative.View is not null || !child.InputEnabled || tree.Paused
        || tree.Root.FindChild("KitchenTalk", true, false) is not IInteractable resumable || !resumable.CanInteract)
      {
        Finish(tree, "Escape did not suspend the dialogue and release player input");
        return false;
      }
      resumable.Interact(child);
      if (panel?.Visible != true || narrative.View?.InterruptedLine != "Мам, я…")
      {
        Finish(tree, "The suspended dialogue did not resume at the same node");
        return false;
      }
    }

    var option = panel?.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault();
    if (option is null || option.Disabled)
    {
      return false;
    }

    using var accept = new InputEventAction { Action = "ui_accept", Pressed = true };
    tree.Root.PushInput(accept);
    using var release = new InputEventAction { Action = "ui_accept", Pressed = false };
    tree.Root.PushInput(release);
    if (narrative.View is not null || panel?.Visible == true || !child.InputEnabled
      || !narrative.Pages.Any(page => page.Id == "kitchen.boundary"))
    {
      Finish(tree, $"Response failed: view={narrative.View?.Text} visible={panel?.Visible} input={child.InputEnabled} pages={narrative.Pages.Count()} focused={option.HasFocus()}");
      return false;
    }

    using var journal = new InputEventKey { PhysicalKeycode = Key.J, Pressed = true };
    tree.Root.PushInput(journal);
    if (panel?.Visible != true || child.InputEnabled)
    {
      Finish(tree, "Journal did not open from the keyboard");
      return false;
    }
    using var close = new InputEventAction { Action = "pause", Pressed = true };
    tree.Root.PushInput(close);
    if (panel.Visible || !child.InputEnabled || tree.Paused)
    {
      Finish(tree, "Closing the journal did not restore gameplay");
      return false;
    }

    if (!narrative.Enter("home.reading") || narrative.View is not { } reading
      || !narrative.Choose(reading.Revision, "keep")
      || tree.Root.FindChild("MirrorPractice", true, false) is not IInteractable mirror || !mirror.CanInteract)
    {
      Finish(tree, "Reading did not make mirror practice available");
      return false;
    }

    mirror.Interact(child);
    if (narrative.View is not { } practice || !narrative.Choose(practice.Revision, "try")
      || !panel.FindChildren("*", "ProgressBar", true, false).OfType<ProgressBar>().Any(bar => bar.Visible))
    {
      Finish(tree, "Mirror practice did not display the countdown");
      return false;
    }

    narrative.AdvanceDeadline(5);
    if (narrative.Decisions[^1].Lane != "automatic" || narrative.View is not { } missed
      || !narrative.Choose(missed.Revision, "calm")
      || narrative.View is not { } calm || !narrative.Choose(calm.Revision, "finish")
      || !narrative.Knows("hero", "skill.boundaries_rehearsed") || panel.Visible)
    {
      Finish(tree, "Mirror practice did not recover from the timed attempt");
      return false;
    }

    return true;
  }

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
