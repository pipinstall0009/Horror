namespace Horror.Gameplay.Combat;

using System;
using Godot;
using Horror.Logic.Combat;

/// <summary>
/// First-person viewmodel. It builds a readable weapon out of primitives and
/// animates it procedurally: idle sway, walk bob, recoil kick, aim-down-sights,
/// a magazine that actually leaves the gun while reloading, and melee swings.
/// <para>
/// All the animation is code, so the combat system reads correctly before any art
/// exists. Swapping in an authored model later means replacing
/// <see cref="BuildWeapon"/> and nothing else.
/// </para>
/// </summary>
public partial class WeaponView : Node3D
{
  private static readonly Vector3 FirearmHip = new(0.24f, -0.24f, -0.46f);
  private static readonly Vector3 FirearmAim = new(0f, -0.058f, -0.33f);
  private static readonly Vector3 MeleeHip = new(0.28f, -0.28f, -0.48f);
  private static readonly Vector3 MeleeGuard = new(0.1f, -0.16f, -0.4f);

  private static readonly Vector3 FirearmHipRotation = new(-2f, -7f, 2f);
  private static readonly Vector3 MeleeHipRotation = new(-8f, -18f, 8f);
  private static readonly Vector3 MeleeGuardRotation = new(-4f, -8f, 6f);

  private const float RECOIL_SECONDS = 0.13f;
  private const float AIM_BLEND_SPEED = 8f;
  private const float FLASH_SECONDS = 0.045f;
  private const float JAM_CLEAR_SECONDS = 1.0f;

  private Node3D _rig = null!;
  private Node3D? _magazine;
  private Vector3 _magazineRest;
  private MeshInstance3D? _muzzleQuad;
  private OmniLight3D? _muzzleLight;
  private SpotLight3D? _flashlight;
  private string _weaponId = string.Empty;
  private bool _meleeOnly;
  private bool _flashlightEnabled;

  private Vector3 _sway;
  private Vector2 _swayTarget;
  private double _bobPhase;
  private float _speed01;
  private float _recoil;
  private float _aimBlend;
  private bool _aiming;
  private bool _blocking;
  private float _flashTime;

  private float _reloadTime;
  private float _reloadDuration;

  private float _swingTime;
  private float _swingDuration;
  private EMeleeAttack _swingAttack;

  private float _equipTime;
  private float _equipDuration;

  private float _inspectTime;
  private float _inspectDuration;
  private float _jamTime;
  private float _jamDuration;

  /// <summary>World position of the barrel tip, used as the origin of tracers.</summary>
  public Vector3 MuzzlePosition => _muzzleQuad?.GlobalPosition ?? GlobalPosition;

  public override void _Ready()
  {
    _rig = new Node3D { Name = "Rig" };
    AddChild(_rig);

    BuildWeapon("sidearm", EFireMode.Semi);

    // Weapon-mounted flashlight: always present but disabled until a weapon
    // with HasFlashlight equips it.
    _flashlight = new SpotLight3D
    {
      Name = "WeaponFlashlight",
      Position = new Vector3(0f, 0.02f, -0.3f),
      SpotAngle = 45f,
      ShadowEnabled = true,
      Visible = false,
    };
    _rig.AddChild(_flashlight);

    SetProcess(true);
  }

  /// <summary>Rebuilds the model for a weapon id.</summary>
  public void SetWeapon(string weaponId, EFireMode mode)
  {
    if (string.Equals(_weaponId, weaponId, StringComparison.Ordinal))
    {
      return;
    }

    BuildWeapon(weaponId, mode);
  }

  public void SetAiming(bool aiming) => _aiming = aiming;

  public void SetBlocking(bool blocking) => _blocking = blocking;

  /// <summary>Horizontal movement speed of the owner, 0..1, for the walk bob.</summary>
  public void SetMovement(float speed01) => _speed01 = Mathf.Clamp(speed01, 0f, 1f);

