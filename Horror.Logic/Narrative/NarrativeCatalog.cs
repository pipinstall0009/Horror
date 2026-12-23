namespace Horror.Logic.Narrative;

using System.Text.Json;
using System.Text.Json.Serialization;

public sealed record NarrativeContent(int Version, NarrativeEntry[] Entries, NarrativeNode[] Nodes, NarrativePage[] Pages,
  NarrativeProfile[]? Profiles = null, NarrativeVoice[]? Voices = null, NarrativeEnding[]? Endings = null,
  NarrativeLexeme[]? Lexicon = null);
public sealed record NarrativeEntry(string Id, string Start, string Prompt, NarrativeCondition[]? When = null,
  string Lane = "dialogue", NarrativeStart[]? Starts = null, string? PromptKey = null,
  NarrativeStorylet[]? Storylets = null, bool OnceOnly = true, string[]? Tags = null);
public sealed record NarrativeStorylet(string Id, string Node, NarrativeCondition[] When, int Salience = 0,
  int Cooldown = 0, bool OnceOnly = false);
public sealed record NarrativeStart(string Node, NarrativeCondition[] When);
public sealed record NarrativeNode(string Id, string Speaker, string Text, NarrativeChoice[] Choices, int RevealMs = 0, bool PickProfile = false, NarrativeReaction[]? Reactions = null, NarrativeDeadline? Deadline = null, string? TextKey = null, string? Delivery = null);
public sealed record NarrativeChoice(string Id, string Text, string? Next = null, NarrativeCondition[]? When = null,
  NarrativeEffect[]? Effects = null, NarrativeAttempt? Attempt = null, string? Voice = null, bool Postpone = false, string? TextKey = null);
public sealed record NarrativeAttempt(string Resource, int Minimum, string OnFumble, string Performed,
  string Interrupted, NarrativeEffect[]? Effects = null, NarrativeRisk? Risk = null,
  string? PerformedKey = null, string? InterruptedKey = null);
public sealed record NarrativeRisk(int BasePercent, string Stress, int StressWeight, string Skill, int SkillWeight);
public sealed record NarrativeProfile(string Id, string Name, string Description, Dictionary<string, int>? Meters = null,
  Dictionary<string, int>? VoiceBias = null, string? NameKey = null, string? DescriptionKey = null,
  bool Selectable = false, string? Quote = null, string? Icon = null);
public sealed record NarrativeVoice(string Id, string Name, string? NameKey = null);
public sealed record NarrativeEnding(string Id, string Title, string Text, int Priority,
  NarrativeCondition[]? When = null, string? Letter = null, string? TitleKey = null, string? TextKey = null, string? LetterKey = null);
public sealed record NarrativeLexeme(string Id, string Replacement);
public sealed record NarrativeReaction(string Text, NarrativeCondition[]? When = null, string? TextKey = null);
public sealed record NarrativeDeadline(int Milliseconds, string Choice);
public sealed record NarrativePage(string Id, string Title, string Text,
  string? Mood = null, NarrativePageVariant[]? Variants = null, string? TitleKey = null, string? TextKey = null, string? MoodKey = null);
public sealed record NarrativePageVariant(string Id, string Text, string? Mood = null, NarrativeCondition[]? When = null, string? TextKey = null, string? MoodKey = null);
public sealed record NarrativeCondition(string Kind, string? Id = null, string? Actor = null, int Value = 0,
  NarrativeCondition[]? Conditions = null);
public sealed record NarrativeEffect(string Kind, string Id, string? Actor = null, int Value = 0,
  NarrativeEffect[]? Then = null, string? Key = null, NarrativeEcho? Echo = null);
public sealed record NarrativeEcho(string At, string? TextKey = null, string? Journal = null);
public sealed record NarrativeDecision(string Entry, string Node, string Choice, string Intent, string? Performed,
  bool Fumbled, string? Lane = null, string? Voice = null, string? PerformedKey = null);
public sealed record NarrativeOption(string Id, string Text);
public sealed record NarrativeView(long Revision, string Entry, string Speaker, string Text, int RevealMs,
  IReadOnlyList<NarrativeOption> Options, string? InterruptedLine = null, string? BodyReaction = null, int? DeadlineMs = null, NarrativeLine? Line = null, IReadOnlyList<string>? Echoes = null, string? TextKey = null);
