namespace Horror.Gameplay.Weapons;

using System.Collections.Generic;
using Godot;
using Horror.Logic.Combat;

/// <summary>
/// The player's loadout: which weapons are carried, in slot order, and which melee
/// profile is used bare-handed. Adding a weapon is a new entry here — no code
/// change anywhere.
/// </summary>
[GlobalClass]
public partial class WeaponCatalog : Resource
{
  [Export] public Godot.Collections.Array<WeaponDefinition> Weapons { get; set; } = new();

  /// <summary>Melee profile used when nothing else applies (bare hands).</summary>
  [Export] public MeleeDefinition? Unarmed { get; set; }

  /// <summary>Id of the weapon equipped at the start of a run.</summary>
  [Export] public string StartingWeaponId { get; set; } = "sidearm";

  /// <summary>Slots in carried order, as engine-agnostic stats.</summary>
  public IReadOnlyList<WeaponStats> ToStats(float ammoScale = 1f)
  {
    var unarmed = Unarmed?.ToStats();
    var result = new List<WeaponStats>();

    foreach (var weapon in Weapons)
    {
      if (weapon is not null)
      {
        var stats = weapon.ToStats(unarmed);
        result.Add(stats with { ReserveAmmo = Mathf.RoundToInt(stats.ReserveAmmo * ammoScale) });
      }
    }

    return result;
  }
}