  /// <summary>
  /// Follows the camera so the weapon lags behind it slightly.
  /// <paramref name="lookDelta"/> is the per-frame look change, in degrees.
  /// </summary>
  public void AddSway(Vector2 lookDelta)
  {
    _swayTarget.X = Mathf.Clamp(_swayTarget.X - (lookDelta.X * 0.0016f), -0.05f, 0.05f);
    _swayTarget.Y = Mathf.Clamp(_swayTarget.Y + (lookDelta.Y * 0.0016f), -0.05f, 0.05f);
  }

  /// <summary>Kicks the weapon back; <paramref name="recoil"/> is the weapon's punch rating.</summary>
  public void Kick(float recoil)
  {
    _recoil = Mathf.Clamp(recoil, 0.2f, 4f);

    if (_muzzleQuad is not null)
    {
      _muzzleQuad.Visible = true;
      _flashTime = FLASH_SECONDS;
    }

    if (_muzzleLight is not null)
    {
      _muzzleLight.Visible = true;
      _muzzleLight.LightEnergy = 3.2f * Mathf.Clamp(recoil, 0.5f, 3f);
    }
  }

  public void PlayReload(double seconds)
  {
    _reloadDuration = Mathf.Max((float)seconds, 0.2f);
    _reloadTime = _reloadDuration;
  }

  public void PlayMelee(EMeleeAttack attack, double duration)
  {
    _swingAttack = attack;
    _swingDuration = Mathf.Max((float)duration, 0.15f);
    _swingTime = _swingDuration;
  }

  public void PlayEquip(double seconds)
  {
    _equipDuration = Mathf.Max((float)seconds, 0.1f);
    _equipTime = _equipDuration;
  }

  /// <summary>Enables/disables the weapon-mounted flashlight for this weapon.</summary>
  public void SetFlashlightAvailable(bool available) => _flashlight?.Visible = available && _flashlightEnabled;

  /// <summary>Toggles the weapon-mounted flashlight on/off.</summary>
  public void ToggleFlashlight()
  {
    if (_flashlight is null)
    {
      return;
    }

    _flashlightEnabled = !_flashlightEnabled;
    _flashlight.Visible = _flashlightEnabled;
  }

  /// <summary>Plays the inspection animation: weapon comes up, character checks it.</summary>
  public void PlayInspect(double seconds)
  {
    _inspectDuration = Mathf.Max((float)seconds, 0.5f);
    _inspectTime = _inspectDuration;
  }

  /// <summary>Plays the weapon-jam visual: bolt stays open, gun rattles.</summary>
  public void PlayJam()
  {
    _jamDuration = 0.4f;
    _jamTime = _jamDuration;
  }

  /// <summary>Plays the jam-clear visual: bolt cycles, gun is ready again.</summary>
  public void PlayJamClear()
  {
    _jamDuration = JAM_CLEAR_SECONDS;
    _jamTime = _jamDuration;
  }

  public override void _Process(double delta)
  {
    var step = (float)delta;

    _recoil = Mathf.Max(_recoil - (step / RECOIL_SECONDS), 0f);
    _aimBlend = Mathf.MoveToward(_aimBlend, _aiming && !_meleeOnly ? 1f : 0f, step * AIM_BLEND_SPEED);
    _sway = _sway.Lerp(new Vector3(_swayTarget.X, _swayTarget.Y, 0f), 1f - Mathf.Exp(-12f * step));

    if (_speed01 > 0.05f)
    {
      _bobPhase += delta * (5.5 + (4.5 * _speed01));
    }
    else
    {
      _bobPhase = 0d;
    }

    var bob = new Vector3(
      (float)Math.Sin(_bobPhase * 0.5d) * 0.014f * _speed01,
      (float)Math.Sin(_bobPhase) * 0.009f * _speed01,
      0f
    );

    var restPosition = _meleeOnly ? MeleeHip : FirearmHip;
    var restRotation = _meleeOnly ? MeleeHipRotation : FirearmHipRotation;

    if (_meleeOnly && _blocking)
    {
      restPosition = MeleeGuard;
      restRotation = MeleeGuardRotation;
    }

    var aimPosition = _meleeOnly ? MeleeGuard : FirearmAim;
    var position = restPosition.Lerp(aimPosition, _aimBlend) + _sway + bob;
    var rotation = restRotation.Lerp(Vector3.Zero, _aimBlend);

    // Recoil pushes the weapon back and tips the muzzle up.
    position += new Vector3(0f, 0.012f * _recoil, 0.05f * _recoil);
    rotation += new Vector3(-7f * _recoil, 1.5f * _recoil, 0f);

    ApplyReload(ref position, ref rotation, step);
    ApplySwing(ref position, ref rotation, step);
    ApplyEquip(ref position, ref rotation, step);
    ApplyInspect(ref position, ref rotation, step);
    ApplyJam(ref position, ref rotation, step);

    _rig.Position = position;
    _rig.RotationDegrees = rotation;

    if (_flashTime > 0f)
    {
      _flashTime -= step;
      if (_flashTime <= 0f)
      {
        _muzzleQuad?.Visible = false;

        _muzzleLight?.Visible = false;
      }
    }
  }