public readonly record struct NarrativeChanged(long Revision);
public readonly record struct NarrativeChoiceResolved(NarrativeDecision Decision);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
  UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, AllowDuplicateProperties = false)]
[JsonSerializable(typeof(NarrativeContent))]
[JsonSerializable(typeof(NarrativeLineTable))]
[JsonSerializable(typeof(NarrativeVariables))]
internal sealed partial class NarrativeContentJson : JsonSerializerContext;

public sealed partial class NarrativeCatalog
{
  private readonly Content.ContentIndex<NarrativeEntry> _entries;
  private readonly Content.ContentIndex<NarrativeNode> _nodes;
  private const string PROFILE_PREFIX = "@profile.";
  private readonly Content.ContentIndex<NarrativePage> _pages;
  private readonly Content.ContentIndex<NarrativeProfile> _profiles;
  private readonly Content.ContentIndex<NarrativeVoice> _voices;
  private readonly Content.ContentIndex<NarrativeEnding> _endings;
  private readonly NarrativeEntry[] _entryOrder;
  private readonly NarrativeProfile[] _profileOrder;
  private readonly NarrativeEnding[] _endingOrder;
  private readonly Dictionary<string, HashSet<string>> _reachable = new(StringComparer.Ordinal);

  public NarrativeLanguage Language { get; }

  public static NarrativeCatalog Load(Stream stream, string source) => Load([(source, stream)]);

  public static NarrativeCatalog Load(IEnumerable<(string Name, Stream Data)> sources, string locale = "ru")
  {
    ArgumentNullException.ThrowIfNull(sources);
    var input = sources.ToArray();
    var lines = new NarrativeLines(input.Where(source => source.Name.EndsWith(".lines.json", StringComparison.Ordinal)), locale);
    var schemaSources = input.Where(source => source.Name.EndsWith(".schema.json", StringComparison.Ordinal)).ToArray();
    if (schemaSources.Length > 1)
    {
      throw Invalid("Narrative schema", "expected a single variable registry");
    }
    var schema = schemaSources.Length == 0 ? null
      : ReadAuxiliary(schemaSources[0], NarrativeContentJson.Default.NarrativeVariables);
    var packs = input.Where(source => !source.Name.EndsWith(".lines.json", StringComparison.Ordinal)
      && !source.Name.EndsWith(".schema.json", StringComparison.Ordinal))
      .Select(source => (source.Name, Content: Read(source.Data, source.Name))).ToArray();
    if (packs.Length == 0)
    {
      throw Invalid("Narrative content", "no content packs");
    }
    return new NarrativeCatalog(packs, lines, schema);
  }

  private static NarrativeContent Read(Stream stream, string source)
  {
    ArgumentNullException.ThrowIfNull(stream);
    try
    {
      if (JsonSerializer.Deserialize(stream, NarrativeContentJson.Default.NarrativeContent)
        is { Version: 1, Entries: not null, Nodes: not null, Pages: not null } content)
      {
        return content;
      }
      throw Invalid(source, "expected version 1 and entries, nodes and pages");
    }
    catch (JsonException exception)
    {
      throw new InvalidDataException($"{source}:{exception.Path}: {exception.Message}", exception);
    }
  }

