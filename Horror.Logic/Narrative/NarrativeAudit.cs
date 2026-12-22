namespace Horror.Logic.Narrative;

using System.Globalization;
using System.Text;

public sealed record NarrativeDependency(string Variable, IReadOnlyList<string> Writes,
  IReadOnlyList<string> Reads, IReadOnlyList<string> Endings);

public sealed record NarrativeAudit(IReadOnlyList<NarrativeDependency> Dependencies,
  IReadOnlyList<string> UnreachableNodes, IReadOnlyList<string> UnusedLines)
{
  public string ToMarkdown()
  {
    var report = new StringBuilder("# Narrative dependencies\n\n| Variable | Writes | Reads | Endings |\n| --- | --- | --- | --- |\n");
    foreach (var dependency in Dependencies)
    {
      report.AppendLine(CultureInfo.InvariantCulture, $"| {dependency.Variable} | {string.Join(", ", dependency.Writes)} | "
        + $"{string.Join(", ", dependency.Reads)} | {string.Join(", ", dependency.Endings)} |");
    }
    report.AppendLine().AppendLine(CultureInfo.InvariantCulture, $"Unreachable nodes: {string.Join(", ", UnreachableNodes)}");
    report.AppendLine(CultureInfo.InvariantCulture, $"Unused lines: {string.Join(", ", UnusedLines)}");
    return report.ToString();
  }
}

public sealed partial class NarrativeCatalog
{
  private readonly NarrativeVariables? _variables;
  private HashSet<string> _actors = new(StringComparer.Ordinal);
  private HashSet<string> _facts = new(StringComparer.Ordinal);
  private HashSet<string> _meters = new(StringComparer.Ordinal);
  public NarrativeAudit Audit { get; }
  internal IEnumerable<NarrativeEnding> Endings => _endingOrder;

  internal void ValidateReplacement(NarrativeCatalog replacement)
  {
    foreach (var entry in _entryOrder)
    {
      if (replacement.Entry(entry.Id) is null)
      {
        throw Invalid("Narrative reload", $"existing scene entry '{entry.Id}' was removed");
      }
    }
  }

  internal void ValidateSnapshotVariables(IEnumerable<KnownFact> knowledge, IEnumerable<string> meters)
  {
    foreach (var fact in knowledge)
    {
      RequireFact(fact.Actor, fact.Id, "save.narrative.knowledge");
    }
    foreach (var meter in meters)
    {
      RequireMeter(meter, "save.narrative.meters");
    }
  }

  private void ValidateRegistry()
  {
    if (_variables is null)
    {
      return;
    }
    if (_variables.Version != 1)
    {
      throw Invalid("Narrative schema", "expected version 1");
    }
    _actors = read(_variables.Actors, "actors");
    _facts = read(_variables.Facts, "facts");
    _meters = read(_variables.Meters, "meters");

    static HashSet<string> read(string[]? ids, string field)
    {
      var index = new HashSet<string>(StringComparer.Ordinal);
      if (ids is null || ids.Any(id => string.IsNullOrWhiteSpace(id) || !index.Add(id)))
      {
        throw Invalid("Narrative schema." + field, "expected unique non-empty IDs");
      }
      return index;
    }
  }

  private void RequireFact(string actor, string fact, string address)
  {
    if (_variables is not null && (!_actors.Contains(actor) || !_facts.Contains(fact)))
    {
      throw Invalid(address, $"unknown actor or fact '{actor}/{fact}'");
    }
  }

  private void RequireMeter(string meter, string address)
  {
    if (_variables is not null && !_meters.Contains(meter))
    {
      throw Invalid(address, $"unknown meter '{meter}'");
    }
  }

  private void ValidateStorylets(NarrativeEntry entry, string field)
  {
    if (entry.Tags is { } tags && (tags.Any(string.IsNullOrWhiteSpace)
      || tags.Distinct(StringComparer.Ordinal).Count() != tags.Length))
    {
      throw Invalid(field + ".tags", "expected unique non-empty tags");
    }

    var ids = new HashSet<string>(StringComparer.Ordinal);
    foreach (var storylet in entry.Storylets ?? [])
    {
      if (storylet is null || string.IsNullOrWhiteSpace(storylet.Id) || storylet.Id.Contains('/')
        || !ids.Add(storylet.Id) || storylet.Cooldown < 0 || storylet.When is null
        || (storylet.OnceOnly && storylet.Cooldown != 0))
      {
        throw Invalid(field + ".storylets", "expected unique IDs, conditions and a valid repeat policy");
      }
      var address = $"{field}.storylets[{storylet.Id}]";
      RequireNode(storylet.Node, address);
      ValidateConditions(storylet.When, address);
    }
  }

  internal void ValidateEcho(NarrativeEcho echo, string destination, string address)
  {
    if (string.IsNullOrWhiteSpace(echo.At)
      || (echo.TextKey is null && echo.Journal is null)
      || (echo.Journal is { } page && Page(page) is null))
    {
      throw Invalid(address + ".echo", "expected a trigger and a line or registered journal page");
    }
    if (echo.At.StartsWith("tag:", StringComparison.Ordinal))
    {
      var tag = echo.At[4..];
      if (!_entryOrder.Any(entry => entry.Id != destination && entry.Tags?.Contains(tag, StringComparer.Ordinal) == true))
      {
        throw Invalid(address + ".echo.at", $"no intermediate entry with tag '{tag}'");
      }
    }
    else if (echo.At == destination || Entry(echo.At) is null)
    {
      throw Invalid(address + ".echo.at", $"unknown intermediate entry '{echo.At}'");
    }
    if (echo.TextKey is { } key)
    {
      _ = Line(key);
    }
  }

