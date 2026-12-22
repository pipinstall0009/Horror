namespace Horror.Logic.Save;

using System;
using System.Collections.Generic;
using System.Text.Json;

/// <summary>
/// Chunked save document. Every gameplay system owns a chunk keyed by a stable
/// id (e.g. "player", "world"), so new systems can extend saves without
/// breaking old files. Chunk payloads are plain POCOs serialized by the
/// framework layer.
/// </summary>
public sealed class SaveDocument
{
  public const int CurrentVersion = 3;

  /// <summary>Monotonic document format version.</summary>
  public int Version { get; set; } = CurrentVersion;

  /// <summary>When the save was created (local time), for display and slots.</summary>
  public DateTime SavedAt { get; set; } = TimeProvider.System.GetLocalNow().DateTime;

  /// <summary>Chunks keyed by system id.</summary>
  public Dictionary<string, System.Text.Json.JsonElement> Chunks { get; set; } = new();

  [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
  public string? Checksum { get; set; }

  public T? GetChunk<T>(string id)
  {
    if (Chunks.TryGetValue(id, out var element))
    {
      return SaveJsonContext.Default.GetTypeInfo(typeof(T)) is { } metadata
        ? (T?)element.Deserialize(metadata)
        : element.Deserialize<T>();
    }

    return default;
  }

  public void SetChunk<T>(string id, T chunk)
    => Chunks[id] = SaveJsonContext.Default.GetTypeInfo(typeof(T)) is { } metadata
      ? JsonSerializer.SerializeToElement(chunk, metadata)
      : JsonSerializer.SerializeToElement(chunk);
}

/// <summary>Player state chunk.</summary>
public sealed class PlayerSaveChunk
{
  public float X { get; set; }
  public float Y { get; set; }
  public float Z { get; set; }
  public float Yaw { get; set; }
  public int Health { get; set; } = 100;
  public float Battery { get; set; } = 100f;
  public float Stamina { get; set; } = 100f;
}

/// <summary>World state chunk.</summary>
public sealed class WorldSaveChunk
{
  public string LevelName { get; set; } = "FamilyHome";

  /// <summary>Named entrypoint the player spawns at (may be null for the default).</summary>
  public string? Entrypoint { get; set; }
}

/// <summary>Global game session chunk.</summary>
public sealed class SessionSaveChunk
{
  public Horror.Logic.Menu.NewGameSetup? Setup { get; set; }
  public int SavesUsed { get; set; }
  public double PlayedSeconds { get; set; }
  public List<string> Flags { get; set; } = new();
}

/// <summary>Inventory contents.</summary>
public sealed class InventorySaveChunk
{
  public List<Items.ItemStack> Items { get; set; } = new();
}

/// <summary>Objective progress.</summary>
public sealed class ObjectiveSaveChunk
{
  public List<string> Active { get; set; } = new();
  public List<string> Completed { get; set; } = new();
}

/// <summary>Ammo of one carried weapon.</summary>
public sealed class WeaponSlotSaveChunk
{
  public string Id { get; set; } = string.Empty;
  public int Ammo { get; set; }
  public int Reserve { get; set; }
}

/// <summary>Weapon loadout state: which weapon is equipped and its ammo.</summary>
public sealed class WeaponSaveChunk
{
  /// <summary>
  /// Ammo of the equipped weapon. Kept for saves written before the player could
  /// carry several weapons; those are folded into the matching slot on load.
  /// </summary>
  public int Ammo { get; set; }

  public int Reserve { get; set; }

  /// <summary>Id of the equipped weapon.</summary>
  public string? CurrentId { get; set; }

  /// <summary>Ammo of every carried weapon.</summary>
  public List<WeaponSlotSaveChunk> Slots { get; set; } = new();
}

/// <summary>
/// Migrates documents written by older versions to <see cref="SaveDocument.CurrentVersion"/>.
/// Version 1 was a flat payload (LevelName, PlayerX, ..., Health, Battery);
/// it is upgraded here into chunks before applying current disk integrity rules.
/// </summary>
public static class SaveMigrations
{
  public static SaveDocument Upgrade(SaveDocument document)
  {
    if (document.Version == SaveDocument.CurrentVersion)
    {
      return document;
    }

    if (document.Version == 2)
    {
      // v3 adds an on-disk checksum. Chunk names and data stay unchanged.
      document.Version = SaveDocument.CurrentVersion;
      return document;
    }

    if (document.Version == 1)
    {
      return UpgradeFromLegacyV1(document);
    }

    // Unknown future version: keep as-is, systems must tolerate missing chunks.
    return document;
  }

  private static SaveDocument UpgradeFromLegacyV1(SaveDocument document)
  {
    // The framework layer packs the raw legacy payload under the "legacy" chunk.
    var legacy = document.Chunks.TryGetValue("legacy", out var element)
      ? element.Deserialize(SaveJsonContext.Default.LegacySaveV1)
      : null;

    if (legacy is null)
    {
      // Nothing to migrate: hand back an empty current document.
      return new SaveDocument();
    }

    var result = new SaveDocument { SavedAt = legacy.SavedAt };
    result.SetChunk("player", new PlayerSaveChunk
    {
      X = legacy.PlayerX,
      Y = legacy.PlayerY,
      Z = legacy.PlayerZ,
      Yaw = legacy.PlayerYaw,
      Health = legacy.Health,
      Battery = legacy.Battery,
    });
    result.SetChunk("world", new WorldSaveChunk { LevelName = legacy.LevelName });
    result.SetChunk("session", new SessionSaveChunk
    {
      PlayedSeconds = legacy.PlayedSeconds,
      Flags = legacy.Flags,
    });
    return result;
  }

  /// <summary>Shape of the old flat save file (v1).</summary>
  public sealed class LegacySaveV1
  {
    public int Version { get; set; } = 1;
    public DateTime SavedAt { get; set; } = TimeProvider.System.GetLocalNow().DateTime;
    public string LevelName { get; set; } = "FamilyHome";
    public float PlayerX { get; set; }
    public float PlayerY { get; set; }
    public float PlayerZ { get; set; }
    public float PlayerYaw { get; set; }
    public int Health { get; set; } = 100;
    public float Battery { get; set; } = 100f;
    public double PlayedSeconds { get; set; }
    public List<string> Flags { get; set; } = new();
  }
}
