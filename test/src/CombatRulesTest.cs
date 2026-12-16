namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Combat;
using Shouldly;

/// <summary>Guard rules: blocking, parrying and the stamina they cost.</summary>
public class CombatRulesTest : TestClass
{
  private static MeleeStats Guard => new()
  {
    BlockDamageFactor = 0.25f,
    BlockStaminaPerHit = 8f,
    ParrySeconds = 0.2f,
    StaminaLight = 5f,
  };

  public CombatRulesTest(Node testScene) : base(testScene) { }

  [Test]
  public void NoGuardTakesFullDamage()
  {
    var hit = CombatRules.Resolve(30, false, true, 5d, Guard);

    hit.Amount.ShouldBe(30);
    hit.Blocked.ShouldBeFalse();
    hit.StaminaCost.ShouldBe(0f);
  }

  [Test]
  public void GuardOnlyHelpsAgainstFrontalHits()
  {
    var hit = CombatRules.Resolve(30, true, false, 5d, Guard);

    hit.Amount.ShouldBe(30);
    hit.Blocked.ShouldBeFalse();
  }

  [Test]
  public void GuardReducesDamageAndCostsStamina()
  {
    var hit = CombatRules.Resolve(40, true, true, 3d, Guard);

    hit.Amount.ShouldBe(10);
    hit.Blocked.ShouldBeTrue();
    hit.Parried.ShouldBeFalse();
    hit.StaminaCost.ShouldBe(8f);
  }

  [Test]
  public void WellTimedGuardParriesTheHitCompletely()
  {
    var hit = CombatRules.Resolve(40, true, true, 0.1d, Guard);

    hit.Amount.ShouldBe(0);
    hit.Blocked.ShouldBeTrue();
    hit.Parried.ShouldBeTrue();
    hit.StaminaCost.ShouldBe(2.5f);
  }

  [Test]
  public void ParryWindowClosesAfterItsTime()
  {
    CombatRules.Resolve(40, true, true, 0.2d, Guard).Parried.ShouldBeTrue();
    CombatRules.Resolve(40, true, true, 0.21d, Guard).Parried.ShouldBeFalse();
  }

  [Test]
  public void BlockedDamageNeverReachesZero()
  {
    // A tiny hit still has to sting a little through a guard.
    CombatRules.Resolve(1, true, true, 5d, Guard).Amount.ShouldBe(1);
  }
}
