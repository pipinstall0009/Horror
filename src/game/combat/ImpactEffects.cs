namespace Horror.Gameplay.Combat;

using System.Collections.Generic;
using Godot;

/// <summary>What a projectile hit, which decides the feedback.</summary>
public enum ImpactKind
{
  World,
  Metal,
  Flesh,
}

/// <summary>
/// Pooled impact feedback: a flash, a mark on the surface, dust, sparks and blood.
/// Pooling is not optional here — one shotgun blast lands eight hits in a single
/// frame, and a dark level needs the light pop to read as a hit at all.
/// </summary>
public partial class ImpactEffects : Node3D
{
  private const int FLASH_COUNT = 10;
  private const int MARK_COUNT = 24;
  private const int BURST_COUNT = 8;
  private const int TRACER_COUNT = 8;
  private const float MARK_LIFETIME = 18f;

  private readonly List<Fx> _flashes = new();
  private readonly List<Fx> _marks = new();
  private readonly List<Fx> _bursts = new();
  private readonly List<Fx> _tracers = new();

  private OmniLight3D _light = null!;
  private float _lightTime;
  private int _flashCursor;
  private int _markCursor;
  private int _burstCursor;
  private int _tracerCursor;

  /// <summary>One pooled visual; <see cref="Material"/> is per instance so it can fade.</summary>
  private sealed class Fx
  {
    public Node3D Node = null!;
    public StandardMaterial3D? Material;
    public GpuParticles3D? Particles;
    public float Remaining;
    public float Duration = 1f;
    public float Size = 1f;
  }

  public override void _Ready()
  {
    // Impacts live in world space: the effects node must not follow the player.
    TopLevel = true;

    for (var i = 0; i < FLASH_COUNT; i++)
    {
      _flashes.Add(CreateFlash(i));
    }

    for (var i = 0; i < MARK_COUNT; i++)
    {
      _marks.Add(CreateMark(i));
    }

    for (var i = 0; i < BURST_COUNT; i++)
    {
      _bursts.Add(CreateBurst(i));
    }

    for (var i = 0; i < TRACER_COUNT; i++)
    {
      _tracers.Add(CreateTracer(i));
    }

    _light = new OmniLight3D
    {
      Name = "ImpactLight",
      LightEnergy = 0f,
      OmniRange = 5f,
      Visible = false,
    };
    AddChild(_light);

    SetProcess(true);
  }

  /// <summary>Spawns the feedback for one hit.</summary>
  public void Spawn(Vector3 point, Vector3 normal, ImpactKind kind, Vector3 incoming)
  {
    if (!IsInsideTree())
    {
      return;
    }

    var surface = normal.IsZeroApprox() ? Vector3.Up : normal.Normalized();
    var back = incoming.IsZeroApprox() ? surface : -incoming.Normalized();

    if (kind == ImpactKind.Flesh)
    {
      PlayBurst(new Color(0.45f, 0.02f, 0.03f), point, back, 3.2f, 14, 0.5f);
      return;
    }

    PlayFlash(point, surface);
    PlayMark(point, surface);
    FlashLight(point);

    if (kind == ImpactKind.Metal)
    {
      PlayBurst(new Color(1f, 0.8f, 0.35f), point, surface, 6f, 10, 0.35f);
    }
    else
    {
      PlayBurst(new Color(0.55f, 0.5f, 0.45f), point, surface, 2.2f, 6, 0.45f);
    }
  }

  /// <summary>A quick light pop, which is what makes firing readable in the dark.</summary>
  public void FlashLight(Vector3 point, float energy = 2.6f)
  {
    _light.GlobalPosition = point + (Vector3.Up * 0.05f);
    _light.LightEnergy = energy;
    _light.Visible = true;
    _lightTime = 0.09f;
  }

  /// <summary>Draws the line a bullet travelled: the cheapest way to sell a shot.</summary>
  public void Tracer(Vector3 from, Vector3 to, float width = 0.014f)
  {
    var distance = from.DistanceTo(to);
    if (!IsInsideTree() || distance < 0.1f || distance > 200f)
    {
      return;
    }

    var fx = Next(_tracers, ref _tracerCursor);
    fx.Node.GlobalPosition = (from + to) * 0.5f;
    fx.Node.LookAt(to, Vector3.Up, true);
    fx.Node.Scale = new Vector3(width, width, distance);
    fx.Node.Visible = true;
    fx.Duration = 0.05f;
    fx.Remaining = 0.05f;
  }

  public override void _Process(double delta)
  {
    Advance(_flashes, (float)delta, FadeFlash);
    Advance(_marks, (float)delta, FadeMark);
    Advance(_tracers, (float)delta, FadeMark);

    if (_lightTime > 0f)
    {
      _lightTime -= (float)delta;
      if (_lightTime <= 0f)
      {
        _light.Visible = false;
        _light.LightEnergy = 0f;
      }
    }
  }

  private static void Advance(List<Fx> pool, float delta, System.Action<Fx, float> apply)
  {
    foreach (var fx in pool)
    {
      if (fx.Remaining <= 0f)
      {
        continue;
      }

      fx.Remaining -= delta;
      var progress = 1f - (fx.Remaining / fx.Duration);

      if (fx.Remaining <= 0f)
      {
        fx.Node.Visible = false;
        continue;
      }

      apply(fx, progress);
    }
  }

  private static void FadeFlash(Fx fx, float progress)
  {
    var scale = fx.Size * (0.6f + (1.2f * progress));
    fx.Node.Scale = Vector3.One * scale;

    if (fx.Material is not null)
    {
      fx.Material.AlbedoColor = new Color(1f, 0.92f, 0.72f, 1f - progress);
    }
  }