  /// <summary>Dips the weapon away and drops the magazine out and back in.</summary>
  private void ApplyReload(ref Vector3 position, ref Vector3 rotation, float step)
  {
    if (_reloadTime <= 0f)
    {
      _magazine?.Position = _magazineRest;

      return;
    }

    _reloadTime = Mathf.Max(_reloadTime - step, 0f);
    var progress = 1f - (_reloadTime / _reloadDuration);
    var dip = Mathf.Sin(progress * Mathf.Pi);

    position += new Vector3(0.012f * dip, -0.13f * dip, 0.03f * dip);
    rotation += new Vector3(24f * dip, -6f * dip, -14f * dip);

    if (_magazine is not null)
    {
      // The magazine leaves the well during the middle of the reload.
      var drop = Mathf.Clamp(Mathf.Sin((progress - 0.15f) * 2.6f), 0f, 1f);
      _magazine.Position = _magazineRest + new Vector3(0f, -0.16f * drop, 0.02f * drop);
    }
  }

  /// <summary>Swings the weapon in an arc; heavy attacks wind up further.</summary>
  private void ApplySwing(ref Vector3 position, ref Vector3 rotation, float step)
  {
    if (_swingTime <= 0f)
    {
      return;
    }

    _swingTime = Mathf.Max(_swingTime - step, 0f);
    var progress = 1f - (_swingTime / _swingDuration);
    var heavy = _swingAttack == EMeleeAttack.Heavy;
    var arc = Mathf.Sin(progress * Mathf.Pi);
    var scale = heavy ? 1.35f : 1f;

    position += new Vector3(-0.09f * arc * scale, 0.03f * arc * scale, -0.05f * arc * scale);
    rotation += new Vector3(18f * arc * scale, -58f * arc * scale, 26f * arc * scale);
  }

  /// <summary>Raises the weapon into view when it is drawn.</summary>
  private void ApplyEquip(ref Vector3 position, ref Vector3 rotation, float step)
  {
    if (_equipTime <= 0f)
    {
      return;
    }

    _equipTime = Mathf.Max(_equipTime - step, 0f);
    var progress = 1f - (_equipTime / _equipDuration);
    var lift = 1f - Mathf.Pow(progress, 0.4f);

    position += new Vector3(0f, -0.3f * lift, 0.05f * lift);
    rotation += new Vector3(-34f * lift, 0f, 0f);
  }

  /// <summary>Brings the weapon up close for inspection: character looks at it.</summary>
  private void ApplyInspect(ref Vector3 position, ref Vector3 rotation, float step)
  {
    if (_inspectTime <= 0f)
    {
      return;
    }

    _inspectTime = Mathf.Max(_inspectTime - step, 0f);
    var progress = 1f - (_inspectTime / _inspectDuration);
    var arc = Mathf.Sin(progress * Mathf.Pi);

    // Weapon comes up and tilts toward the face, then returns.
    position += new Vector3(0f, -0.1f * arc, 0.08f * arc);
    rotation += new Vector3(-25f * arc, 5f * arc, 10f * arc);
  }

