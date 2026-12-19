namespace Horror.Tests;

using System;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Gameplay;
using Horror.Gameplay.Combat;
using Horror.Gameplay.Weapons;
using Horror.Logic.Combat;
using Shouldly;

/// <summary>
/// The whole combat chain against the real enemy scene and a real physics world: a
/// shot has to reach a <see cref="Hitbox"/>, land in the right zone, take the zone
/// multiplier and be able to kill; a swing has to hit what it faces and nothing
/// else. <c>BallisticsTest</c> covers the maths and <c>CombatLogicTest</c> the state
/// machine — this covers the plumbing that turns a weapon into damage, which is
/// where a hitbox on the wrong layer or a bad query mask hides.
/// </summary>
/// <remarks>
/// Freeing a node takes effect at the end of the frame, and every test in a suite
/// runs inside the same one, so each test builds its arena in its own patch of
/// world <see cref="ArenaSpacing"/> metres from the last. Without that, a previous
/// test's enemy is still standing where the next one aims.
/// </remarks>
public sealed class CombatIntegrationTest : TestClass, System.IDisposable
{
  private const int EnemyHealth = 100;
  private const float ArenaSpacing = 400f;
  private const string EnemyScenePath = "res://src/game/enemy/Enemy.tscn";
  private const string CatalogPath = "res://src/game/weapons/WeaponCatalog.tres";

  private readonly Node _scene;
  private readonly PackedScene _enemyScene;
  private readonly WeaponCatalog _catalog;
  private readonly HitscanResolver _resolver = new(seed: 20260816);

  private Node3D _arena = null!;
  private Vector3 _origin;
  private int _count;

  public CombatIntegrationTest(Node testScene) : base(testScene)
  {
    _scene = testScene;
    _enemyScene = GD.Load<PackedScene>(EnemyScenePath);
    _catalog = GD.Load<WeaponCatalog>(CatalogPath);
  }

  [Setup]
  public void Setup()
  {
    _count++;
    _origin = new Vector3(_count * ArenaSpacing, 0f, 0f);
    _arena = new Node3D { Name = $"Arena{_count}", Position = _origin };
    _scene.AddChild(_arena);

    // Something to stand on, and something a missed shot can hit.
    var floor = new StaticBody3D { Name = "Floor", CollisionLayer = 1, CollisionMask = 0 };
    floor.AddChild(new CollisionShape3D
    {
      Shape = new BoxShape3D { Size = new Vector3(200f, 1f, 200f) },
      Position = new Vector3(0f, -0.5f, 0f),
    });
    _arena.AddChild(floor);
    Settle(_arena);
  }

  [Cleanup]
  public void Dispose() => _arena.QueueFree();

