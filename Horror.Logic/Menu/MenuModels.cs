namespace Horror.Logic.Menu;

public enum MenuPanel { Main, Load, Settings, Credits, QuitConfirm, NewGameConfirm, NewGameSetup, Atmosphere }
public enum MenuAction { None, Continue, NewGame, OpenLoad, OpenSettings, OpenCredits, OpenQuit, ConfirmQuit, ConfirmNewGame, Back }
public enum MenuQuality { Low, Medium, High }
public enum MenuWindowMode { Windowed, Borderless, Fullscreen }
public enum MenuVSync { Off, On, Mailbox }
public enum MenuMsaa { Off, X2, X4, X8 }
public enum GuidanceMode { Immersive, Standard, Assisted }
public enum Difficulty { Story, Normal, Nightmare }

/// <summary>New-game setup carried from menu to game launch.</summary>
public sealed class NewGameSetup
{
  public Difficulty Difficulty { get; set; } = Difficulty.Normal;
  public bool Permadeath { get; set; }
  public bool LimitedSaves { get; set; }
  public uint Seed { get; set; }

  /// <summary>Effective save limit: -1 means unlimited.</summary>
  public int EffectiveSaveLimit()
    => LimitedSaves ? (Difficulty switch { Difficulty.Normal => 3, Difficulty.Nightmare => 1, Difficulty.Story => -1, _ => -1 }) : -1;

  /// <summary>Resolve seed: 0 means random.</summary>
  public uint ResolveSeed(uint fallback) => Seed == 0 ? fallback : Seed;

  public void Clamp()
  {
    if (!System.Enum.IsDefined(Difficulty))
    {
      Difficulty = Difficulty.Normal;
    }
  }

  public void CopyFrom(NewGameSetup o)
  {
    Difficulty = o.Difficulty;
    Permadeath = o.Permadeath;
    LimitedSaves = o.LimitedSaves;
    Seed = o.Seed;
    Clamp();
  }
}

/// <summary>Preset tuning per difficulty.</summary>
public static class DifficultyProfiles
{
  public static DifficultyProfile Get(Difficulty d) => d switch
  {
    Difficulty.Story => new DifficultyProfile(0.5f, 0.6f, 1.25f, "Враги реже замечают игрока и медленнее двигаются. Урон снижен."),
    Difficulty.Normal => new DifficultyProfile(1f, 1f, 1f, "Сбалансированный опыт выживания."),
    Difficulty.Nightmare => new DifficultyProfile(1.8f, 1.3f, 0.6f, "Враги быстрее, сильнее, запас патронов снижен на 40%."),
    _ => new DifficultyProfile(1f, 1f, 1f, ""),
  };
}

/// <summary>Difficulty tuning multipliers.</summary>
public sealed class DifficultyProfile
{
  public float EnemyDamageMul { get; }
  public float EnemySightMul { get; }
  public float AmmoMul { get; }
  public string Description { get; }

  public DifficultyProfile(float enemyDamageMul, float enemySightMul, float ammoMul, string description)
  {
    EnemyDamageMul = enemyDamageMul;
    EnemySightMul = enemySightMul;
    AmmoMul = ammoMul;
    Description = description;
  }
}

public sealed class MenuSettings
{
  public MenuAtmosphere Atmosphere { get; } = new();
  public NewGameSetup NewGame { get; } = new();

  // Audio
  public float Master { get; set; } = 0.9f;
  public float Ambience { get; set; } = 0.7f;
  public float Ui { get; set; } = 0.8f;
  public bool Muted { get; set; }
  public bool NightMode { get; set; }
  public float PauseDuck { get; set; } = 0.5f;
  public bool UiSounds { get; set; } = true;

  // Video
  public MenuWindowMode Window { get; set; } = MenuWindowMode.Windowed;
  public MenuVSync Vsync { get; set; } = MenuVSync.On;
  public int FpsLimit { get; set; }
  public float RenderScale { get; set; } = 1f;
  public MenuMsaa Msaa { get; set; } = MenuMsaa.X2;
  public bool Shadows { get; set; } = true;
  public bool Glow { get; set; } = true;
  public bool VolumetricFog { get; set; } = true;
  public bool Anisotropic { get; set; } = true;

  // Interface / accessibility
  public float UiScale { get; set; } = 1f;
  public bool BigFont { get; set; }
  public bool HighContrast { get; set; }
  public float PanelOpacity { get; set; } = 0.94f;
  public float UiSpeed { get; set; } = 1f;
  public GuidanceMode Guidance { get; set; } = GuidanceMode.Standard;
  public bool InstantText { get; set; }
  public bool RelaxedTimers { get; set; }
  public bool ReducedMotion { get; set; }
  public bool SoundCaptions { get; set; }
  public float ToastSeconds { get; set; } = 3.5f;
  public bool ShowFps { get; set; }
  public bool InvertParallaxY { get; set; }

  // Scene / game
  public bool Drift { get; set; } = true;
  public MenuQuality Quality { get; set; } = MenuQuality.Medium;
  public bool PlayIntro { get; set; } = true;
  public bool IntroSeen { get; set; }
  public bool AutoPauseOnFocusLoss { get; set; } = true;
  public int BackgroundFps { get; set; } = 30;

  public float Grain { get => Atmosphere.Grain; set => Atmosphere.Grain = value; }

