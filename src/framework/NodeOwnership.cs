namespace Horror.Framework;

using Godot;

internal static class NodeOwnership
{
  extension(Node parent)
  {
    /// <summary>The tree owns the new child. Callers keep a borrowed reference.</summary>
    internal T AttachChild<T>(T child) where T : Node
    {
      parent.AddChild(child);
      return child;
    }
  }
}
