namespace Horror.Framework;

using Godot;

/// <summary>
/// Global switch for debug printing.
/// <para>
/// Event-level messages respect <see cref="Enabled"/>. Per-frame traces
/// additionally require <see cref="Verbose"/>, so hot-path tracing can stay in
/// the code without costing anything during normal play. Guard call sites with
/// <c>if (DebugOutput.Verbose)</c> so the interpolated string is not built at all
/// when tracing is off.
/// </para>
/// </summary>
public static class DebugOutput
{
  private static bool _enabled;
  private static bool _verbose;

  /// <summary>Master switch for all debug output (event-level messages included).</summary>
  public static bool Enabled
  {
    get => _enabled;
    set
    {
      _enabled = value;
      GD.Print($"[DEBUG] Debug output {(value ? "ON" : "OFF")}");
    }
  }

  /// <summary>Enables per-frame tracing. Always false while <see cref="Enabled"/> is off.</summary>
  public static bool Verbose
  {
    get => _enabled && _verbose;
    set
    {
      _verbose = value;
      GD.Print($"[DEBUG] Verbose tracing {(value ? "ON" : "OFF")}");
    }
  }

  public static void Log(string message)
  {
    if (_enabled)
    {
      GD.Print(message);
    }
  }

  /// <summary>Per-frame message; only printed when verbose tracing is on.</summary>
  public static void Trace(string message)
  {
    if (_enabled && _verbose)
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
