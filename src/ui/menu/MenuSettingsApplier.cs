namespace Horror.UI.Menu;

using Godot;
using Horror.Logic.Menu;

// Applies settings to real engine subsystems. Idempotent: only touches what changed.
public static class MenuSettingsApplier
{
  private static MenuSettings? _s;
  private static MenuWindowMode _window = (MenuWindowMode)(-1);
  private static MenuVSync _vsync = (MenuVSync)(-1);
  private static int _fps = -1;
  private static bool _focused = true;
  private static float _duck = 1f;
  private static AudioEffectCompressor? _comp;

  public static void SetFocused(bool focused)
  {
    _focused = focused;
    if (_s != null)
    {
      ApplyFps(_s);
    }
  }

  public static void SetDuck(float duck)
  {
    _duck = Mathf.Clamp(duck, 0f, 1f);
    if (_s != null)
    {
      ApplyAudio(_s);
    }
  }

  public static void Apply(MenuSettings s, Viewport vp)
  {
    _s = s;
    ApplyWindow(s);
    ApplyFps(s);
    ApplyViewport(s, vp);
    ApplyAudio(s);
  }

  private static void ApplyWindow(MenuSettings s)
  {
    if (s.Window != _window)
    {
      _window = s.Window;
      switch (s.Window)
      {
        case MenuWindowMode.Fullscreen:
          DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, false);
          DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
          break;
        case MenuWindowMode.Borderless:
          DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
          DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true);
          DisplayServer.WindowSetSize(DisplayServer.ScreenGetSize());
          DisplayServer.WindowSetPosition(Vector2I.Zero);
          break;
        default:
          DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
          DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, false);
          break;
      }
    }
    if (s.Vsync != _vsync)
    {
      _vsync = s.Vsync;
      DisplayServer.WindowSetVsyncMode(s.Vsync switch
      {
        MenuVSync.Off => DisplayServer.VSyncMode.Disabled,
        MenuVSync.Mailbox => DisplayServer.VSyncMode.Mailbox,
        MenuVSync.On => DisplayServer.VSyncMode.Enabled,
        _ => DisplayServer.VSyncMode.Enabled
      });
    }
  }

  private static void ApplyFps(MenuSettings s)
  {
    var target = _focused ? s.FpsLimit : Mathf.Min(s.BackgroundFps, s.FpsLimit == 0 ? s.BackgroundFps : s.FpsLimit);
    if (target == _fps)
    {
      return;
    }

    _fps = target;
    Engine.MaxFps = target;
  }

  private static void ApplyViewport(MenuSettings s, Viewport vp)
  {
    vp.Scaling3DScale = s.RenderScale;
    vp.Msaa3D = s.Msaa switch
    {
      MenuMsaa.Off => Viewport.Msaa.Disabled,
      MenuMsaa.X4 => Viewport.Msaa.Msaa4X,
      MenuMsaa.X8 => Viewport.Msaa.Msaa8X,
      MenuMsaa.X2 => Viewport.Msaa.Msaa2X,
      _ => Viewport.Msaa.Msaa2X
    };
    vp.PositionalShadowAtlasSize = s.Shadows ? 4096 : 256;
  }

  private static void ApplyAudio(MenuSettings s)
  {
    var master = AudioServer.GetBusIndex("Master");
    if (master < 0)
    {
      return;
    }

    AudioServer.SetBusMute(master, s.Muted);
    AudioServer.SetBusVolumeDb(master, Mathf.LinearToDb(Mathf.Max(0.0001f, s.Master * _duck)));
    SetBus("MenuAmbience", s.Ambience);
    SetBus("MenuUI", s.Ui);

    if (s.NightMode != _night)
    {
      _night = s.NightMode;
      if (s.NightMode)
      {
        _comp ??= new AudioEffectCompressor { Threshold = -22f, Ratio = 6f, AttackUs = 4000f, ReleaseMs = 140f, Gain = 5f, Mix = 1f };
        AudioServer.AddBusEffect(master, _comp, 0);
      }
      else if (_comp != null)
      {
        for (var i = 0; i < AudioServer.GetBusEffectCount(master); i++)
        {
          if (AudioServer.GetBusEffect(master, i) == _comp)
          { AudioServer.RemoveBusEffect(master, i); break; }
        }
      }
    }
  }

  private static bool _night;
  private static void SetBus(string name, float linear)
  {
    var idx = AudioServer.GetBusIndex(name);
    if (idx >= 0)
    {
      AudioServer.SetBusVolumeDb(idx, Mathf.LinearToDb(Mathf.Max(0.0001f, linear)));
    }
  }
}
