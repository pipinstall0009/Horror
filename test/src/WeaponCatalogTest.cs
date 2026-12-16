namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Gameplay.Weapons;
using Horror.Logic.Combat;
using Shouldly;

/// <summary>
/// Verifies that the weapon content actually loads: a .tres typo would otherwise
/// only show up as a weapon that does not shoot. Enums in particular have to
/// survive the resource round trip, or the pistol would silently become a club.
/// </summary>
public class WeaponCatalogTest : TestClass
{
  private const string CATALOG_PATH = "res://src/game/weapons/WeaponCatalog.tres";

  public WeaponCatalogTest(Node testScene) : base(testScene) { }

  private static WeaponCatalog Load()
  {
    var catalog = GD.Load<WeaponCatalog>(CATALOG_PATH);
    catalog.ShouldNotBeNull();
    return catalog!;
  }

  [Test]
  public void CatalogLoadsEveryWeapon()
  {
    var catalog = Load();

    catalog.Weapons.Count.ShouldBe(3);
    catalog.ToStats().Count.ShouldBe(3);
  }

  [Test]
  public void FireModesSurviveTheResourceRoundTrip()
  {
    var stats = Load().ToStats();

    stats[0].Id.ShouldBe("sidearm");
    stats[0].Mode.ShouldBe(EFireMode.Semi);
    stats[0].Ranged.ShouldBeTrue();

    stats[1].Id.ShouldBe("shotgun");
    stats[1].Mode.ShouldBe(EFireMode.Semi);
    stats[1].Pellets.ShouldBe(8);

    // The knife is a melee-only slot: no fire mode means no ranged attack.
    stats[2].Id.ShouldBe("knife");
    stats[2].Mode.ShouldBe(EFireMode.None);
    stats[2].Ranged.ShouldBeFalse();
  }

  [Test]
  public void NumbersSurviveTheResourceRoundTrip()
  {
    var pistol = Load().ToStats()[0];

    pistol.Damage.ShouldBe(24);
    pistol.MagazineSize.ShouldBe(12);
    pistol.ReserveAmmo.ShouldBe(36);
    pistol.ReloadSeconds.ShouldBe(1.6d, 0.0001d);
    pistol.CriticalMultiplier.ShouldBe(2.6f, 0.0001f);
    pistol.FalloffStart.ShouldBe(20f, 0.0001f);
  }

  [Test]
  public void EveryWeaponCarriesAMeleeProfile()
  {
    foreach (var stats in Load().ToStats())
    {
      stats.Melee.LightDamage.ShouldBeGreaterThan(0);
      stats.Melee.HeavyDamage.ShouldBeGreaterThan(stats.Melee.LightDamage);
      stats.Melee.Range.ShouldBeGreaterThan(0f);
      stats.Melee.StaminaLight.ShouldBeGreaterThan(0f);
    }
  }

  [Test]
  public void TheKnifeIsTheMeleeProfileOfItsSlot()
  {
    var knife = Load().ToStats()[2];

    knife.Melee.Id.ShouldBe("knife");
    knife.Melee.ComboSteps.ShouldBe(3);
    knife.Melee.ParrySeconds.ShouldBeGreaterThan(0f);
  }

  [Test]
  public void TheLoadoutContainsItsStartingWeapon()
  {
    var catalog = Load();

    catalog.ToStats().ShouldContain(stats => stats.Id == catalog.StartingWeaponId);
  }

  [Test]
  public void BareHandsProfileIsAvailableAsAFallback()
  {
    var catalog = Load();

    catalog.Unarmed.ShouldNotBeNull();
    catalog.Unarmed!.ToStats().LightDamage.ShouldBeGreaterThan(0);
  }
}
