namespace Horror.UI.Menu;

using Godot;
using Horror.Logic.Menu;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "The scene tree owns these child nodes and their attached resources.")]
public sealed class MenuDiorama
{
  private Camera3D _cam = null!;
  private OmniLight3D _lamp = null!, _rim = null!;
  private SpotLight3D _shaft = null!;
  private GpuParticles3D _dust = null!;
  private Environment _env = null!;
  private StandardMaterial3D _bulbMat = null!;
  private readonly FlickerCadence _flicker = new(0xC0FFEE);
  private Vector2 _parallax;
  private double _t;
  private float _lampBase = 2.2f, _flickerAmount = 1f, _driftSpeed = 1f, _parallaxScale = 1f;
  public bool Drift = true;
  public bool ReducedMotion;
  public bool InvertY;

  public void Build(SubViewport vp)
  {
    _env = new Environment
    {
      BackgroundMode = Environment.BGMode.Color,
      BackgroundColor = MenuTheme.Bg,
      AmbientLightSource = Environment.AmbientSource.Color,
      AmbientLightColor = MenuTheme.Dominant,
      AmbientLightEnergy = 0.12f,
      TonemapMode = Environment.ToneMapper.Aces,
      VolumetricFogEnabled = true,
      VolumetricFogDensity = 0.045f,
      VolumetricFogAlbedo = MenuTheme.Dominant,
      GlowEnabled = true,
      GlowIntensity = 0.6f,
      GlowBloom = 0.15f,
      AdjustmentEnabled = true,
      AdjustmentContrast = 1.12f,
      AdjustmentSaturation = 0.85f,
      AdjustmentBrightness = 1f
    };
    vp.AddChild(new WorldEnvironment { Environment = _env });

    var root = new Node3D();
    vp.AddChild(root);
    var concrete = Mat(new Color(0.10f, 0.11f, 0.12f), 0.9f);
    var floorMat = Mat(new Color(0.07f, 0.08f, 0.08f), 0.7f);
    var rust = Mat(new Color(0.16f, 0.09f, 0.06f), 0.8f);

    Box(root, floorMat, new Vector3(6, 0.2f, 24), new Vector3(0, -0.1f, -6));
    Box(root, concrete, new Vector3(6, 0.2f, 24), new Vector3(0, 3.2f, -6));
    Box(root, concrete, new Vector3(0.2f, 3.4f, 24), new Vector3(-3, 1.6f, -6));
    Box(root, concrete, new Vector3(0.2f, 3.4f, 24), new Vector3(3, 1.6f, -6));
    Box(root, concrete, new Vector3(6, 3.4f, 0.2f), new Vector3(0, 1.6f, -18));
    Box(root, rust, new Vector3(1.4f, 2.4f, 0.1f), new Vector3(0, 1.2f, -17.85f));
    for (var i = 0; i < 5; i++)
    {
      Cyl(root, rust, 0.06f, 22, new Vector3(-2.7f + (i * 0.14f), 2.9f, -6), new Vector3(90, 0, 0));
    }

    _lamp = new OmniLight3D { LightColor = new Color(1f, 0.72f, 0.4f), LightEnergy = 2.2f, OmniRange = 7f, ShadowEnabled = true, Position = new Vector3(0, 2.9f, -6) };
    root.AddChild(_lamp);
    _bulbMat = new StandardMaterial3D { AlbedoColor = Colors.Black, EmissionEnabled = true, Emission = new Color(1f, 0.7f, 0.4f), EmissionEnergyMultiplier = 3f };
    root.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.06f, Height = 0.12f }, MaterialOverride = _bulbMat, Position = _lamp.Position });

    _shaft = new SpotLight3D { LightColor = MenuTheme.Dominant, LightEnergy = 3.5f, SpotRange = 16f, SpotAngle = 24f, ShadowEnabled = true, Position = new Vector3(2.4f, 2.8f, -14), RotationDegrees = new Vector3(-35, -25, 0) };
    root.AddChild(_shaft);
    _rim = new OmniLight3D { LightColor = MenuTheme.Danger, LightEnergy = 0.5f, OmniRange = 5f, Position = new Vector3(0, 1.2f, -17.5f) };
    root.AddChild(_rim);

    _dust = new GpuParticles3D
    {
      Amount = 384,
      Lifetime = 6f,
      Randomness = 1f,
      VisibilityAabb = new Aabb(new Vector3(-3, 0, -18), new Vector3(6, 3.2f, 18)),
      ProcessMaterial = new ParticleProcessMaterial
      {
        Direction = new Vector3(0, 1, 0),
        Spread = 180f,
        Gravity = Vector3.Zero,
        InitialVelocityMin = 0.02f,
        InitialVelocityMax = 0.08f,
        ScaleMin = 0.005f,
        ScaleMax = 0.02f,
        Color = new Color(0.8f, 0.8f, 0.75f, 0.35f),
        EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
        EmissionBoxExtents = new Vector3(3, 1.6f, 9)
      },
      DrawPass1 = new SphereMesh { Radius = 0.01f, Height = 0.02f, RadialSegments = 4, Rings = 3 },
      Position = new Vector3(0, 1.6f, -6)
    };
    root.AddChild(_dust);

    _cam = new Camera3D { Fov = 58f, Position = new Vector3(0, 1.5f, 2.5f), RotationDegrees = new Vector3(-2, 0, 0) };
    root.AddChild(_cam);
    _cam.MakeCurrent();
  }

  public void Apply(MenuSettings s)
  {
    if (_env == null)
    {
      return;
    }

    var a = s.Atmosphere;
    _env.BackgroundColor = MenuTheme.Bg;
    _env.AmbientLightColor = MenuTheme.Dominant;
    _env.VolumetricFogEnabled = s.VolumetricFog;
    _env.VolumetricFogDensity = a.Fog;
    _env.VolumetricFogAlbedo = MenuTheme.Dominant;
    _env.GlowEnabled = s.Glow;
    _env.AdjustmentBrightness = a.Exposure;
    _env.GlowIntensity = 0.45f + (a.Lamp * 0.12f);
    _lampBase = a.Lamp;
    _flickerAmount = a.Flicker;
    _driftSpeed = a.DriftSpeed;
    _parallaxScale = a.Parallax;
    _shaft.LightColor = MenuTheme.Dominant;
    _rim.LightColor = MenuTheme.Danger;
    _bulbMat.Emission = MenuTheme.Warn;
    _lamp.LightColor = MenuTheme.Warn.Lerp(Colors.White, 0.35f);
    _lamp.ShadowEnabled = s.Shadows;
    _shaft.ShadowEnabled = s.Shadows;
    var q = s.Quality switch { MenuQuality.Low => 0.35f, MenuQuality.High => 1.35f, MenuQuality.Medium => 1f, _ => 1f };
    var amount = Mathf.Clamp(Mathf.RoundToInt(a.Dust * q), 8, 1536);
    if (_dust.Amount != amount)
    {
      _dust.Amount = amount;
    }

    _dust.Visible = amount > 8;
  }

  public void SetParallax(Vector2 p) => _parallax = p;

  public void Tick(double delta)
  {
    _t += delta * _driftSpeed;
    var f = Mathf.Lerp(1f, _flicker.Advance(delta), _flickerAmount);
    _lamp?.LightEnergy = _lampBase * f;
    _bulbMat?.EmissionEnergyMultiplier = 1.2f + (2.4f * f);
    if (_cam == null)
    {
      return;
    }

    var drift = Drift && !ReducedMotion ? 1f : 0f;
    var py = InvertY ? -_parallax.Y : _parallax.Y;
    var sx = Mathf.Sin((float)_t * 0.13f) * 0.18f * drift;
    var sy = Mathf.Sin((float)_t * 0.09f) * 0.05f * drift;
    _cam.Position = new Vector3(sx + (_parallax.X * 0.35f * _parallaxScale), 1.5f + sy + (py * 0.15f * _parallaxScale), 2.5f);
    _cam.RotationDegrees = new Vector3(-2 + (py * 3f * _parallaxScale), _parallax.X * 5f * _parallaxScale, Mathf.Sin((float)_t * 0.07f) * 0.4f * drift);
  }

  private static StandardMaterial3D Mat(Color c, float rough) => new() { AlbedoColor = c, Roughness = rough, Metallic = 0f };
  private static void Box(Node3D parent, Material m, Vector3 size, Vector3 pos)
    => parent.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = m, Position = pos });
  private static void Cyl(Node3D parent, Material m, float r, float h, Vector3 pos, Vector3 rot)
    => parent.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = h }, MaterialOverride = m, Position = pos, RotationDegrees = rot });
}
