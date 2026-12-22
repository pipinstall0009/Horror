namespace Horror.Tests;

using System;
using System.Linq;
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
  public void MissingSlotIsNotReportedAsDeleted()
  {
    _saves.Delete("invalid/path").ShouldBeFalse();
    _saves.Delete("unit_test_missing_delete").ShouldBeFalse();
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
    document.SetChunk("world", new WorldSaveChunk { LevelName = "FamilyHome" });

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
      world!.LevelName.ShouldBe("FamilyHome");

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
      "LevelName": "FamilyHome",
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
      world!.LevelName.ShouldBe("FamilyHome");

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
    document.SetChunk("world", new WorldSaveChunk { LevelName = "FamilyHome" });
    store.Store(document);

    store.HasQuicksave.ShouldBeTrue();
    store.Document!.GetChunk<WorldSaveChunk>("world")!.LevelName.ShouldBe("FamilyHome");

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
  [Test]
  public void VersionTwoKeepsExtensionChunksAndUpgradesOnWrite()
  {
    const string old = """{"Version":2,"Chunks":{"world":{"LevelName":"Chapter"},"mod":{"id":12}}}""";
    var document = SaveCodec.Decode(old).ShouldNotBeNull();
    document.Version.ShouldBe(3);
    var text = SaveCodec.Encode(document);
    var loaded = SaveCodec.Decode(text).ShouldNotBeNull();
    loaded.Chunks["mod"].GetProperty("id").GetInt32().ShouldBe(12);
    SaveCodec.Encode(loaded).ShouldBe(text);
    SaveCodec.Decode(text.Replace("Chapter", "Changed", StringComparison.Ordinal)).ShouldBeNull();
  }

  [Test]
  public void RandomTruncationAndCorruptDocumentsAreRejected()
  {
    var document = new SaveDocument();
    document.SetChunk("player", new PlayerSaveChunk { Health = 77 });
    var text = SaveCodec.Encode(document);
    for (var index = 0; index < text.Length; index++)
    {
      SaveCodec.Decode(text[..index]).ShouldBeNull();
    }

    var random = new Random(583);
    for (var sample = 0; sample < 2000; sample++)
    {
      var index = random.Next(text.Length);
      var corrupted = text[..index] + (char)random.Next(32) + text[(index + 1)..];
      SaveCodec.Decode(corrupted).ShouldBeNull();
    }

    SaveCodec.Decode("""{"Version":2,"Chunks":{"weapon":{"Slots":[null]}}}""").ShouldBeNull();
    SaveCodec.Decode("""{"Version":3,"Chunks":{}}""").ShouldBeNull();
    SaveCodec.Decode("""{"Version":99,"Chunks":{}}""").ShouldBeNull();
  }

  [Test]
  public void UndoPreservesUnknownDataAndCannotOverwriteNewProgress()
  {
    const string slot = "unit_test_undo";
    var bytes = System.Text.Encoding.UTF8.GetBytes("""{"Version":55,"Extra":7}""");
    try
    {
      var path = ProjectSettings.GlobalizePath($"user://saves/{slot}.json");
      var preview = ProjectSettings.GlobalizePath($"user://saves/thumbnails/{slot}.png");
      System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(preview)!);
      System.IO.File.WriteAllBytes(path, bytes);
      System.IO.File.WriteAllBytes(preview, bytes);
      using var first = DeletedSlot.TryDelete(slot).ShouldNotBeNull();
      System.IO.File.Exists(preview).ShouldBeFalse();
      first.Restore().ShouldBeTrue();
      System.IO.File.ReadAllBytes(path).ShouldBe(bytes);
      System.IO.File.ReadAllBytes(preview).ShouldBe(bytes);
      using var second = DeletedSlot.TryDelete(slot).ShouldNotBeNull();
      _saves.Write(slot, new SaveDocument()).ShouldBeTrue();
      second.Restore().ShouldBeFalse();
      _saves.Read(slot).ShouldNotBeNull();
    }
    finally
    {
      _saves.Delete(slot);
    }
  }

  [Test]
  public async System.Threading.Tasks.Task ClosingMenuCancelsPendingSlotPublication()
  {
    var reader = new FileSaveSlotReader();
    var published = false;
    var pending = reader.RefreshAsync(_ => published = true);
    reader.Dispose();
    await pending;
    published.ShouldBeFalse();
  }

  [Test]
  public void MenuAndRuntimeReadTheSameMetadata()
  {
    const string slot = "unit_test_metadata";
    var document = new SaveDocument();
    document.SetChunk("world", new WorldSaveChunk { LevelName = "Здание" });
    document.SetChunk("session", new SessionSaveChunk { PlayedSeconds = 456 });
    try
    {
      _saves.Write(slot, document).ShouldBeTrue();
      var entry = new FileSaveSlotReader().ReadSlots().Single(item => item.SlotId == slot);
      entry.LevelId.ShouldBe("Здание");
      entry.PlaytimeSeconds.ShouldBe(456);
      entry.IsValid.ShouldBeTrue();
      _saves.Write("unit_test_meta/data", document).ShouldBeFalse();
      _saves.Delete("unit_test_meta/data");
      _saves.Exists(slot).ShouldBeTrue();
    }
    finally
    {
      _saves.Delete(slot);
    }
  }
}
