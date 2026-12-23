namespace Horror.UI;

using Godot;

/// <summary>Completion and personal afterword survive new games and slot deletion.</summary>
internal static class StoryAfterwordStore
{
  private const string Path = "user://story_afterword.cfg";

  public static bool Read(out string ending, out string relation, out string name)
  {
    using var config = new ConfigFile();
    if (config.Load(Path) != Error.Ok)
    {
      ending = relation = name = "";
      return false;
    }
    ending = config.GetValue("story", "ending", "").AsString();
    relation = config.GetValue("afterword", "relation", "").AsString();
    name = config.GetValue("afterword", "name", "").AsString();
    return ending.Length > 0;
  }

  public static Error MarkComplete(string ending)
  {
    if (string.IsNullOrWhiteSpace(ending) || Read(out _, out _, out _))
    {
      return Error.Ok;
    }
    using var config = new ConfigFile();
    config.SetValue("story", "ending", ending);
    return config.Save(Path);
  }

  public static Error SaveChoice(string relation, string name)
  {
    if (!Read(out var ending, out _, out _))
    {
      return Error.Unavailable;
    }
    using var config = new ConfigFile();
    config.SetValue("story", "ending", ending);
    config.SetValue("afterword", "relation", relation);
    config.SetValue("afterword", "name", name);
    return config.Save(Path);
  }
}