  [Test]
  public void ThinWallBlocksMeleeDamage()
  {
    var enemy = SpawnEnemy(new Vector3(0f, 0f, -1.5f));
    var wall = new StaticBody3D { CollisionLayer = 1, Position = new Vector3(0f, 1f, -0.75f) };
    wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(3f, 3f, 0.1f) } });
    _arena.AddChild(wall);
    Settle(wall);
    var outcome = Sweep(StatsOf("knife").Melee, new Vector3(0f, 1f, 0f));
    outcome.HitFlesh.ShouldBeFalse();
    enemy.Repo.Health.Value.ShouldBe(EnemyHealth);
  }

  [Test]
  public void ShotHitsTheTorsoAndTakesTheZoneMultiplier()
  {
    var enemy = SpawnEnemy(new Vector3(0f, 0f, -8f));
    var pistol = StatsOf("sidearm");
    var from = new Vector3(0f, 1f, 0f);

    var shot = Fire(pistol, from);

    shot.HitFlesh.ShouldBeTrue("the shot has to find the torso hitbox");
    shot.HitWorld.ShouldBeFalse();
    shot.Critical.ShouldBeFalse();
    shot.Killed.ShouldBeFalse();

    var expected = Ballistics.DamageAt(pistol, Distance(from, shot.Point), EHitZone.Body);
    expected.ShouldBeGreaterThan(0);
    enemy.Repo.Health.Value.ShouldBe(EnemyHealth - expected);
  }

  [Test]
  public void HeadShotIsCriticalAndHitsHarder()
  {
    var enemy = SpawnEnemy(new Vector3(0f, 0f, -8f));
    var pistol = StatsOf("sidearm");
    var from = new Vector3(0f, 1.66f, 0f);

    var shot = Fire(pistol, from);

    shot.HitFlesh.ShouldBeTrue("the shot has to find the head hitbox");
    shot.Critical.ShouldBeTrue();

    var distance = Distance(from, shot.Point);
    var body = Ballistics.DamageAt(pistol, distance, EHitZone.Body);
    var head = Ballistics.DamageAt(pistol, distance, EHitZone.Head);

    head.ShouldBeGreaterThan(body);
    enemy.Repo.Health.Value.ShouldBe(EnemyHealth - head);
  }

  [Test]
  public void DamageFallsOffWithDistance()
  {
    var enemy = SpawnEnemy(new Vector3(0f, 0f, -50f));
    var pistol = StatsOf("sidearm");
    var from = new Vector3(0f, 1f, 0f);

    var shot = Fire(pistol, from);

    shot.HitFlesh.ShouldBeTrue();
    var distance = Distance(from, shot.Point);
    var expected = Ballistics.DamageAt(pistol, distance, EHitZone.Body);

    distance.ShouldBeGreaterThan(pistol.FalloffStart);
    expected.ShouldBeLessThan(pistol.Damage);
    enemy.Repo.Health.Value.ShouldBe(EnemyHealth - expected);
  }

  [Test]
  public void AnEnemyWithoutHitboxesStillGetsHurt()
  {
    var enemy = SpawnEnemy(new Vector3(0f, 0f, -8f), withHitboxes: false);
    var pistol = StatsOf("sidearm");

    var shot = Fire(pistol, new Vector3(0f, 1f, 0f));

    shot.HitFlesh.ShouldBeTrue("a scene without hitboxes still has to be hurtable");
    enemy.Repo.Health.Value.ShouldBeLessThan(EnemyHealth);
  }

  [Test]
  public void MeleeSwingHitsWhatItFaces()
  {
    var enemy = SpawnEnemy(new Vector3(0f, 0f, -1.5f));
    var knife = StatsOf("knife").Melee;

    var swing = Sweep(knife, new Vector3(0f, 1f, 0f));

    swing.HitFlesh.ShouldBeTrue("the knife has to reach what stands right in front of the player");
    swing.Critical.ShouldBeFalse("a chest-height stab is not a head hit");

    var expected = Ballistics.MeleeDamage(knife, EMeleeAttack.Light, 0, EHitZone.Body);
    enemy.Repo.Health.Value.ShouldBe(EnemyHealth - expected);
  }

  [Test]
  public void MeleeSwingHitsTheHeadWhenAimedAtIt()
  {
    var enemy = SpawnEnemy(new Vector3(0f, 0f, -1.5f));
    var knife = StatsOf("knife").Melee;

    var swing = Sweep(knife, new Vector3(0f, 1.66f, 0f));

    swing.HitFlesh.ShouldBeTrue();
    swing.Critical.ShouldBeTrue("a stab at head height has to count as a weak point hit");
    enemy.Repo.Health.Value.ShouldBeLessThan(EnemyHealth - 1);
  }

  [Test]
  public void MeleeSwingMissesWhatIsBehind()
  {
    var enemy = SpawnEnemy(new Vector3(0f, 0f, 1.5f));
    var knife = StatsOf("knife").Melee;

    var swing = Sweep(knife, new Vector3(0f, 1f, 0f));

    swing.HitFlesh.ShouldBeFalse("a swing only reaches the cone in front of the player");
    enemy.Repo.Health.Value.ShouldBe(EnemyHealth);
  }

  [Test]
  public void MeleeSwingMissesWhatIsOutOfReach()
  {
    var enemy = SpawnEnemy(new Vector3(0f, 0f, -6f));
    var knife = StatsOf("knife").Melee;

    Sweep(knife, new Vector3(0f, 1f, 0f)).HitFlesh.ShouldBeFalse();
    enemy.Repo.Health.Value.ShouldBe(EnemyHealth);
  }

  [Test]
  public void AHeavySwingHurtsMoreThanALightOne()
  {
    var target = SpawnEnemy(new Vector3(0f, 0f, -1.5f));
    var knife = StatsOf("knife").Melee;
    var from = new Vector3(0f, 1f, 0f);

    Sweep(knife, from).HitFlesh.ShouldBeTrue();
    var afterLight = target.Repo.Health.Value;

    Sweep(knife, from, EMeleeAttack.Heavy).HitFlesh.ShouldBeTrue();
    var afterHeavy = target.Repo.Health.Value;

    (afterLight - afterHeavy).ShouldBeGreaterThan(EnemyHealth - afterLight);
  }

  [Test]
  public async System.Threading.Tasks.Task EnoughHitsKillAnEnemy()
  {
    var enemy = SpawnEnemy(new Vector3(0f, 0f, -8f));
    var pistol = StatsOf("sidearm");
    var from = new Vector3(0f, 1f, 0f);
    var shots = 0;
    var killed = false;

    while (!killed && shots < 20)
    {
      killed = Fire(pistol, from).Killed;
      shots++;
    }

    shots.ShouldBeGreaterThan(1);
    killed.ShouldBeTrue();
    enemy.IsAlive.ShouldBeFalse();
    enemy.Repo.Health.Value.ShouldBeLessThanOrEqualTo(0);
    Horror.Framework.Bootstrap.Instance.Audio.StopEffects();
    await _scene.ToSignal(_scene.GetTree().CreateTimer(0.15), SceneTreeTimer.SignalName.Timeout);
  }

  [Test]
  public void TheCatalogCarriesTheWholeLoadout()
  {
    StatsOf("sidearm").Mode.ShouldBe(EFireMode.Semi);
    StatsOf("shotgun").Pellets.ShouldBeGreaterThan(1);
    StatsOf("knife").Ranged.ShouldBeFalse();
    StatsOf("knife").Melee.LightDamage.ShouldBeGreaterThan(0);
  }

  /// <summary>Fires one shot straight down the enemy scene's -Z, with no spread.</summary>
  private ShotOutcome Fire(in WeaponStats stats, Vector3 from)
    => _resolver.Fire(
      _arena.GetWorld3D(),
      _origin + from,
      Basis.Identity,
      default,
      stats,
      spreadDegrees: 0f,
      pellets: stats.Pellets,
      source: "test"
    );

  /// <summary>Sweeps one melee arc straight ahead of the player.</summary>
  private ShotOutcome Sweep(in MeleeStats melee, Vector3 from, EMeleeAttack attack = EMeleeAttack.Light)
    => _resolver.Sweep(
      _arena.GetWorld3D(),
      _origin + from,
      Basis.Identity,
      default,
      melee,
      attack,
      comboStep: 0,
      source: "test"
    );

  /// <summary>Distance from a local weapon position to a world impact point.</summary>
  private float Distance(Vector3 from, Vector3 point) => (_origin + from).DistanceTo(point);

  /// <summary>The engine-agnostic stats of a catalog entry, found by id.</summary>
  private WeaponStats StatsOf(string id)
  {
    var stats = _catalog.ToStats();

    for (var i = 0; i < _catalog.Weapons.Count; i++)
    {
      if (_catalog.Weapons[i].Id == id)
      {
        return stats[i];
      }
    }

    throw new InvalidOperationException($"The weapon catalog has no '{id}'.");
  }

  /// <summary>
  /// Spawns a real enemy that stands still and notices nobody, so a test can aim at
  /// it without the AI walking off.
  /// </summary>
  private Enemy SpawnEnemy(Vector3 position, bool withHitboxes = true)
  {
    var enemy = _enemyScene.Instantiate<Enemy>();
    enemy.Name = $"Enemy{++_count}";
    enemy.MaxHealth = EnemyHealth;
    enemy.MoveSpeed = 0f;
    enemy.DetectRange = 0f;
    enemy.BaseDamage = 0;
    enemy.Position = position;

    if (!withHitboxes)
    {
      foreach (var child in enemy.GetChildren())
      {
        if (child is Hitbox hitbox)
        {
          enemy.RemoveChild(hitbox);
          hitbox.Free();
        }
      }
    }

    _arena.AddChild(enemy);
    Settle(enemy);
    return enemy;
  }

  /// <summary>
  /// Physics queries only see what the physics server already knows about. Nodes
  /// added during a frame are registered with their current transform, so pushing
  /// it in explicitly lets a query find them in the same frame.
  /// </summary>
  private static void Settle(Node node)
  {
    if (node is CollisionObject3D collision)
    {
      collision.ForceUpdateTransform();
    }

    foreach (var child in node.GetChildren())
    {
      Settle(child);
    }
  }
}