  /// <summary>Weapon rattles while jammed, then cycles the bolt to clear it.</summary>
  private void ApplyJam(ref Vector3 position, ref Vector3 rotation, float step)
  {
    if (_jamTime <= 0f)
    {
      return;
    }

    _jamTime = Mathf.Max(_jamTime - step, 0f);
    var progress = 1f - (_jamTime / _jamDuration);

    if (_jamDuration > 0.6f)
    {
      // Clearing: bolt cycles back and forth.
      var cycle = Mathf.Sin(progress * Mathf.Pi * 2f);
      position += new Vector3(0.02f * cycle, 0f, 0f);
      rotation += new Vector3(0f, 0f, 8f * cycle);
    }
    else
    {
      // Jammed: jittery rattling.
      var jitter = Mathf.Sin(progress * Mathf.Pi * 8f) * 0.02f;
      position += new Vector3(jitter, jitter * 0.5f, 0f);
      rotation += new Vector3(4f * jitter, 0f, 0f);
    }
  }

  // ------------------------------------------------------------- model building

  private void BuildWeapon(string weaponId, EFireMode mode)
  {
    _weaponId = weaponId;
    _meleeOnly = mode == EFireMode.None;

    var children = _rig.GetChildren();
    using var childrenStorage = (Godot.Collections.Array)children;
    foreach (var child in children)
    {
      _rig.RemoveChild(child);
      child.QueueFree();
    }

    _magazine = null;
    _muzzleQuad = null;
    _muzzleLight = null;

    // Re-add the flashlight after clearing children.
    if (_flashlight is not null)
    {
      _rig.AddChild(_flashlight);
      _flashlight.Visible = false;
    }

    switch (weaponId)
    {
      case "shotgun":
        BuildShotgun();
        break;
      case "knife":
      case "fists":
        BuildKnife();
        break;
      default:
        BuildPistol();
        break;
    }

    _reloadTime = 0f;
    _swingTime = 0f;
    _aimBlend = 0f;
  }

  private void BuildPistol()
  {
    AddBox("Slide", new Vector3(0.05f, 0.05f, 0.2f), new Vector3(0f, 0.03f, -0.04f), MaterialKind.Polymer);
    AddBox("Frame", new Vector3(0.044f, 0.035f, 0.16f), new Vector3(0f, -0.012f, -0.01f), MaterialKind.Steel);
    AddBox("Grip", new Vector3(0.042f, 0.12f, 0.062f), new Vector3(0f, -0.088f, 0.055f), MaterialKind.Polymer, new Vector3(-16f, 0f, 0f));
    AddBox("Sight", new Vector3(0.006f, 0.01f, 0.006f), new Vector3(0f, 0.062f, -0.13f), MaterialKind.Steel);
    AddBox("SightRear", new Vector3(0.03f, 0.009f, 0.008f), new Vector3(0f, 0.06f, 0.045f), MaterialKind.Steel);

    _magazine = AddBox("Magazine", new Vector3(0.036f, 0.1f, 0.05f), new Vector3(0f, -0.095f, 0.055f), MaterialKind.Steel);
    _magazineRest = _magazine.Position;

    BuildMuzzle(new Vector3(0f, 0.03f, -0.155f));
  }

  private void BuildShotgun()
  {
    AddBox("Receiver", new Vector3(0.058f, 0.08f, 0.4f), new Vector3(0f, 0.01f, -0.03f), MaterialKind.Polymer);
    AddBox("Barrel", new Vector3(0.034f, 0.034f, 0.42f), new Vector3(0f, 0.05f, -0.44f), MaterialKind.Steel);
    AddBox("Stock", new Vector3(0.05f, 0.1f, 0.2f), new Vector3(0f, -0.035f, 0.26f), MaterialKind.Polymer, new Vector3(9f, 0f, 0f));
    AddBox("Grip", new Vector3(0.04f, 0.1f, 0.06f), new Vector3(0f, -0.085f, 0.05f), MaterialKind.Polymer, new Vector3(-14f, 0f, 0f));

    _magazine = AddBox("Pump", new Vector3(0.056f, 0.05f, 0.11f), new Vector3(0f, -0.022f, -0.32f), MaterialKind.Polymer);
    _magazineRest = _magazine.Position;

    BuildMuzzle(new Vector3(0f, 0.05f, -0.66f));
  }