  private NarrativeCatalog((string Name, NarrativeContent Content)[] packs, NarrativeLines lines, NarrativeVariables? schema)
  {
    Lines = lines;
    _variables = schema;
    for (var index = 0; index < packs.Length; index++)
    {
      var (name, content) = packs[index];
      try
      {
        packs[index] = (name, Localize(content));
      }
      catch (InvalidDataException exception)
      {
        throw new InvalidDataException($"{name}: {exception.Message}", exception);
      }
    }
    _entries = Index(packs, pack => pack.Entries, x => x.Id, "entries");
    _nodes = Index(packs, pack => pack.Nodes, x => x.Id, "nodes");
    _pages = Index(packs, pack => pack.Pages, x => x.Id, "pages");
    _profiles = Index(packs, pack => pack.Profiles ?? [], x => x.Id, "profiles");
    _voices = Index(packs, pack => pack.Voices ?? [], x => x.Id, "voices");
    _endings = Index(packs, pack => pack.Endings ?? [], x => x.Id, "endings");
    _entryOrder = packs.SelectMany(pack => pack.Content.Entries).ToArray();
    _profileOrder = packs.SelectMany(pack => pack.Content.Profiles ?? []).ToArray();
    _endingOrder = packs.SelectMany(pack => pack.Content.Endings ?? [])
      .OrderByDescending(ending => ending.Priority).ThenBy(ending => ending.Id, StringComparer.Ordinal).ToArray();
    var lexemes = packs.SelectMany(pack => pack.Content.Lexicon ?? []);
    Language = new NarrativeLanguage(lexemes);
    if (_endingOrder.Length > 0 && _endingOrder[^1].When is { Length: > 0 })
    {
      throw Invalid("endings", "the lowest-priority ending must be unconditional");
    }

    ValidateRegistry();
    foreach (var (source, content) in packs)
    {
      foreach (var profile in content.Profiles ?? [])
      {
        var field = $"{source}.profiles[{profile.Id}]";
        CheckText(profile.Name, field + ".name");
        CheckText(profile.Description, field + ".description");
        if (profile.Meters?.Any(meter => string.IsNullOrWhiteSpace(meter.Key) || meter.Value is < 0 or > 100) == true)
        {
          throw Invalid(field + ".meters", "initial values must be between 0 and 100");
        }
        foreach (var meter in profile.Meters?.Keys ?? Enumerable.Empty<string>())
        {
          RequireMeter(meter, field + ".meters");
        }
        if (profile.VoiceBias?.Any(bias => Voice(bias.Key) is null || bias.Value is < 0 or > 100) == true)
        {
          throw Invalid(field + ".voiceBias", "expected a registered voice and weight between 0 and 100");
        }
      }
      foreach (var voice in content.Voices ?? [])
      {
        CheckText(voice.Name, $"{source}.voices[{voice.Id}].name");
      }
      foreach (var ending in content.Endings ?? [])
      {
        CheckText(ending.Title, $"{source}.endings[{ending.Id}].title");
        CheckText(ending.Text, $"{source}.endings[{ending.Id}].text");
        ValidateConditions(ending.When, $"{source}.endings[{ending.Id}]");
      }
      foreach (var page in content.Pages)
      {
        CheckText(page.Title, $"{source}.pages[{page.Id}].title");
        CheckText(page.Text, $"{source}.pages[{page.Id}].text");
        var field = $"{source}.pages[{page.Id}].variants";
        _ = new Content.ContentIndex<NarrativePageVariant>(field, page.Variants ?? [], variant => variant.Id);
        foreach (var variant in page.Variants ?? [])
        {
          CheckText(variant.Text, $"{field}[{variant.Id}].text");
          ValidateConditions(variant.When, $"{field}[{variant.Id}]");
        }
      }

      foreach (var entry in content.Entries)
      {
        var field = $"{source}.entries[{entry.Id}]";
        CheckText(entry.Prompt, field + ".prompt");
        RequireNode(entry.Start, field + ".start");
        ValidateConditions(entry.When, field);
        foreach (var start in entry.Starts ?? [])
        {
          if (start is not { When: { Length: > 0 } })
          {
            throw Invalid(field + ".starts", "an alternate start requires conditions");
          }
          RequireNode(start.Node, field + ".starts.node");
          ValidateConditions(start.When, field + ".starts");
        }
        ValidateStorylets(entry, field);
        if (entry.Lane is not ("dialogue" or "action" or "reflection" or "automatic"))
        {
          throw Invalid(field + ".lane", "unknown decision lane");
        }
      }

      foreach (var node in content.Nodes)
      {
        ValidateNode(node, source);
      }
    }
    foreach (var entry in packs.SelectMany(pack => pack.Content.Entries))
    {
      var reachable = CollectReachableNodes(entry);
      foreach (var id in reachable)
      {
        if (Node(id)!.PickProfile && (id != entry.Start || !entry.OnceOnly
          || entry.Starts is { Length: > 0 } || entry.Storylets is { Length: > 0 }
          || reachable.Any(node => Node(node)!.Choices.Any(choice => choice.Next == id || choice.Attempt?.OnFumble == id))))
        {
          throw Invalid($"entries[{entry.Id}]", "a profile picker must be an isolated start in a one-time entry");
        }
      }
      ValidateExitPaths(entry, reachable);
      _reachable.Add(entry.Id, reachable);
    }
    Audit = BuildAudit(packs);
    if (_variables is not null && Audit.UnreachableNodes.Count > 0)
    {
      throw Invalid("Narrative graph", $"unreachable nodes: {string.Join(", ", Audit.UnreachableNodes)}");
    }
  }

