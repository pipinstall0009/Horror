namespace Horror.Gameplay.Interaction;

using Godot;

/// <summary>
/// Something the player can look at and use (pickup, door, note, lever). The
/// interaction component only needs this interface, so new interactable types
/// require no changes to the player.
/// </summary>
public interface IInteractable
{
  /// <summary>Hint shown to the player, e.g. "E — открыть дверь".</summary>
  string Prompt { get; }

  bool CanInteract { get; }

  void Interact(Node3D interactor);
}

/// <summary>Finds the nearest <see cref="IInteractable"/> from a hit collider.</summary>
public static class InteractionTargets
{
  public static IInteractable? Find(Node? node)
  {
    while (node is not null)
    {
      if (node is IInteractable interactable)
      {
        return interactable;
      }

      node = node.GetParent();
    }

    return null;
  }
}
