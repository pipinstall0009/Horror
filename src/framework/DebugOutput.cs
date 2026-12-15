namespace Horror.Framework;

using Godot;

/// <summary>
/// Zentraler Schalter für den Debug-Ausgang (GD.Print).
/// Über die Konsole ein-/ausschaltbar: <c>debug_toggle</c> oder <c>debug_output on|off</c>.
/// </summary>
public static class DebugOutput
{
  private static bool _enabled;

  public static bool Enabled
  {
    get => _enabled;
    set
    {
      _enabled = value;
      GD.Print($"[DEBUG] Debug output {(value ? "ON" : "OFF")}");
    }
  }

  public static void Log(string message)
  {
    if (_enabled)
    {
      GD.Print(message);
    }
  }

  public static void LogErr(string message)
  {
    if (_enabled)
    {
      GD.PrintErr(message);
    }
  }
}