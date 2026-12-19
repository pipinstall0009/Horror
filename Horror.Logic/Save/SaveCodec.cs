namespace Horror.Logic.Save;

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

[JsonSerializable(typeof(SaveDocument))]
[JsonSerializable(typeof(SaveMigrations.LegacySaveV1))]
[JsonSerializable(typeof(PlayerSaveChunk))]
[JsonSerializable(typeof(WorldSaveChunk))]
[JsonSerializable(typeof(SessionSaveChunk))]
[JsonSerializable(typeof(InventorySaveChunk))]
[JsonSerializable(typeof(ObjectiveSaveChunk))]
[JsonSerializable(typeof(WeaponSaveChunk))]
internal sealed partial class SaveJsonContext : JsonSerializerContext;

public static class SaveCodec
{
  private static readonly SaveJsonContext Json = SaveJsonContext.Default;

  public static string Encode(SaveDocument document)
  {
    ArgumentNullException.ThrowIfNull(document);
    if (document.Version != SaveDocument.CurrentVersion || !ValidChunks(document))
    {
      throw new ArgumentException("Cannot persist an invalid save document.", nameof(document));
    }

    var snapshot = new SaveDocument { Chunks = document.Chunks, SavedAt = document.SavedAt };
    snapshot.Checksum = ComputeChecksum(snapshot);
    return JsonSerializer.Serialize(snapshot, Json.SaveDocument);
  }

  public static SaveDocument? Decode(string text)
  {
    if (string.IsNullOrWhiteSpace(text))
    {
      return null;
    }

    try
    {
      using var parsed = JsonDocument.Parse(text);
      var root = parsed.RootElement;
      if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("Version", out var version) ||
          version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var schema) ||
          schema is < 1 or > SaveDocument.CurrentVersion)
      {
        return null;
      }

      if (schema == 1)
      {
        if (!root.TryGetProperty("LevelName", out _) || root.Deserialize(Json.LegacySaveV1) is not { } legacy)
        {
          return null;
        }

        var flat = new SaveDocument { Version = 1, SavedAt = legacy.SavedAt };
        flat.SetChunk("legacy", legacy);
        var upgraded = SaveMigrations.Upgrade(flat);
        return ValidChunks(upgraded) ? upgraded : null;
      }

      if (!root.TryGetProperty("Chunks", out var chunks) || chunks.ValueKind != JsonValueKind.Object ||
          root.Deserialize(Json.SaveDocument) is not { } document)
      {
        return null;
      }

      var checksum = document.Checksum;
      document.Checksum = null;
      if (schema == SaveDocument.CurrentVersion)
      {
        if (checksum is null || !string.Equals(checksum, ComputeChecksum(document), StringComparison.Ordinal))
        {
          return null;
        }
      }
      else if (checksum is not null)
      {
        return null;
      }

      return ValidChunks(document) ? SaveMigrations.Upgrade(document) : null;
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private static string ComputeChecksum(SaveDocument document)
    => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(document, Json.SaveDocument)));

  private static bool ValidChunks(SaveDocument document)
  {
    foreach (var (id, value) in document.Chunks)
    {
      if (string.IsNullOrWhiteSpace(id) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
      {
        return false;
      }

      // Materialize known types before any provider can mutate the running game.
      var valid = id switch
      {
        "player" => value.Deserialize(Json.PlayerSaveChunk) is { } player &&
          float.IsFinite(player.X) && float.IsFinite(player.Y) && float.IsFinite(player.Z) &&
          float.IsFinite(player.Yaw) && float.IsFinite(player.Battery) && float.IsFinite(player.Stamina),
        "world" => !string.IsNullOrWhiteSpace(value.Deserialize(Json.WorldSaveChunk)?.LevelName),
        "session" => value.Deserialize(Json.SessionSaveChunk) is { Flags: not null } session &&
          session.SavesUsed >= 0 && session.PlayedSeconds >= 0 && session.PlayedSeconds < TimeSpan.MaxValue.TotalSeconds,
        "inventory" => value.Deserialize(Json.InventorySaveChunk) is { Items: not null } inventory &&
          inventory.Items.TrueForAll(item => item.Amount > 0 && !string.IsNullOrWhiteSpace(item.ItemId)),
        "objectives" => value.Deserialize(Json.ObjectiveSaveChunk) is { Active: not null, Completed: not null } objectives &&
          objectives.Active.TrueForAll(item => item is not null) && objectives.Completed.TrueForAll(item => item is not null),
        "weapon" => value.Deserialize(Json.WeaponSaveChunk) is { Slots: not null } weapons &&
          weapons.Slots.TrueForAll(slot => slot is not null && !string.IsNullOrWhiteSpace(slot.Id)),
        _ => true,
      };
      if (!valid)
      {
        return false;
      }
    }

    return true;
  }
}
