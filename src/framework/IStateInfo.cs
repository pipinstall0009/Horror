namespace Horror.Framework;

/// <summary>
/// Implemented by nodes that expose a human-readable state name to the debug
/// panel (logic-block driven nodes in particular).
/// </summary>
public interface IStateInfo
{
  string StateLabel { get; }
}
