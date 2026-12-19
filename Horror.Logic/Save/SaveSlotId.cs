namespace Horror.Logic.Save;

using System.Buffers;
using System.Collections.Frozen;

public static class SaveSlotId
{
  private static readonly SearchValues<char> Invalid = SearchValues.Create("<>:\"/\\|?*");
  private static readonly FrozenSet<string> Devices = new[]
  {
    "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
    "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
  }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

  public static bool IsValid(string? id)
  {
    if (string.IsNullOrWhiteSpace(id) || id.Length > 128 || id.AsSpan().ContainsAny(Invalid) ||
        id[^1] is '.' or ' ' || id.Any(char.IsControl))
    {
      return false;
    }

    var dot = id.IndexOf('.');
    return !Devices.Contains(dot < 0 ? id : id[..dot]);
  }
}