  private static void FadeMark(Fx fx, float progress)
  {
    if (fx.Material is null)
    {
      return;
    }

    // Marks hold their darkness and only fade out at the end of their life.
    var alpha = progress < 0.85f ? 0.85f : (1f - progress) / 0.15f * 0.85f;
    fx.Material.AlbedoColor = new Color(0.02f, 0.02f, 0.02f, alpha);
  }

  private void PlayFlash(Vector3 point, Vector3 normal)
  {
    var fx = Next(_flashes, ref _flashCursor);
    fx.Node.GlobalPosition = point + (normal * 0.02f);
    fx.Node.LookAt(fx.Node.GlobalPosition + normal, Vector3.Up, true);
    fx.Node.Scale = Vector3.One * 0.1f;
    fx.Node.Visible = true;
    fx.Size = 0.16f;
    fx.Duration = 0.12f;
    fx.Remaining = 0.12f;
    FadeFlash(fx, 0f);
  }

  private void PlayMark(Vector3 point, Vector3 normal)
  {
    var fx = Next(_marks, ref _markCursor);
    fx.Node.GlobalPosition = point + (normal * 0.008f);
    fx.Node.LookAt(fx.Node.GlobalPosition + normal, Vector3.Up, true);
    fx.Node.Visible = true;
    fx.Duration = MARK_LIFETIME;
    fx.Remaining = MARK_LIFETIME;
    FadeMark(fx, 0f);
  }

  private void PlayBurst(Color color, Vector3 point, Vector3 direction, float speed, int amount, float lifetime)
  {
    var fx = Next(_bursts, ref _burstCursor);
    fx.Node.GlobalPosition = point;
    fx.Node.Visible = true;
    fx.Duration = lifetime;
    fx.Remaining = lifetime;

    if (fx.Particles is not null && fx.Particles.ProcessMaterial is ParticleProcessMaterial material)
    {
      material.Direction = direction;
      material.InitialVelocityMin = speed * 0.4f;
      material.InitialVelocityMax = speed;
      material.Color = color;
      fx.Particles.Amount = amount;
      fx.Particles.Lifetime = lifetime;
      fx.Particles.Emitting = false;
      fx.Particles.Restart();
      fx.Particles.Emitting = true;
    }

    if (fx.Material is not null)
    {
      fx.Material.AlbedoColor = color;
    }
  }

  private static Fx Next(List<Fx> pool, ref int cursor)
  {
    var fx = pool[cursor];
    cursor = (cursor + 1) % pool.Count;
    return fx;
  }

  private Fx CreateFlash(int index)
  {
    var mesh = new MeshInstance3D
    {
      Name = $"Flash{index}",
      Mesh = new QuadMesh { Size = Vector2.One },
      Visible = false,
      CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    var material = new StandardMaterial3D
    {
      ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
      Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
      BlendMode = BaseMaterial3D.BlendModeEnum.Add,
      BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
      AlbedoColor = new Color(1f, 0.92f, 0.72f, 1f),
      DisableReceiveShadows = true,
    };

    mesh.MaterialOverride = material;
    AddChild(mesh);

    return new Fx { Node = mesh, Material = material };
  }

  private Fx CreateMark(int index)
  {
    var mesh = new MeshInstance3D
    {
      Name = $"Mark{index}",
      Mesh = new QuadMesh { Size = Vector2.One * 0.055f },
      Visible = false,
      CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    var material = new StandardMaterial3D
    {
      ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
      Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
      AlbedoColor = new Color(0.02f, 0.02f, 0.02f, 0.85f),
      DisableReceiveShadows = true,
    };

    mesh.MaterialOverride = material;
    AddChild(mesh);

    return new Fx { Node = mesh, Material = material };
  }

  private Fx CreateTracer(int index)
  {
    var mesh = new MeshInstance3D
    {
      Name = $"Tracer{index}",
      Mesh = new BoxMesh { Size = Vector3.One },
      Visible = false,
      CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    var material = new StandardMaterial3D
    {
      ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
      Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
      BlendMode = BaseMaterial3D.BlendModeEnum.Add,
      AlbedoColor = new Color(1f, 0.9f, 0.6f, 0.9f),
      DisableReceiveShadows = true,
    };

    mesh.MaterialOverride = material;
    AddChild(mesh);

    return new Fx { Node = mesh, Material = material };
  }

  private Fx CreateBurst(int index)
  {
    var particles = new GpuParticles3D
    {
      Name = $"Burst{index}",
      Amount = 8,
      Lifetime = 0.5,
      OneShot = true,
      Explosiveness = 0.9f,
      LocalCoords = false,
      Visible = false,
      Emitting = false,
    };

    particles.ProcessMaterial = new ParticleProcessMaterial
    {
      EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
      EmissionSphereRadius = 0.03f,
      Spread = 55f,
      Gravity = new Vector3(0f, -6f, 0f),
      ScaleMin = 0.4f,
      ScaleMax = 0.9f,
      DampingMin = 1f,
      DampingMax = 3f,
    };

    var material = new StandardMaterial3D
    {
      ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
      Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
      VertexColorUseAsAlbedo = true,
      BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
      DisableReceiveShadows = true,
    };

    var quad = new QuadMesh { Size = Vector2.One * 0.05f, Material = material };
    particles.DrawPass1 = quad;

    AddChild(particles);

    return new Fx
    {
      Node = particles,
      Particles = particles,
      Material = material,
    };
  }
}
