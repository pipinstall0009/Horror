namespace Horror.Logic.Session;

using System.Collections.Generic;

/// <summary>
/// Progression flags for the current run (story beats, unlocked doors, found
/// notes). Backed by the session save chunk, so anything can record progress
/// without owning save code.
/// </summary>
public interface ISessionFlags
{
  IReadOnlyCollection<string> All { get; }

  bool Has(string flag);

  void Set(string flag);

  void Clear();
}
