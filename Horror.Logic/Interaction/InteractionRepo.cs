namespace Horror.Logic.Interaction;

using System;
using Chickensoft.Collections;

/// <summary>
/// What the player is currently looking at. The HUD observes
/// <see cref="Prompt"/>, so any interactable can show a hint without knowing how
/// prompts are drawn.
/// </summary>
public interface IInteractionRepo : IDisposable
{
  /// <summary>Prompt text for the focused object, or empty when nothing is focused.</summary>
  IAutoProp<string> Prompt { get; }

  bool HasFocus { get; }

  void Focus(string prompt);

  void Clear();
}

public sealed class InteractionRepo : IInteractionRepo
{
  private readonly AutoProp<string> _prompt = new(string.Empty);

  public IAutoProp<string> Prompt => _prompt;

  public bool HasFocus => !string.IsNullOrEmpty(_prompt.Value);

  public void Focus(string prompt)
  {
    if (!string.Equals(_prompt.Value, prompt, StringComparison.Ordinal))
    {
      _prompt.OnNext(prompt);
    }
  }

  public void Clear() => Focus(string.Empty);

  public void Dispose()
  {
    _prompt.OnCompleted();
    _prompt.Dispose();
    GC.SuppressFinalize(this);
  }
}
