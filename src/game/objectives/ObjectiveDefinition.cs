namespace Horror.Gameplay.Objectives;

using Godot;
using Horror.Logic.Objectives;

/// <summary>
/// One objective as content: title, description and the single rule that
/// completes it (an item, an enemy kind or a session flag).
/// </summary>
[GlobalClass]
public partial class ObjectiveDefinition : Resource
{
  [Export] public string Id { get; set; } = string.Empty;

  [Export] public string Title { get; set; } = string.Empty;

  [Export] public string Description { get; set; } = string.Empty;

  [Export] public string RequiredItemId { get; set; } = string.Empty;

  [Export] public string RequiredEnemyKind { get; set; } = string.Empty;

  [Export] public string RequiredFlag { get; set; } = string.Empty;

  /// <summary>Objectives that are active as soon as the run starts.</summary>
  [Export] public bool AutoActivate { get; set; }

  public ObjectiveInfo ToInfo() => new(
    Id,
    Title,
    Description,
    EObjectiveState.Inactive,
    NullIfEmpty(RequiredItemId),
    NullIfEmpty(RequiredEnemyKind),
    NullIfEmpty(RequiredFlag),
    AutoActivate
  );

  private static string? NullIfEmpty(string value)
    => string.IsNullOrEmpty(value) ? null : value;
}
