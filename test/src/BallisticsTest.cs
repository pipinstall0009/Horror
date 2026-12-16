namespace Horror.Tests;

using System;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Combat;
using Shouldly;

/// <summary>
/// The combat maths: spread, damage falloff, hit zones and melee damage. These are
/// the numbers that decide how the fight feels, so they are pinned down here.
/// </summary>
public class BallisticsTest : TestClass
{
  private static WeaponStats Gun => new()
  {
    Id = "gun",
    Damage = 20,
    Range = 50f,
    FalloffStart = 10f,
    MinDamageFactor = 0.4f,
    CriticalMultiplier = 3f,
    LimbsMultiplier = 0.5f,
    SpreadHip = 4f,
    SpreadAim = 1f,
    SpreadPerShot = 2f,
    SpreadMax = 6f,
    SpreadRecovery = 5f,
  };

  private static MeleeStats Blade => new()
  {
    Id = "blade",
    LightDamage = 20,
    HeavyDamage = 50,
    ComboSteps = 3,
    ComboFinisherMultiplier = 2f,
    CriticalMultiplier = 2f,
    LimbsMultiplier = 0.5f,
  };

  public BallisticsTest(Node testScene) : base(testScene) { }

  [Test]
  public void FullDamageBeforeFalloffStarts()
    => Ballistics.FalloffFactor(Gun, 9f).ShouldBe(1f);

  [Test]
  public void DamageDropsToTheFloorAtMaximumRange()
    => Ballistics.FalloffFactor(Gun, 50f).ShouldBe(0.4f, 0.001f);

  [Test]
  public void ZoneMultipliersFollowTheStats()
  {
    Ballistics.ZoneMultiplier(Gun, EHitZone.Head).ShouldBe(3f);
    Ballistics.ZoneMultiplier(Gun, EHitZone.Limbs).ShouldBe(0.5f);
    Ballistics.ZoneMultiplier(Gun, EHitZone.Body).ShouldBe(1f);
  }

  [Test]
  public void HeadshotsHurtMoreAndLimbsHurtLess()
  {
    var body = Ballistics.DamageAt(Gun, 5f, EHitZone.Body);

    body.ShouldBe(20);
    Ballistics.DamageAt(Gun, 5f, EHitZone.Head).ShouldBe(60);
    Ballistics.DamageAt(Gun, 5f, EHitZone.Limbs).ShouldBe(10);
  }

  [Test]
  public void DamageNeverFallsBelowOne()
  {
    var weak = new WeaponStats { Damage = 1, Range = 40f, FalloffStart = 2f, MinDamageFactor = 0.1f };

    Ballistics.DamageAt(weak, 40f, EHitZone.Limbs).ShouldBeGreaterThanOrEqualTo(1);
  }

  [Test]
  public void BloomIsCappedAndRecovers()
  {
    var bloom = 0f;

    for (var i = 0; i < 10; i++)
    {
      bloom = Ballistics.AddBloom(Gun, bloom);
    }

    bloom.ShouldBe(6f);
    Ballistics.RecoverBloom(Gun, 6f, 1.0d).ShouldBe(1f);
    Ballistics.RecoverBloom(Gun, 1f, 1.0d).ShouldBe(0f);
  }

  [Test]
  public void SpreadWidensWithBloomAndNarrowsWhenAiming()
  {
    Ballistics.SpreadDegrees(Gun, 0f, false).ShouldBe(4f);
    Ballistics.SpreadDegrees(Gun, 2f, false).ShouldBe(6f);
    Ballistics.SpreadDegrees(Gun, 0f, true).ShouldBe(1f);
  }

  [Test]
  public void FiringStraightHasNoSpread()
  {
    var (yaw, pitch) = Ballistics.SampleSpread(0f, new Random(1));

    yaw.ShouldBe(0f);
    pitch.ShouldBe(0f);
  }

  [Test]
  public void SpreadStaysInsideTheCone()
  {
    var random = new Random(12345);
    var halfAngle = 6f * 0.5f * Ballistics.DegToRad;
    var distinct = 0;
    var previous = 0f;

    for (var i = 0; i < 64; i++)
    {
      var (yaw, pitch) = Ballistics.SampleSpread(6f, random);
      var offset = MathF.Sqrt((yaw * yaw) + (pitch * pitch));

      offset.ShouldBeLessThanOrEqualTo(halfAngle + 0.0001f);

      if (offset != previous)
      {
        distinct++;
        previous = offset;
      }
    }

    // Shots must scatter, not land on one point.
    distinct.ShouldBeGreaterThan(50);
  }

  [Test]
  public void ComboFinisherHitsHarder()
  {
    Ballistics.MeleeDamage(Blade, EMeleeAttack.Light, 0, EHitZone.Body).ShouldBe(20);
    Ballistics.MeleeDamage(Blade, EMeleeAttack.Light, 2, EHitZone.Body).ShouldBe(40);
    Ballistics.MeleeDamage(Blade, EMeleeAttack.Heavy, 0, EHitZone.Body).ShouldBe(50);
  }

  [Test]
  public void MeleeRespectsHitZones()
    => Ballistics.MeleeDamage(Blade, EMeleeAttack.Light, 0, EHitZone.Head).ShouldBe(40);

  [Test]
  public void ComboWrapsBackToTheStart()
  {
    Ballistics.AdvanceCombo(0, Blade).ShouldBe(1);
    Ballistics.AdvanceCombo(1, Blade).ShouldBe(2);
    Ballistics.AdvanceCombo(2, Blade).ShouldBe(0);
  }

  [Test]
  public void ArcCosineMatchesTheHalfAngle()
    => Ballistics.ArcCosine(90f).ShouldBe(MathF.Cos(MathF.PI / 4f), 0.0001f);

  [Test]
  public void HeavyAttacksPushHarderAndCostMore()
  {
    Ballistics.MeleeImpulse(Blade, EMeleeAttack.Heavy)
      .ShouldBeGreaterThan(Ballistics.MeleeImpulse(Blade, EMeleeAttack.Light));

    Ballistics.MeleeStaminaCost(Blade, EMeleeAttack.Heavy)
      .ShouldBeGreaterThan(Ballistics.MeleeStaminaCost(Blade, EMeleeAttack.Light));
  }
}
