namespace Horror.Tests;

using System.IO;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Gameplay.Content;
using Horror.Gameplay.Items;
using Horror.Gameplay.Levels;
using Horror.Gameplay.Objectives;
using Horror.Gameplay.Weapons;
using Horror.Logic.Content;
using Shouldly;

public sealed class ContentCatalogTest : TestClass
{
  public ContentCatalogTest(Node scene) : base(scene) { }

  [Test]
  public void MalformedMeleeAndUnknownEnemiesCannotSilentlySpawn()
  {
    using var melee = new MeleeDefinition { Range = float.NaN };
    Should.Throw<InvalidDataException>(() => ContentModule.ValidateMelee(melee));
    var factory = new Horror.Gameplay.Enemies.EnemyFactory();
    using var scene = new PackedScene();
    factory.Register("default", scene);
    factory.Resolve("typo").ShouldBeNull();
  }

  [Test]
  public void DuplicateIdsAndMissingReferencesIdentifyTheirSource()
  {
    var error = Should.Throw<InvalidDataException>(() =>
      new ContentIndex<string>("weapons", ["knife", "knife"], item => item));
    error.Message.ShouldContain("weapons[1].Id");
    var index = new ContentIndex<string>("items", ["card"], item => item);
    index.Require(new("card"), "door").ShouldBe("card");
    Should.Throw<InvalidDataException>(() => index.Require(new("CARD"), "door.RequiredItemId"))
      .Message.ShouldContain("door.RequiredItemId");
  }

  [Test]
  public void ShippedCatalogsResolveByUid()
  {
    var items = GD.Load<ItemCatalog>(ContentModule.ITEM_CATALOG_PATH);
    var objectives = GD.Load<ObjectiveCatalog>(ContentModule.OBJECTIVE_CATALOG_PATH);
    var weapons = GD.Load<WeaponCatalog>(ContentModule.WEAPON_CATALOG_PATH);
    ContentModule.Validate(items, objectives, weapons);
    items.Find("keycard").ShouldNotBeNull();
    var levels = GD.Load<LevelCatalog>("uid://bvv5j381qqvcv");
    levels.Validate();
    GD.Load<PackedScene>(levels.ResolvePath(levels.DefaultLevelId)!).ShouldNotBeNull();
  }
}
