namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Horror.Logic.Menu;
using Shouldly;

public sealed class IntroTimelineTest : TestClass
{
  public IntroTimelineTest(Godot.Node scene) : base(scene) { }
  private static void Check(bool cond, string msg)
  {
    if (!cond)
    {
      throw new System.InvalidOperationException(msg);
    }
  }

  private sealed class RetryingStore : Horror.Logic.Menu.IMenuSettingsStore
  {
    public int Attempts { get; private set; }
    public Horror.Logic.Menu.MenuSettings Load() => new();
    public bool Save(Horror.Logic.Menu.MenuSettings settings) => ++Attempts >= 2;
  }

  [Test]
  public void AutosaveRetriesOnlyUntilSuccess()
  {
    var store = new RetryingStore();
    var autosave = new Horror.UI.Menu.SettingsAutosave(store, new());
    autosave.MarkDirty();
    autosave.Flush();
    autosave.Tick(3);
    autosave.Flush();
    store.Attempts.ShouldBe(2);
  }

  [Test]
  public void PhasesAdvanceInOrder()
  {
    var tl = new IntroTimeline();
    Check(tl.Phase == IntroPhase.Studio, "starts at studio");
    for (var i = 0; i < 150; i++)
    {
      tl.Advance(0.016); // ~2.4s
    }

    Check(tl.Phase == IntroPhase.Title, "then title");
    for (var i = 0; i < 170; i++)
    {
      tl.Advance(0.016); // ~5.1s
    }

    Check(tl.Phase == IntroPhase.Burn, "then burn");
    for (var i = 0; i < 60; i++)
    {
      tl.Advance(0.016);
    }

    Check(tl.IsDone, "completes");
  }

  [Test]
  public void ProgressStaysBounded()
  {
    var tl = new IntroTimeline();
    for (var i = 0; i < 600; i++)
    { tl.Advance(0.016); Check(tl.PhaseProgress is >= 0f and <= 1f, "bounded"); }
  }

  [Test]
  public void CompletesAtTheEndOfTheFade()
  {
    var timeline = new IntroTimeline(includeStudio: false);
    timeline.Advance(timeline.Total - 0.01);
    timeline.Phase.ShouldBe(IntroPhase.Burn);

    timeline.Advance(0.01);
    timeline.IsDone.ShouldBeTrue();
    timeline.PhaseProgress.ShouldBe(1f);
  }

  [Test]
  public void SeenIntroSkipsStudio()
  {
    var tl = new IntroTimeline(includeStudio: false);
    Check(tl.Phase == IntroPhase.Title, "no studio on repeat");
    Check(tl.Total < new IntroTimeline().Total, "shorter");
  }

  [Test]
  public void NegativeDeltaIgnored()
  {
    var tl = new IntroTimeline();
    tl.Advance(-5);
    Check(tl.Elapsed == 0, "no rewind");
  }
}

public sealed class MenuSettingsTest : TestClass
{
  public MenuSettingsTest(Godot.Node scene) : base(scene) { }
  private static void Check(bool cond, string msg)
  {
    if (!cond)
    {
      throw new System.InvalidOperationException(msg);
    }
  }

  [Test]
  public void CopyFromSyncsEveryField()
  {
    var a = new MenuSettings { Master = 0.3f, Ambience = 0.4f, Ui = 0.5f, UiScale = 1.25f, ReducedMotion = true, Grain = 0.1f, Drift = false, Quality = MenuQuality.High, Muted = true, PlayIntro = false, IntroSeen = true };
    var b = new MenuSettings();
    b.CopyFrom(a);
    Check(b.Master == 0.3f && b.Ambience == 0.4f && b.Ui == 0.5f && b.UiScale == 1.25f, "audio+scale");
    Check(b.ReducedMotion && b.Grain == 0.1f && !b.Drift && b.Quality == MenuQuality.High, "video");
    Check(b.Muted && !b.PlayIntro && b.IntroSeen, "flags");
  }

  [Test]
  public void CopyFromClamps()
  {
    var b = new MenuSettings();
    b.CopyFrom(new MenuSettings { Master = 9f, UiScale = 9f, Grain = 9f });
    Check(b.Master == 1f && b.UiScale == 1.5f && b.Grain == 0.2f, "clamped on copy");
  }
}

