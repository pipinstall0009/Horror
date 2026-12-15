namespace Horror.Framework;

using System;
using Godot;

/// <summary>
/// Thin wrapper around Godot logging that also forwards messages to the in-game
/// console, mirroring the framework logger of the CSharpGodotTools template.
/// </summary>
public sealed class GameLogger
{
  public event Action<string>? MessageLogged;

  public void Log(string message)
  {
    GD.Print(message);
    MessageLogged?.Invoke(message);
  }

  public void Warn(string message)
  {
    GD.PushWarning(message);
    MessageLogged?.Invoke($"[warn] {message}");
  }

  public void Error(string message)
  {
    GD.PushError(message);
    MessageLogged?.Invoke($"[error] {message}");
  }

  public void Error(Exception exception, string context)
    => Error($"{context}: {exception.Message}\n{exception.StackTrace}");
}