  public void Clamp()
  {
    Master = Math.Clamp(Master, 0f, 1f);
    Ambience = Math.Clamp(Ambience, 0f, 1f);
    Ui = Math.Clamp(Ui, 0f, 1f);
    PauseDuck = Math.Clamp(PauseDuck, 0f, 1f);
    FpsLimit = Math.Clamp(FpsLimit, 0, 240);
    RenderScale = Math.Clamp(RenderScale, 0.5f, 1f);
    UiScale = Math.Clamp(UiScale, 0.75f, 1.5f);
    PanelOpacity = Math.Clamp(PanelOpacity, 0.5f, 1f);
    UiSpeed = Math.Clamp(UiSpeed, 0.25f, 2f);
    ToastSeconds = Math.Clamp(ToastSeconds, 2f, 10f);
    BackgroundFps = Math.Clamp(BackgroundFps, 10, 120);
    if (!Enum.IsDefined(Window))
    {
      Window = MenuWindowMode.Windowed;
    }

    if (!Enum.IsDefined(Vsync))
    {
      Vsync = MenuVSync.On;
    }

    if (!Enum.IsDefined(Msaa))
    {
      Msaa = MenuMsaa.X2;
    }

    if (!Enum.IsDefined(Quality))
    {
      Quality = MenuQuality.Medium;
    }

    if (!Enum.IsDefined(Guidance))
    {
      Guidance = GuidanceMode.Standard;
    }

    Atmosphere.Clamp();
    NewGame.Clamp();
  }

  public void CopyFrom(MenuSettings o)
  {
    Master = o.Master;
    Ambience = o.Ambience;
    Ui = o.Ui;
    Muted = o.Muted;
    NightMode = o.NightMode;
    PauseDuck = o.PauseDuck;
    UiSounds = o.UiSounds;
    Window = o.Window;
    Vsync = o.Vsync;
    FpsLimit = o.FpsLimit;
    RenderScale = o.RenderScale;
    Msaa = o.Msaa;
    Shadows = o.Shadows;
    Glow = o.Glow;
    VolumetricFog = o.VolumetricFog;
    Anisotropic = o.Anisotropic;
    UiScale = o.UiScale;
    BigFont = o.BigFont;
    HighContrast = o.HighContrast;
    PanelOpacity = o.PanelOpacity;
    UiSpeed = o.UiSpeed;
    Guidance = o.Guidance;
    InstantText = o.InstantText;
    RelaxedTimers = o.RelaxedTimers;
    ReducedMotion = o.ReducedMotion;
    SoundCaptions = o.SoundCaptions;
    ToastSeconds = o.ToastSeconds;
    ShowFps = o.ShowFps;
    InvertParallaxY = o.InvertParallaxY;
    Drift = o.Drift;
    Quality = o.Quality;
    PlayIntro = o.PlayIntro;
    IntroSeen = o.IntroSeen;
    AutoPauseOnFocusLoss = o.AutoPauseOnFocusLoss;
    BackgroundFps = o.BackgroundFps;
    Atmosphere.CopyFrom(o.Atmosphere);
    NewGame.CopyFrom(o.NewGame);
    Clamp();
  }
}

public interface IMenuSettingsStore { MenuSettings Load(); bool Save(MenuSettings settings); }

public readonly record struct SaveSlotInfo(string SlotId, string LevelId, double PlaytimeSeconds, long SavedAtUnix, bool IsValid);

public interface ISaveSlotReader
{
  IReadOnlyList<SaveSlotInfo> ReadSlots();
  string? LatestSlotId { get; }
}

public interface IMainMenuRepo
{
  IReadOnlyList<SaveSlotInfo> Slots { get; }
  bool ContinueAvailable { get; }
  MenuSettings Settings { get; }
  event Action? Changed;
  void SetSlots(IReadOnlyList<SaveSlotInfo> slots);
  void NotifyChanged();
}

public sealed class MainMenuRepo : IMainMenuRepo
{
  public IReadOnlyList<SaveSlotInfo> Slots { get; private set; } = Array.Empty<SaveSlotInfo>();
  public bool ContinueAvailable => Slots.Any(slot => slot.IsValid);
  public MenuSettings Settings { get; } = new();
  public event Action? Changed;
  public void SetSlots(IReadOnlyList<SaveSlotInfo> slots) { Slots = slots; Changed?.Invoke(); }
  public void NotifyChanged() => Changed?.Invoke();
}

// Deterministic lamp flicker; pure, unit-testable, no per-frame randomness.
public sealed class FlickerCadence
{
  private uint _state;
  private double _t;
  private float _current = 1f;
  public FlickerCadence(uint seed) { _state = seed == 0 ? 0x9E3779B9u : seed; }
  private float Next01()
  {
    _state ^= _state << 13;
    _state ^= _state >> 17;
    _state ^= _state << 5;
    return (_state & 0xFFFFFF) / (float)0xFFFFFF;
  }
  public float Advance(double delta)
  {
    _t += delta;
    var baseLevel = 0.82f + (0.18f * MathF.Sin((float)_t * 7.3f));
    if (Next01() < 0.012f)
    {
      _current = 0.15f + (0.2f * Next01());
    }
    else
    {
      _current += (baseLevel - _current) * MathF.Min(1f, (float)delta * 14f);
    }

    return Math.Clamp(_current, 0f, 1f);
  }
}
