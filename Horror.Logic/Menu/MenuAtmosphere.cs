namespace Horror.Logic.Menu;

public enum MenuPalette { Ash, Blood, Rust, Cold, Colorblind }

public sealed class MenuAtmosphere
{
  public float Fog { get; set; } = 0.045f;
  public float Lamp { get; set; } = 2.2f;
  public float Flicker { get; set; } = 1f;
  public int Dust { get; set; } = 384;
  public float DriftSpeed { get; set; } = 1f;
  public float Parallax { get; set; } = 1f;
  public float Grain { get; set; } = 0.06f;
  public float Vignette { get; set; } = 0.55f;
  public float Aberration { get; set; } = 0.0016f;
  public float Exposure { get; set; } = 1f;
  public MenuPalette Palette { get; set; } = MenuPalette.Ash;

  public void Clamp()
  {
    Fog = Math.Clamp(Fog, 0f, 0.15f);
    Lamp = Math.Clamp(Lamp, 0f, 5f);
    Flicker = Math.Clamp(Flicker, 0f, 1f);
    Dust = Math.Clamp(Dust, 0, 1024);
    DriftSpeed = Math.Clamp(DriftSpeed, 0f, 2.5f);
    Parallax = Math.Clamp(Parallax, 0f, 2f);
    Grain = Math.Clamp(Grain, 0f, 0.2f);
    Vignette = Math.Clamp(Vignette, 0f, 1f);
    Aberration = Math.Clamp(Aberration, 0f, 0.006f);
    Exposure = Math.Clamp(Exposure, 0.5f, 1.6f);
    if (!Enum.IsDefined(Palette))
    {
      Palette = MenuPalette.Ash;
    }
  }

  public void Reset()
  {
    Fog = 0.045f;
    Lamp = 2.2f;
    Flicker = 1f;
    Dust = 384;
    DriftSpeed = 1f;
    Parallax = 1f;
    Grain = 0.06f;
    Vignette = 0.55f;
    Aberration = 0.0016f;
    Exposure = 1f;
    Palette = MenuPalette.Ash;
  }

  public void CopyFrom(MenuAtmosphere o)
  {
    Fog = o.Fog;
    Lamp = o.Lamp;
    Flicker = o.Flicker;
    Dust = o.Dust;
    DriftSpeed = o.DriftSpeed;
    Parallax = o.Parallax;
    Grain = o.Grain;
    Vignette = o.Vignette;
    Aberration = o.Aberration;
    Exposure = o.Exposure;
    Palette = o.Palette;
    Clamp();
  }

  public void Randomize(uint seed)
  {
    var s = seed == 0 ? 0x6D2B79F5u : seed;
    float nextUnit()
    {
      s ^= s << 13;
      s ^= s >> 17;
      s ^= s << 5;
      return (s & 0xFFFFFF) / (float)0xFFFFFF;
    }
    float sampleRange(float a, float b) => a + ((b - a) * nextUnit());
    Fog = sampleRange(0.02f, 0.09f);
    Lamp = sampleRange(1.2f, 3.4f);
    Flicker = sampleRange(0.3f, 1f);
    Dust = (int)sampleRange(128f, 768f);
    DriftSpeed = sampleRange(0.4f, 1.6f);
    Parallax = sampleRange(0.4f, 1.6f);
    Grain = sampleRange(0.02f, 0.12f);
    Vignette = sampleRange(0.35f, 0.8f);
    Aberration = sampleRange(0.0005f, 0.0035f);
    Exposure = sampleRange(0.85f, 1.2f);
    Palette = (MenuPalette)(int)sampleRange(0f, 4.999f);
    Clamp();
  }
}
