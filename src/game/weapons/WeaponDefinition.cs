namespace Horror.Gameplay.Weapons;

using Godot;

/// <summary>Content definition for the equipped weapon. Data only, no behaviour.</summary>
[GlobalClass]
public partial class WeaponDefinition : Resource
{
  [Export] public string Id { get; set; } = "sidearm";

  [Export] public string DisplayName { get; set; } = "Пистолет";

  [Export] public int Damage { get; set; } = 24;

  [Export] public float Range { get; set; } = 60f;

  /// <summary>Minimum seconds between shots.</summary>
  [Export] public float FireInterval { get; set; } = 0.22f;

  [Export] public double ReloadSeconds { get; set; } = 1.6d;

  [Export] public int MagazineSize { get; set; } = 12;

  [Export] public int ReserveAmmo { get; set; } = 36;
}