public sealed class MenuSettingsExtendedTest : TestClass
{
  public MenuSettingsExtendedTest(Godot.Node scene) : base(scene) { }
  private static void Check(bool cond, string msg)
  {
    if (!cond)
    {
      throw new System.InvalidOperationException(msg);
    }
  }

  [Test]
  public void ClampCoversEveryNewField()
  {
    var s = new MenuSettings
    {
      PauseDuck = 5f,
      FpsLimit = 999,
      RenderScale = 3f,
      PanelOpacity = 0.1f,
      UiSpeed = 9f,
      ToastSeconds = 99f,
      BackgroundFps = 500,
      Window = (MenuWindowMode)42,
      Vsync = (MenuVSync)42,
      Msaa = (MenuMsaa)42,
      Quality = (MenuQuality)42
    };
    s.Clamp();
    Check(s.PauseDuck == 1f && s.FpsLimit == 240 && s.RenderScale == 1f, "audio/video numeric");
    Check(s.PanelOpacity == 0.5f && s.UiSpeed == 2f && s.ToastSeconds == 10f && s.BackgroundFps == 120, "ui numeric");
    Check(s.Window == MenuWindowMode.Windowed && s.Vsync == MenuVSync.On && s.Msaa == MenuMsaa.X2 && s.Quality == MenuQuality.Medium, "enum fallbacks");
  }

  [Test]
  public void CopyFromCarriesAllGroups()
  {
    var a = new MenuSettings
    {
      NightMode = true,
      PauseDuck = 0.25f,
      UiSounds = false,
      Window = MenuWindowMode.Fullscreen,
      Vsync = MenuVSync.Mailbox,
      FpsLimit = 144,
      RenderScale = 0.75f,
      Msaa = MenuMsaa.X8,
      Shadows = false,
      Glow = false,
      VolumetricFog = false,
      Anisotropic = false,
      BigFont = true,
      HighContrast = true,
      PanelOpacity = 0.7f,
      UiSpeed = 1.5f,
      SoundCaptions = true,
      ToastSeconds = 8f,
      ShowFps = true,
      InvertParallaxY = true,
      AutoPauseOnFocusLoss = false,
      BackgroundFps = 60
    };
    var b = new MenuSettings();
    b.CopyFrom(a);
    Check(b.NightMode && b.PauseDuck == 0.25f && !b.UiSounds, "audio group");
    Check(b.Window == MenuWindowMode.Fullscreen && b.Vsync == MenuVSync.Mailbox && b.FpsLimit == 144 && b.RenderScale == 0.75f && b.Msaa == MenuMsaa.X8, "video group");
    Check(!b.Shadows && !b.Glow && !b.VolumetricFog && !b.Anisotropic, "video toggles");
    Check(b.BigFont && b.HighContrast && b.PanelOpacity == 0.7f && b.UiSpeed == 1.5f && b.SoundCaptions, "ui group");
    Check(b.ToastSeconds == 8f && b.ShowFps && b.InvertParallaxY, "ui group 2");
    Check(!b.AutoPauseOnFocusLoss && b.BackgroundFps == 60, "scene group");
  }

  [Test]
  public void ColorblindPaletteIsValidAndRandomizable()
  {
    Check(System.Enum.IsDefined(MenuPalette.Colorblind), "palette exists");
    var sawColorblind = false;
    for (uint seed = 1; seed < 400; seed++)
    {
      var a = new MenuAtmosphere();
      a.Randomize(seed);
      Check(System.Enum.IsDefined(a.Palette), "always valid");
      if (a.Palette == MenuPalette.Colorblind)
      {
        sawColorblind = true;
      }
    }
    Check(sawColorblind, "randomizer can reach every palette");
  }

  [Test]
  public void DefaultsArePlayable()
  {
    var s = new MenuSettings();
    Check(s is { Shadows: true, Glow: true, VolumetricFog: true, UiSounds: true, AutoPauseOnFocusLoss: true }, "sane defaults on");
    Check(s is { Muted: false, NightMode: false, ReducedMotion: false, ShowFps: false }, "sane defaults off");
    Check(s.FpsLimit == 0 && s.RenderScale == 1f && s.Master > 0.5f, "unlimited fps, full res, audible");
  }
}
