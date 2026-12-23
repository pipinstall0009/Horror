namespace Horror.UI.Menu;

using Godot;
using Horror.Logic.Menu;

public sealed class MenuSettingsStore : IMenuSettingsStore
{
  private const string Path = "user://menu_settings.cfg";

  public MenuSettings Load()
  {
    var s = new MenuSettings();
    using var cfg = new ConfigFile();
    if (!FileAccess.FileExists(Path))
    {
      return s;
    }

    if (cfg.Load(Path) != Error.Ok)
    {
      GD.PushWarning($"Не удалось прочитать {Path}.");
      return s;
    }

    s.Master = (float)cfg.GetValue("audio", "master", s.Master);
    s.Ambience = (float)cfg.GetValue("audio", "ambience", s.Ambience);
    s.Ui = (float)cfg.GetValue("audio", "ui", s.Ui);
    s.Muted = (bool)cfg.GetValue("audio", "muted", s.Muted);
    s.NightMode = (bool)cfg.GetValue("audio", "night_mode", s.NightMode);
    s.PauseDuck = (float)cfg.GetValue("audio", "pause_duck", s.PauseDuck);
    s.UiSounds = (bool)cfg.GetValue("audio", "ui_sounds", s.UiSounds);

    s.Window = (MenuWindowMode)(int)cfg.GetValue("video", "window", (int)s.Window);
    s.Vsync = (MenuVSync)(int)cfg.GetValue("video", "vsync", (int)s.Vsync);
    s.FpsLimit = (int)cfg.GetValue("video", "fps_limit", s.FpsLimit);
    s.RenderScale = (float)cfg.GetValue("video", "render_scale", s.RenderScale);
    s.Msaa = (MenuMsaa)(int)cfg.GetValue("video", "msaa", (int)s.Msaa);
    s.Shadows = (bool)cfg.GetValue("video", "shadows", s.Shadows);
    s.Glow = (bool)cfg.GetValue("video", "glow", s.Glow);
    s.VolumetricFog = (bool)cfg.GetValue("video", "volumetric_fog", s.VolumetricFog);
    s.Anisotropic = (bool)cfg.GetValue("video", "anisotropic", s.Anisotropic);

    s.UiScale = (float)cfg.GetValue("ui", "scale", s.UiScale);
    s.BigFont = (bool)cfg.GetValue("ui", "big_font", s.BigFont);
    s.HighContrast = (bool)cfg.GetValue("ui", "high_contrast", s.HighContrast);
    s.PanelOpacity = (float)cfg.GetValue("ui", "panel_opacity", s.PanelOpacity);
    s.UiSpeed = (float)cfg.GetValue("ui", "speed", s.UiSpeed);
    s.Guidance = (GuidanceMode)(int)cfg.GetValue("ui", "guidance", (int)s.Guidance);
    s.InstantText = (bool)cfg.GetValue("ui", "instant_text", s.InstantText);
    s.RelaxedTimers = (bool)cfg.GetValue("ui", "relaxed_timers", s.RelaxedTimers);
    s.ReducedMotion = (bool)cfg.GetValue("ui", "reduced_motion", s.ReducedMotion);
    s.SoundCaptions = (bool)cfg.GetValue("ui", "sound_captions", s.SoundCaptions);
    s.ToastSeconds = (float)cfg.GetValue("ui", "toast_seconds", s.ToastSeconds);
    s.ShowFps = (bool)cfg.GetValue("ui", "show_fps", s.ShowFps);
    s.InvertParallaxY = (bool)cfg.GetValue("ui", "invert_y", s.InvertParallaxY);

    s.Drift = (bool)cfg.GetValue("scene", "drift", s.Drift);
    s.Quality = (MenuQuality)(int)cfg.GetValue("scene", "quality", (int)s.Quality);
    s.PlayIntro = (bool)cfg.GetValue("scene", "play_intro", s.PlayIntro);
    s.IntroSeen = (bool)cfg.GetValue("scene", "intro_seen", s.IntroSeen);
    s.AutoPauseOnFocusLoss = (bool)cfg.GetValue("scene", "auto_pause", s.AutoPauseOnFocusLoss);
    s.BackgroundFps = (int)cfg.GetValue("scene", "background_fps", s.BackgroundFps);

    var a = s.Atmosphere;
    a.Fog = (float)cfg.GetValue("atmosphere", "fog", a.Fog);
    a.Lamp = (float)cfg.GetValue("atmosphere", "lamp", a.Lamp);
    a.Flicker = (float)cfg.GetValue("atmosphere", "flicker", a.Flicker);
    a.Dust = (int)cfg.GetValue("atmosphere", "dust", a.Dust);
    a.DriftSpeed = (float)cfg.GetValue("atmosphere", "drift_speed", a.DriftSpeed);
    a.Parallax = (float)cfg.GetValue("atmosphere", "parallax", a.Parallax);
    a.Grain = (float)cfg.GetValue("atmosphere", "grain", a.Grain);
    a.Vignette = (float)cfg.GetValue("atmosphere", "vignette", a.Vignette);
    a.Aberration = (float)cfg.GetValue("atmosphere", "aberration", a.Aberration);
    a.Exposure = (float)cfg.GetValue("atmosphere", "exposure", a.Exposure);
    a.Palette = (MenuPalette)(int)cfg.GetValue("atmosphere", "palette", (int)a.Palette);

    var n = s.NewGame;
    n.Difficulty = (Difficulty)(int)cfg.GetValue("newgame", "difficulty", (int)n.Difficulty);
    n.Permadeath = (bool)cfg.GetValue("newgame", "permadeath", n.Permadeath);
    n.LimitedSaves = (bool)cfg.GetValue("newgame", "limited_saves", n.LimitedSaves);
    if (uint.TryParse((string)cfg.GetValue("newgame", "seed", "0"), out var seed))
    {
      n.Seed = seed;
    }

    s.Clamp();
    return s;
  }

