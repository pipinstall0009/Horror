namespace Horror.Framework;

using System.Collections.Generic;
using Godot;

/// <summary>
/// Persists user key bindings to <c>user://input_bindings.cfg</c> and applies
/// them on top of the project defaults. Only the physical key code is stored,
/// so rebinding never touches the shipped project.godot defaults.
/// </summary>
public sealed class InputBindingStore
{
  private const string FilePath = "user://input_bindings.cfg";

  /// <summary>Actions the player can rebind from the options menu.</summary>
  public static readonly string[] RebindableActions =
  {
    "move_forward", "move_back", "move_left", "move_right",
    "jump", "sprint", "crouch", "interact", "flashlight", "reload",
    "melee", "heavy", "weapon_next",
  };

  private readonly GameLogger _logger;

  public InputBindingStore(GameLogger logger)
  {
    _logger = logger;
  }

  /// <summary>Loads saved bindings and overrides the project defaults.</summary>
  public void Apply()
  {
    if (!FileAccess.FileExists(FilePath))
    {
      return;
    }

    var config = new ConfigFile();
    if (config.Load(FilePath) != Error.Ok)
    {
      _logger.Error($"Не удалось прочитать {FilePath}.");
      return;
    }

    foreach (var action in RebindableActions)
    {
      if (!InputMap.HasAction(action))
      {
        // A config written by an older build may name an action this one dropped.
        _logger.Warn($"Настройка клавиш: действия '{action}' нет, запись пропущена.");
        continue;
      }

      var value = config.GetValue("bindings", action, Variant.From(0));
      var keycode = value.AsInt32();
      if (keycode <= 0)
      {
        continue;
      }

      InputMap.ActionEraseEvents(action);
      InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = (Key)keycode });
    }
  }

  /// <summary>Rebinds an action to a single key and persists the change.</summary>
  public void Rebind(string action, Key key)
  {
    if (!InputMap.HasAction(action))
    {
      _logger.Warn($"Нельзя переназначить '{action}': такого действия нет.");
      return;
    }

    InputMap.ActionEraseEvents(action);
    InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    Save();
  }

  /// <summary>Restores the shipped default binding for one action.</summary>
  public void ResetAction(string action)
  {
    if (!InputMap.HasAction(action))
    {
      _logger.Warn($"Нельзя сбросить '{action}': такого действия нет.");
      return;
    }

    // Project defaults live in project.godot; erase the override and reload.
    InputMap.ActionEraseEvents(action);
    LoadDefaults(action);
    Save();
  }

  /// <summary>Restores all shipped default bindings.</summary>
  public void ResetAll()
  {
    var missing = new List<string>();

    foreach (var action in RebindableActions)
    {
      if (!InputMap.HasAction(action))
      {
        missing.Add(action);
        continue;
      }

      InputMap.ActionEraseEvents(action);
      LoadDefaults(action);
    }

    if (missing.Count > 0)
    {
      // Reported instead of ignored: a half-done reset saved as if it succeeded
      // is what makes a broken binding list hard to explain.
      _logger.Warn($"Сброс клавиш неполный, действий нет: {string.Join(", ", missing)}.");
    }

    Save();
  }

  /// <summary>Returns the key currently bound to an action, or null.</summary>
  public Key? GetBoundKey(string action)
  {
    foreach (var godotEvent in InputMap.ActionGetEvents(action))
    {
      if (godotEvent is InputEventKey key && key.PhysicalKeycode != Key.None)
      {
        return key.PhysicalKeycode;
      }
    }

    return null;
  }

  private void Save()
  {
    var config = new ConfigFile();

    foreach (var action in RebindableActions)
    {
      var key = GetBoundKey(action);
      if (key is { } bound)
      {
        config.SetValue("bindings", action, (int)bound);
      }
    }

    if (config.Save(FilePath) != Error.Ok)
    {
      _logger.Error($"Не удалось сохранить {FilePath}.");
    }
  }

  /// <summary>
  /// Re-adds the shipped default event for an action by re-reading it from the
  /// engine's built-in default project settings snapshot.
  /// </summary>
  private static void LoadDefaults(string action)
  {
    // Defaults are encoded here so a reset does not depend on project.godot
    // being re-imported. Values mirror the [input] section of project.godot.
    var defaults = new Dictionary<string, Key>
    {
      ["move_forward"] = Key.W,
      ["move_back"] = Key.S,
      ["move_left"] = Key.A,
      ["move_right"] = Key.D,
      ["jump"] = Key.Space,
      ["sprint"] = Key.Shift,
      ["crouch"] = Key.Ctrl,
      ["interact"] = Key.E,
      ["flashlight"] = Key.F,
      ["reload"] = Key.R,
      ["melee"] = Key.V,
      ["heavy"] = Key.G,
      ["weapon_next"] = Key.Q,
    };

    if (defaults.TryGetValue(action, out var key))
    {
      InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    }
  }
}