  private void BuildKnife()
  {
    AddBox("Blade", new Vector3(0.014f, 0.042f, 0.26f), new Vector3(0f, 0.012f, -0.15f), MaterialKind.Steel);
    AddBox("Edge", new Vector3(0.008f, 0.012f, 0.24f), new Vector3(0f, -0.016f, -0.15f), MaterialKind.Polymer);
    AddBox("Guard", new Vector3(0.05f, 0.014f, 0.016f), new Vector3(0f, 0f, -0.02f), MaterialKind.Polymer);
    AddBox("Handle", new Vector3(0.022f, 0.03f, 0.11f), new Vector3(0f, -0.002f, 0.05f), MaterialKind.Wood);

    BuildMuzzle(new Vector3(0f, 0.012f, -0.28f));
  }

  /// <summary>Adds the muzzle flash quad and its light at the barrel tip.</summary>
  private void BuildMuzzle(Vector3 localPosition)
  {
    var quad = new MeshInstance3D
    {
      Name = "MuzzleFlash",
      Mesh = new QuadMesh { Size = Vector2.One * 0.22f },
      Position = localPosition,
      Visible = false,
      MaterialOverride = new StandardMaterial3D
      {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
        AlbedoColor = new Color(1f, 0.9f, 0.6f, 0.95f),
        NoDepthTest = true,
      },
    };

    _rig.AddChild(quad);
    _muzzleQuad = quad;

    var light = new OmniLight3D
    {
      Name = "MuzzleLight",
      Position = localPosition,
      LightColor = new Color(1f, 0.86f, 0.62f),
      OmniRange = 7f,
      LightEnergy = 3f,
      Visible = false,
      ShadowEnabled = false,
    };

    _rig.AddChild(light);
    _muzzleLight = light;
  }

  private MeshInstance3D AddBox(string name, Vector3 size, Vector3 position, MaterialKind kind, Vector3? rotationDegrees = null)
  {
    var mesh = new MeshInstance3D
    {
      Name = name,
      Mesh = new BoxMesh { Size = size },
      Position = position,
      MaterialOverride = _palette.Get(kind),
      CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    if (rotationDegrees is { } rotation)
    {
      mesh.RotationDegrees = rotation;
    }

    _rig.AddChild(mesh);
    return mesh;
  }

  /// <summary>Which look a primitive part gets.</summary>
  private enum MaterialKind
  {
    Polymer,
    Steel,
    Wood,
  }

  /// <summary>
  /// Shared viewmodel materials. <c>NoDepthTest</c> is what keeps the weapon from
  /// being clipped by walls when the player stands close to geometry.
  /// </summary>
  private readonly Palette _palette = new();

  protected override void Dispose(bool disposing)
  {
    if (disposing)
    {
      _palette.Dispose();
    }

    base.Dispose(disposing);
  }

  private sealed class Palette : IDisposable
  {
    private readonly StandardMaterial3D PolymerMaterial = new()
    {
      AlbedoColor = new Color(0.09f, 0.1f, 0.11f),
      Roughness = 0.7f,
      Metallic = 0.2f,
      NoDepthTest = true,
      RenderPriority = 1,
    };

    private readonly StandardMaterial3D SteelMaterial = new()
    {
      AlbedoColor = new Color(0.16f, 0.17f, 0.19f),
      Roughness = 0.35f,
      Metallic = 0.75f,
      NoDepthTest = true,
      RenderPriority = 1,
    };

    private readonly StandardMaterial3D WoodMaterial = new()
    {
      AlbedoColor = new Color(0.14f, 0.09f, 0.06f),
      Roughness = 0.8f,
      Metallic = 0f,
      NoDepthTest = true,
      RenderPriority = 1,
    };

    public void Dispose()
    {
      PolymerMaterial.Dispose();
      SteelMaterial.Dispose();
      WoodMaterial.Dispose();
    }

    public StandardMaterial3D Get(MaterialKind kind) => kind switch
    {
      MaterialKind.Steel => SteelMaterial,
      MaterialKind.Wood => WoodMaterial,
      MaterialKind.Polymer => PolymerMaterial,
      _ => PolymerMaterial,
    };
  }
}