  private static Content.ContentIndex<T> Index<T>((string Name, NarrativeContent Content)[] packs,
    Func<NarrativeContent, T[]> select, Func<T, string> key, string section) where T : class
  {
    var entries = new Dictionary<string, T>(StringComparer.Ordinal);
    foreach (var (source, pack) in packs)
    {
      var index = 0;
      foreach (var entry in select(pack))
      {
        var value = entry is null ? null : key(entry);
        if (entry is null || string.IsNullOrWhiteSpace(value) || value.Contains('/'))
        {
          throw Invalid($"{source}.{section}[{index}].id", "expected a non-empty ID without '/'");
        }
        if (!entries.TryAdd(value, entry))
        {
          throw Invalid($"{source}.{section}[{index}].id", $"duplicate ID '{value}'");
        }
        index++;
      }
    }
    return new Content.ContentIndex<T>(section, entries.Values, key);
  }

  internal IEnumerable<NarrativeEntry> Tagged(string tag)
    => _entryOrder.Where(entry => entry.Tags is { } tags && Array.IndexOf(tags, tag) >= 0);

  public NarrativeEntry? Entry(string id) => _entries.Find(new(id));
  public NarrativeNode? Node(string id) => _nodes.Find(new(id));
  public NarrativePage? Page(string id) => _pages.Find(new(id));
  public NarrativeProfile? Profile(string id) => _profiles.Find(new(id));
  public IReadOnlyList<NarrativeProfile> Profiles => Array.AsReadOnly(_profileOrder);
  public NarrativeVoice? Voice(string id) => _voices.Find(new(id));
  public NarrativeEnding? Ending(string id) => _endings.Find(new(id));

  internal bool OwnsNode(string entry, string node)
    => _reachable.TryGetValue(entry, out var nodes) && nodes.Contains(node);

  internal IEnumerable<NarrativeEnding> OrderedEndings => _endingOrder;

  internal IEnumerable<NarrativeChoice> Choices(NarrativeNode node, bool hasProfile)
  {
    if (node.PickProfile && !hasProfile)
    {
      foreach (var profile in _profileOrder)
      {
        yield return new(PROFILE_PREFIX + profile.Id, $"{profile.Name} — {profile.Description}",
          Effects: [new("profile", profile.Id)]);
      }
    }

    foreach (var choice in node.Choices)
    {
      yield return choice;
    }
  }

