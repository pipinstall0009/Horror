namespace Horror.Gameplay.Weapons;

using Godot;
using Horror.Logic.Combat;

/// <summary>
/// Content definition for one weapon: a firearm profile plus the melee profile
/// used with it equipped (quick melee / bash). Data only — behaviour lives in
/// <c>CombatLogic</c> and the maths in <c>Ballistics</c>, so a new weapon is a new
/// .tres entry.
/// </summary>
[GlobalClass]
public partial class WeaponDefinition : Resource
{
  [Export] public string Id { get; set; } = "sidearm";

  [Export] public string DisplayName { get; set; } = "Пистолет";

  /// <summary>Fire mode; <c>None</c> makes this a melee-only weapon.</summary>
  [Export] public EFireMode Mode { get; set; } = EFireMode.Semi;

  [Export] public int BurstCount { get; set; } = 3;

  [Export] public int Damage { get; set; } = 24;

  [Export] public float Range { get; set; } = 60f;

  /// <summary>Minimum seconds between shots (also the automatic fire rate).</summary>
  [Export] public float FireInterval { get; set; } = 0.22f;

  [Export] public double ReloadSeconds { get; set; } = 1.6d;

  [Export] public int MagazineSize { get; set; } = 12;

  [Export] public int ReserveAmmo { get; set; } = 36;

  [Export] public float SpreadHip { get; set; } = 2.6f;

  [Export] public float SpreadAim { get; set; } = 0.7f;

  [Export] public float SpreadPerShot { get; set; } = 1.2f;

  [Export] public float SpreadMax { get; set; } = 9f;

  [Export] public float SpreadRecovery { get; set; } = 7f;

  [Export] public int Pellets { get; set; } = 1;

  [Export] public float FalloffStart { get; set; } = 22f;

  [Export] public float MinDamageFactor { get; set; } = 0.45f;

  [Export] public float CriticalMultiplier { get; set; } = 2.6f;

  [Export] public float LimbsMultiplier { get; set; } = 0.75f;

  [Export] public float Recoil { get; set; } = 1f;

  [Export] public float AimFovScale { get; set; } = 0.75f;

  [Export] public double EquipSeconds { get; set; } = 0.45d;

  /// <summary>Weapon has a mounted flashlight.</summary>
  [Export] public bool HasFlashlight { get; set; } = false;

  /// <summary>Chance (0..1) that a shot jams the weapon.</summary>
  [Export] public float JamChance { get; set; } = 0f;

  /// <summary>Seconds to clear a jam / inspect the weapon.</summary>
  [Export] public double InspectSeconds { get; set; } = 1.2d;

  /// <summary>Melee profile used while this weapon is equipped.</summary>
  [Export] public MeleeDefinition? Melee { get; set; }

  /// <summary>Converts the resource into the engine-agnostic stats the logic uses.</summary>
  public WeaponStats ToStats(MeleeStats? fallbackMelee = null) => new()
  {
    Id = Id,
    DisplayName = DisplayName,
    Mode = Mode,
    BurstCount = BurstCount,
    Damage = Damage,
    Range = Range,
    FireInterval = FireInterval,
    ReloadSeconds = ReloadSeconds,
    MagazineSize = MagazineSize,
    ReserveAmmo = ReserveAmmo,
    SpreadHip = SpreadHip,
    SpreadAim = SpreadAim,
    SpreadPerShot = SpreadPerShot,
    SpreadMax = SpreadMax,
    SpreadRecovery = SpreadRecovery,
    Pellets = Pellets,
    FalloffStart = FalloffStart,
    MinDamageFactor = MinDamageFactor,
    CriticalMultiplier = CriticalMultiplier,
    LimbsMultiplier = LimbsMultiplier,
    Recoil = Recoil,
    AimFovScale = AimFovScale,
    EquipSeconds = EquipSeconds,
    HasFlashlight = HasFlashlight,
    JamChance = JamChance,
    InspectSeconds = InspectSeconds,
    Melee = Melee?.ToStats() ?? fallbackMelee ?? new MeleeStats(),
  };
}