  public bool Save(MenuSettings settings)
  {
    settings.Clamp();
    using var cfg = new ConfigFile();
    if (FileAccess.FileExists(Path) && cfg.Load(Path) != Error.Ok)
    {
      GD.PushWarning($"Файл {Path} повреждён, перезапись отменена.");
      return false;
    }

    cfg.SetValue("audio", "master", settings.Master);
    cfg.SetValue("audio", "ambience", settings.Ambience);
    cfg.SetValue("audio", "ui", settings.Ui);
    cfg.SetValue("audio", "muted", settings.Muted);
    cfg.SetValue("audio", "night_mode", settings.NightMode);
    cfg.SetValue("audio", "pause_duck", settings.PauseDuck);
    cfg.SetValue("audio", "ui_sounds", settings.UiSounds);

    cfg.SetValue("video", "window", (int)settings.Window);
    cfg.SetValue("video", "vsync", (int)settings.Vsync);
    cfg.SetValue("video", "fps_limit", settings.FpsLimit);
    cfg.SetValue("video", "render_scale", settings.RenderScale);
    cfg.SetValue("video", "msaa", (int)settings.Msaa);
    cfg.SetValue("video", "shadows", settings.Shadows);
    cfg.SetValue("video", "glow", settings.Glow);
    cfg.SetValue("video", "volumetric_fog", settings.VolumetricFog);
    cfg.SetValue("video", "anisotropic", settings.Anisotropic);

    cfg.SetValue("ui", "scale", settings.UiScale);
    cfg.SetValue("ui", "big_font", settings.BigFont);
    cfg.SetValue("ui", "high_contrast", settings.HighContrast);
    cfg.SetValue("ui", "panel_opacity", settings.PanelOpacity);
    cfg.SetValue("ui", "speed", settings.UiSpeed);
    cfg.SetValue("ui", "guidance", (int)settings.Guidance);
    cfg.SetValue("ui", "instant_text", settings.InstantText);
    cfg.SetValue("ui", "relaxed_timers", settings.RelaxedTimers);
    cfg.SetValue("ui", "reduced_motion", settings.ReducedMotion);
    cfg.SetValue("ui", "sound_captions", settings.SoundCaptions);
    cfg.SetValue("ui", "toast_seconds", settings.ToastSeconds);
    cfg.SetValue("ui", "show_fps", settings.ShowFps);
    cfg.SetValue("ui", "invert_y", settings.InvertParallaxY);

    cfg.SetValue("scene", "drift", settings.Drift);
    cfg.SetValue("scene", "quality", (int)settings.Quality);
    cfg.SetValue("scene", "play_intro", settings.PlayIntro);
    cfg.SetValue("scene", "intro_seen", settings.IntroSeen);
    cfg.SetValue("scene", "auto_pause", settings.AutoPauseOnFocusLoss);
    cfg.SetValue("scene", "background_fps", settings.BackgroundFps);

    var a = settings.Atmosphere;
    cfg.SetValue("atmosphere", "fog", a.Fog);
    cfg.SetValue("atmosphere", "lamp", a.Lamp);
    cfg.SetValue("atmosphere", "flicker", a.Flicker);
    cfg.SetValue("atmosphere", "dust", a.Dust);
    cfg.SetValue("atmosphere", "drift_speed", a.DriftSpeed);
    cfg.SetValue("atmosphere", "parallax", a.Parallax);
    cfg.SetValue("atmosphere", "grain", a.Grain);
    cfg.SetValue("atmosphere", "vignette", a.Vignette);
    cfg.SetValue("atmosphere", "aberration", a.Aberration);
    cfg.SetValue("atmosphere", "exposure", a.Exposure);
    cfg.SetValue("atmosphere", "palette", (int)a.Palette);

    var n = settings.NewGame;
    cfg.SetValue("newgame", "difficulty", (int)n.Difficulty);
    cfg.SetValue("newgame", "permadeath", n.Permadeath);
    cfg.SetValue("newgame", "limited_saves", n.LimitedSaves);
    cfg.SetValue("newgame", "seed", n.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture));
    if (cfg.Save(Path) != Error.Ok)
    {
      GD.PushWarning($"Не удалось записать {Path}.");
      return false;
    }

    return true;
  }
}

public sealed class SettingsAutosave
{
  private readonly IMenuSettingsStore _store;
  private readonly MenuSettings _settings;
  private double _wait;
  private bool _dirty;
  public SettingsAutosave(IMenuSettingsStore store, MenuSettings settings) { _store = store; _settings = settings; }
  public void MarkDirty() { _dirty = true; _wait = 0.4; }
  public void Tick(double delta)
  {
    if (!_dirty)
    {
      return;
    }

    _wait -= delta;
    if (_wait <= 0)
    {
      Flush();
    }
  }
  public void Flush()
  {
    if (_dirty)
    {
      _dirty = !_store.Save(_settings);
      _wait = 2;
    }
  }
}