  private HashSet<string> CollectReachableNodes(NarrativeEntry entry)
  {
    var visited = new HashSet<string>(StringComparer.Ordinal);
    var pending = new Stack<string>();
    pending.Push(entry.Start);
    foreach (var start in entry.Starts ?? [])
    {
      pending.Push(start.Node);
    }
    foreach (var storylet in entry.Storylets ?? [])
    {
      pending.Push(storylet.Node);
    }
    while (pending.TryPop(out var id))
    {
      if (!visited.Add(id))
      {
        continue;
      }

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
    return visited;
  }

  private void ValidateExitPaths(NarrativeEntry entry, HashSet<string> reachable)
  {
    var reverse = new Dictionary<string, List<string>>(StringComparer.Ordinal);
    var exits = new Queue<string>();
    foreach (var id in reachable)
    {
      var node = Node(id)!;
      if (node.PickProfile)
      {
        exits.Enqueue(id);
      }

      foreach (var choice in node.Choices)
      {
        if (choice.Postpone || choice.When is { Length: > 0 })
        {
          continue;
        }

        if (choice.Next is { } next)
        {
          link(next, id);
        }
        else
        {
          exits.Enqueue(id);
        }

        if (choice.Attempt is { } attempt)
        {
          link(attempt.OnFumble, id);
        }
      }
    }

    var unverified = new HashSet<string>(reachable, StringComparer.Ordinal);
    while (exits.TryDequeue(out var id))
    {
      if (unverified.Remove(id) && reverse.TryGetValue(id, out var from))
      {
        foreach (var previous in from)
        {
          exits.Enqueue(previous);
        }
      }
    }

    if (unverified.Count > 0)
    {
      throw Invalid($"entries[{entry.Id}]", $"no unconditional path to an exit from: {string.Join(", ", unverified.Order(StringComparer.Ordinal))}");
    }
    return;

    void link(string target, string source)
    {
      if (!reverse.TryGetValue(target, out var sources))
      {
        sources = [];
        reverse.Add(target, sources);
      }
      sources.Add(source);
    }
  }

  private void ValidateNode(NarrativeNode node, string source)
  {
    var field = $"{source}.nodes[{node.Id}]";
    CheckText(node.Speaker, field + ".speaker");
    CheckText(node.Text, field + ".text");
    if (node.Delivery is not null && (node.Delivery is not ("whisper" or "interrupted") || node.TextKey is null))
    {
      throw Invalid(field + ".delivery", "expected whisper or interrupted with a text key");
    }
    if (node.RevealMs is < 0 or > 4000 || node.Choices is not { Length: > 0 }
      || (node.PickProfile && _profileOrder.Length == 0))
    {
      throw Invalid(field, "expected choices, a delay between 0 and 4000 ms and profiles for a profile picker");
    }

    foreach (var reaction in node.Reactions ?? [])
    {
      if (reaction is null)
      {
        throw Invalid(field + ".reactions", "missing reaction");
      }
      CheckText(reaction.Text, field + ".reactions.text");
      ValidateConditions(reaction.When, field + ".reactions");
    }

    _ = new Content.ContentIndex<NarrativeChoice>(field + ".choices", node.Choices, choice => choice.Id);
    if (node.Deadline is { } deadline)
    {
      var fallback = Array.Find(node.Choices, choice => choice.Id == deadline.Choice);
      if (deadline.Milliseconds is < 500 or > 60000 || fallback is null || fallback.Postpone
        || fallback.Attempt is not null || fallback.When is { Length: > 0 })
      {
        throw Invalid(field + ".deadline", "expected 500–60000 ms and an unconditional timeout choice");
      }
    }

    var hasAvailableChoice = false;
    foreach (var choice in node.Choices)
    {
      var address = $"{field}.choices[{choice.Id}]";
      if (choice.Id.Contains('/') || choice.Id.StartsWith(PROFILE_PREFIX, StringComparison.Ordinal))
      {
        throw Invalid(address + ".id", "expected an ID without '/'");
      }
      CheckText(choice.Text, address + ".text");
      if (choice.Postpone && (choice.Next is not null || choice.Attempt is not null
        || choice.Voice is not null || choice.Effects is { Length: > 0 }))
      {
        throw Invalid(address + ".postpone", "postponing cannot also resolve a choice");
      }
      if (choice.Voice is { } voice && Voice(voice) is null)
      {
        throw Invalid(address + ".voice", $"unknown voice '{voice}'");
      }
      if (choice.Next is { } next)
      {
        RequireNode(next, address + ".next");
      }

      ValidateConditions(choice.When, address);
      ValidateEffects(choice.Effects, address);
      if (choice.Attempt is { } attempt)
      {
        CheckText(attempt.Resource, address + ".attempt.resource");
        RequireMeter(attempt.Resource, address + ".attempt.resource");
        CheckText(attempt.Performed, address + ".attempt.performed");
        CheckText(attempt.Interrupted, address + ".attempt.interrupted");
        RequireNode(attempt.OnFumble, address + ".attempt.onFumble");
        ValidateEffects(attempt.Effects, address + ".attempt");
        if (attempt.Risk is { } risk && (risk.BasePercent is < 0 or > 100 || risk.StressWeight is < 0 or > 100
          || risk.SkillWeight is < 0 or > 100 || string.IsNullOrWhiteSpace(risk.Stress) || string.IsNullOrWhiteSpace(risk.Skill)))
        {
          throw Invalid(address + ".attempt.risk", "expected resource IDs and percentages between 0 and 100");
        }
        if (attempt.Risk is { } validRisk)
        {
          RequireMeter(validRisk.Stress, address + ".attempt.risk.stress");
          RequireMeter(validRisk.Skill, address + ".attempt.risk.skill");
        }
        if (attempt.Minimum is < 1 or > 100)
        {
          throw Invalid(address + ".attempt.minimum", "expected 1–100");
        }
      }

      hasAvailableChoice |= choice.When is not { Length: > 0 } && !choice.Postpone && node.Deadline?.Choice != choice.Id;
    }

    if (!hasAvailableChoice && !node.PickProfile)
    {
      throw Invalid(field, "at least one choice must always be available");
    }
  }

  private void ValidateConditions(NarrativeCondition[]? conditions, string address, int depth = 0)
  {
    if (depth > 8)
    {
      throw Invalid(address + ".when", "conditions can nest up to eight levels");
    }

    foreach (var condition in conditions ?? [])
    {
      if (condition is { Kind: "all" or "any" or "not" })
      {
        if (condition.Id is not null || condition.Actor is not null || condition.Value != 0
          || condition.Conditions is not { Length: > 0 }
          || (condition.Kind == "not" && condition.Conditions.Length != 1))
        {
          throw Invalid(address + ".when", $"invalid '{condition.Kind}' condition group");
        }
        ValidateConditions(condition.Conditions, address, depth + 1);
        continue;
      }

      if (condition is null || string.IsNullOrWhiteSpace(condition.Id)
        || condition.Conditions is not null
        || condition.Kind is not ("knows" or "meter" or "profile" or "belief" or "completed")
        || (condition.Kind == "knows" && string.IsNullOrWhiteSpace(condition.Actor))
        || (condition.Kind == "meter" && condition.Value is < 0 or > 100)
        || (condition.Kind == "profile" && Profile(condition.Id) is null)
        || (condition.Kind == "completed" && Entry(condition.Id) is null)
        || (condition.Kind == "belief" && (Voice(condition.Id) is null || condition.Value < 1)))
      {
        throw Invalid(address + ".when", "invalid condition");
      }
      if (condition.Kind == "knows")
      {
        RequireFact(condition.Actor!, condition.Id, address);
      }
      if (condition.Kind == "meter")
      {
        RequireMeter(condition.Id, address);
      }
    }
  }

  internal void ValidateEffects(NarrativeEffect[]? effects, string address, int depth = 0)
  {
    if (depth > 8)
    {
      throw Invalid(address, "scheduled effects can nest up to eight levels");
    }

    var keys = new HashSet<string>(StringComparer.Ordinal);
    foreach (var effect in effects ?? [])
    {
      if (effect is null || string.IsNullOrWhiteSpace(effect.Id))
      {
        throw Invalid(address + ".effects", "missing effect identifier");
      }

      if (effect.Key is { } key && (key.Length == 0 || !key.All(character => char.IsAsciiLetterOrDigit(character)
        || character is '.' or '_' or '-') || !keys.Add(key)))
      {
        throw Invalid(address + ".effects.key", $"invalid or duplicate key '{key}'");
      }

      var valid = effect.Kind switch
      {
        "learn" => !string.IsNullOrWhiteSpace(effect.Actor),
        "adjust" => effect.Value is >= -100 and <= 100,
        "journal" => Page(effect.Id) is not null,
        "profile" => Profile(effect.Id) is not null,
        "ending" => effect.Id == "resolve" && _endingOrder.Length > 0,
        "schedule" => Entry(effect.Id) is not null && effect.Then is { Length: > 0 },
        _ => false
      };

      if (!valid)
      {
        throw Invalid(address + ".effects", $"invalid {effect.Kind} effect targeting '{effect.Id}'");
      }

      if (effect.Kind == "learn")
      {
        RequireFact(effect.Actor!, effect.Id, address);
      }
      if (effect.Kind == "adjust")
      {
        RequireMeter(effect.Id, address);
      }
      if (effect.Kind == "schedule")
      {
        if (effect.Echo is { } echo)
        {
          ValidateEcho(echo, effect.Id, address);
        }
        ValidateEffects(effect.Then, address + ".then", depth + 1);
      }
      else if (effect.Then is not null || effect.Echo is not null)
      {
        throw Invalid(address + ".effects", "only schedule may contain then or echo");
      }
    }
  }

  private void RequireNode(string id, string field)
  {
    CheckText(id, field);
    _nodes.Require(new(id), field);
  }

  private static void CheckText(string? value, string field)
  {
    if (string.IsNullOrWhiteSpace(value))
    {
      throw Invalid(field, "expected a non-empty string");
    }
  }

  private static InvalidDataException Invalid(string field, string reason) => new($"{field}: {reason}");
}