  private NarrativeAudit BuildAudit((string Name, NarrativeContent Content)[] packs)
  {
    var references = new SortedDictionary<string, (SortedSet<string> Writes, SortedSet<string> Reads,
      SortedSet<string> Endings)>(StringComparer.Ordinal);
    var lines = new HashSet<string>(_lineReferences, StringComparer.Ordinal);
    var reachable = _reachable.Values.SelectMany(nodes => nodes).ToHashSet(StringComparer.Ordinal);
    var nodes = packs.SelectMany(pack => pack.Content.Nodes).ToArray();
    var orphans = nodes.Select(node => node.Id).Except(reachable, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    foreach (var (_, content) in packs)
    {
      foreach (var entry in content.Entries)
      {
        readConditions(entry.When, entry.Id);
        foreach (var start in entry.Starts ?? [])
        {
          readConditions(start.When, $"{entry.Id}/{start.Node}");
        }
        foreach (var storylet in entry.Storylets ?? [])
        {
          readConditions(storylet.When, $"{entry.Id}/{storylet.Id}");
        }
      }
      foreach (var profile in content.Profiles ?? [])
      {
        foreach (var meter in profile.Meters?.Keys ?? Enumerable.Empty<string>())
        {
          reference("meter", meter).Writes.Add($"profile:{profile.Id}");
        }
      }
      foreach (var ending in content.Endings ?? [])
      {
        readConditions(ending.When, ending.Id, ending: true);
      }
      foreach (var page in content.Pages)
      {
        foreach (var variant in page.Variants ?? [])
        {
          readConditions(variant.When, $"{page.Id}/{variant.Id}");
        }
      }
      foreach (var node in content.Nodes)
      {
        foreach (var reaction in node.Reactions ?? [])
        {
          readConditions(reaction.When, node.Id);
        }
        foreach (var choice in node.Choices)
        {
          var address = $"{node.Id}/{choice.Id}";
          readConditions(choice.When, address);
          readEffects(choice.Effects, address);
          CheckCycle(node.Id, choice.Next, choice.Effects, choice.Voice, address);
          if (choice.Voice is { } voice)
          {
            reference("belief", voice).Writes.Add(address);
          }
          if (choice.Attempt is { } attempt)
          {
            reference("meter", attempt.Resource).Reads.Add(address);
            if (attempt.Risk is { } risk)
            {
              reference("meter", risk.Stress).Reads.Add(address);
              reference("meter", risk.Skill).Reads.Add(address);
            }
            readEffects(attempt.Effects, address + "/fumble");
            CheckCycle(node.Id, attempt.OnFumble, attempt.Effects, choice.Voice, address + "/fumble");
          }
        }
      }
    }
    return new(references.Select(pair => new NarrativeDependency(pair.Key, pair.Value.Writes.ToArray(),
      pair.Value.Reads.ToArray(), pair.Value.Endings.ToArray())).ToArray(), orphans,
      Lines.Keys.Except(lines, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray());

    void readConditions(NarrativeCondition[]? conditions, string address, bool ending = false)
    {
      foreach (var condition in conditions ?? [])
      {
        if (condition.Conditions is { } group)
        {
          readConditions(group, address, ending);
        }
        else
        {
          var id = condition.Kind == "knows" ? $"{condition.Actor}/{condition.Id}" : condition.Id!;
          var link = reference(condition.Kind == "knows" ? "fact" : condition.Kind, id);
          (ending ? link.Endings : link.Reads).Add(address);
        }
      }
    }

    void readEffects(NarrativeEffect[]? effects, string address)
    {
      foreach (var effect in effects ?? [])
      {
        switch (effect.Kind)
        {
          case "learn":
            reference("fact", $"{effect.Actor}/{effect.Id}").Writes.Add(address);
            break;
          case "adjust":
            reference("meter", effect.Id).Writes.Add(address);
            break;
          case "profile":
            reference("profile", effect.Id).Writes.Add(address);
            break;
          case "schedule":
            if (effect.Echo?.TextKey is { } key)
            {
              lines.Add(key);
            }
            readEffects(effect.Then, $"{address}/schedule:{effect.Id}");
            break;
        }
      }
    }

    (SortedSet<string> Writes, SortedSet<string> Reads, SortedSet<string> Endings) reference(string kind, string id)
    {
      var key = $"{kind}:{id}";
      if (!references.TryGetValue(key, out var link))
      {
        link = (new(StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.Ordinal));
        references.Add(key, link);
      }
      return link;
    }
  }

  private void CheckCycle(string source, string? target, NarrativeEffect[]? effects, string? voice, string address)
  {
    if (target is null || (voice is null && effects?.Any(effect => effect is { Kind: "adjust", Value: not 0 }) != true))
    {
      return;
    }
    var visited = new HashSet<string>(StringComparer.Ordinal);
    var pending = new Stack<string>();
    pending.Push(target);
    while (pending.TryPop(out var id))
    {
      if (id == source)
      {
        throw Invalid(address, "repeatable state mutation on a graph cycle");
      }
      if (visited.Add(id))
      {
        foreach (var choice in Node(id)!.Choices)
        {
          if (choice.Next is { } next)
          {
            pending.Push(next);
          }
          if (choice.Attempt is { } attempt)
          {
            pending.Push(attempt.OnFumble);
          }
        }
      }
    }
  }
}
