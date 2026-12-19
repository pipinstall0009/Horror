namespace Horror.Gameplay.Interaction;

using Godot;

/// <summary>
/// Renders a readable key name for prompts, so a rebind in the options menu
/// updates what the HUD tells the player to press.
/// </summary>
public static class InputPrompt
{
  public static string KeyName(string action)
  {
    var events = InputMap.ActionGetEvents(action);
    using var storage = (Godot.Collections.Array)events;
    string? fallback = null;
    foreach (var @event in events)
    {
      fallback ??= @event.AsText();
      if (@event is InputEventKey key && key.PhysicalKeycode != Key.None)
      {
        return OS.GetKeycodeString(key.PhysicalKeycode);
      }
    }

    return fallback ?? action;
  }

  /// <summary>Builds a "&lt;key&gt; — &lt;verb&gt;" prompt.</summary>
  public static string For(string action, string verb) => $"{KeyName(action)} — {verb}";
}
