namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Framework;
using Horror.Logic.Save;
using Shouldly;

/// <summary>Verifies the JSON save slot round trip.</summary>
public class SaveManagerTest : TestClass
{
  private SaveManager _saves = null!;

  public SaveManagerTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    var logger = new GameLogger();
    _saves = new SaveManager(logger);
  }

  [Test]
  public void WriteReadDeleteRoundTrip()
  {
    const string slot = "unit_test_slot";
    var document = new SaveDocument();
    document.SetChunk("player", new PlayerSaveChunk
    {
      X = 1.5f,
      Y = 2f,
      Z = 3f,
      Health = 42,
      Battery = 88f,
    });
    document.SetChunk("world", new WorldSaveChunk { LevelName = "Level_01" });

    try
    {
      _saves.Exists(slot).ShouldBeFalse();

      _saves.Write(slot, document);
      _saves.Exists(slot).ShouldBeTrue();

      var loaded = _saves.Read(slot);
      loaded.ShouldNotBeNull();
      loaded!.Version.ShouldBe(SaveDocument.CurrentVersion);

      var world = loaded.GetChunk<WorldSaveChunk>("world");
      world.ShouldNotBeNull();
      world!.LevelName.ShouldBe("Level_01");

      var player = loaded.GetChunk<PlayerSaveChunk>("player");
      player.ShouldNotBeNull();
      player!.Health.ShouldBe(42);
      player.Battery.ShouldBe(88f);

      _saves.Delete(slot);
      _saves.Exists(slot).ShouldBeFalse();
    }
    finally
    {
      if (_saves.Exists(slot))
      {
        _saves.Delete(slot);
      }
    }
  }

  [Test]
  public void MissingSlotReadsNull()
    => _saves.Read("definitely_missing_slot").ShouldBeNull();

  [Test]
  public void LegacyV1SaveIsUpgradedToChunks()
  {
    const string slot = "unit_test_legacy";
    const string legacyJson = """
    {
      "Version": 1,
      "LevelName": "Level_01",
      "PlayerX": 4.5,
      "PlayerY": 1.0,
      "PlayerZ": -2.0,
      "PlayerYaw": 90.0,
      "Health": 55,
      "Battery": 30.0,
      "PlayedSeconds": 120.0,
      "Flags": ["door_open"]
    }
    """;

    var path = System.IO.Path.Combine(
      ProjectSettings.GlobalizePath("user://saves"), $"{slot}.json");
    System.IO.File.WriteAllText(path, legacyJson);

    try
    {
      var loaded = _saves.Read(slot);
      loaded.ShouldNotBeNull();
      loaded!.Version.ShouldBe(SaveDocument.CurrentVersion);

      var player = loaded.GetChunk<PlayerSaveChunk>("player");
      player.ShouldNotBeNull();
      player!.Health.ShouldBe(55);
      player.Battery.ShouldBe(30f);
      player.Yaw.ShouldBe(90f);

      var world = loaded.GetChunk<WorldSaveChunk>("world");
      world!.LevelName.ShouldBe("Level_01");

      var session = loaded.GetChunk<SessionSaveChunk>("session");
      session!.Flags.ShouldContain("door_open");
    }
    finally
    {
      if (_saves.Exists(slot))
      {
        _saves.Delete(slot);
      }
    }
  }

  [Test]
  public void CorruptLegacySaveIsReportedInsteadOfReplaced()
  {
    const string slot = "unit_test_corrupt_legacy";

    // Version 1 with a field that cannot be read. The upgrade has to fail visibly
    // instead of handing back an empty save that looks like a successful load.
    const string corruptJson = """{"Version":1,"PlayerX":"not-a-number"}""";

    var path = System.IO.Path.Combine(
      ProjectSettings.GlobalizePath("user://saves"), $"{slot}.json");
    System.IO.File.WriteAllText(path, corruptJson);

    try
    {
      _saves.Read(slot).ShouldBeNull();
    }
    finally
    {
      if (_saves.Exists(slot))
      {
        _saves.Delete(slot);
      }
    }
  }

  [Test]
  public void QuickSaveStoreIsInMemoryOnly()
  {
    var store = new QuickSaveStore();
    store.HasQuicksave.ShouldBeFalse();

    var document = new SaveDocument();
    document.SetChunk("world", new WorldSaveChunk { LevelName = "Level_01" });
    store.Store(document);

    store.HasQuicksave.ShouldBeTrue();
    store.Document!.GetChunk<WorldSaveChunk>("world")!.LevelName.ShouldBe("Level_01");

    store.Clear();
    store.HasQuicksave.ShouldBeFalse();
  }

  [Test]
  public void AWriteIsSwappedInAndLeavesNoStagingFile()
  {
    const string slot = "unit_test_atomic";
    var document = new SaveDocument();
    document.SetChunk("world", new WorldSaveChunk { LevelName = "Level_02" });

    var staging = System.IO.Path.Combine(
      ProjectSettings.GlobalizePath("user://saves"), $"{slot}.json{SaveManager.TempSuffix}");

    try
    {
      _saves.Write(slot, document);

      _saves.Read(slot)!.GetChunk<WorldSaveChunk>("world")!.LevelName.ShouldBe("Level_02");

      // The file is assembled beside its final name and moved into place, so a crash
      // mid-write cannot leave a half-written slot where a good save was.
      System.IO.File.Exists(staging)
        .ShouldBeFalse("the staging file is moved, never left behind");
    }
    finally
    {
      if (_saves.Exists(slot))
      {
        _saves.Delete(slot);
      }
    }
  }
}
