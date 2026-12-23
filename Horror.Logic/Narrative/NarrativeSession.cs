namespace Horror.Logic.Narrative;

using System.Text.Json;
using System.Text.Json.Serialization;

internal sealed record NarrativeCursor(string Node, double? RemainingMilliseconds);
public sealed record NarrativeQueuedEffect(string Id, string Entry, NarrativeEcho? Echo, bool EchoPlayed);
public sealed record NarrativeEndingCandidate(string Id, int Priority, bool Eligible);
public sealed record NarrativeDebugState(string? Profile, string? Entry, string? Node, uint Seed,
  IReadOnlyList<string> Facts, IReadOnlyDictionary<string, int> Meters, IReadOnlyList<NarrativeQueuedEffect> Queue,
  IReadOnlyList<NarrativeEndingCandidate> Endings);

internal sealed record KnownFact(string Actor, string Id);
internal sealed record PendingEffect(string Id, string Entry, NarrativeEffect[] Effects, NarrativeEcho? Echo = null, bool EchoPlayed = false);
internal sealed record NarrativeSave
{
  public int Version { get; init; } = 1;
  public string? ActiveEntry { get; set; }
  public string? ActiveNode { get; set; }
  public double? RemainingMilliseconds { get; set; }
  public string? Profile { get; set; }
  public string? Ending { get; set; }
  public uint RiskState { get; set; } = 1;
  public List<string> Completed { get; init; } = [];
  public Dictionary<string, NarrativeCursor> Suspended { get; init; } = new(StringComparer.Ordinal);
  public List<KnownFact> Knowledge { get; init; } = [];
  public Dictionary<string, int> Meters { get; init; } = new(StringComparer.Ordinal);
  public List<string> Pages { get; init; } = [];
  public Dictionary<string, string> PageVariants { get; init; } = new(StringComparer.Ordinal);
  public List<PendingEffect> Pending { get; init; } = [];
  public List<string> Fired { get; init; } = [];
  public long EntrySequence { get; set; }
  public Dictionary<string, long> Storylets { get; set; } = new(StringComparer.Ordinal);
  public List<string> ActiveEchoes { get; set; } = [];
  public List<NarrativeDecision> Decisions { get; init; } = [];
}

[JsonSerializable(typeof(NarrativeSave))]
internal sealed partial class NarrativeStateJson : JsonSerializerContext;

public sealed class NarrativeSession(NarrativeCatalog catalog, Events.IEventBus events, Func<uint>? runSeed = null)
  : Save.ISaveChunkProvider
{
  private NarrativeSave _state = FreshState(runSeed);
  private NarrativeCatalog _catalog = catalog;
  private string? _nextProfile;
  public IReadOnlyList<NarrativeProfile> Profiles => _catalog.Profiles;
  public IReadOnlyList<NarrativeProfile> MenuProfiles => _catalog.Profiles.Where(profile => profile.Selectable).ToArray();

  public bool SetNextProfile(string id)
  {
    if (_catalog.Profile(id) is null)
    {
      return false;
    }
    _nextProfile = id;
    return true;
  }

  public void SetDefaultNextProfile() => _nextProfile ??= _catalog.Profile("quiet")?.Id ?? (Profiles.Count > 0 ? Profiles[0].Id : null);

  public string ChunkId => "narrative";
  public int Order => 65;
  public long Revision { get; private set; }
  public double? RemainingMilliseconds => _state.RemainingMilliseconds;

  public bool Knows(string actor, string id) => _state.Knowledge.Contains(new(actor, id));
  public int Meter(string id) => _state.Meters.GetValueOrDefault(id);
  public int Beliefs(string voice)
  {
    var count = 0;
    foreach (var decision in _state.Decisions)
    {
      if (decision.Voice == voice)
      {
        count++;
      }
    }
    return count;
  }
  public NarrativeProfile? Profile => _state.Profile is { } id ? _catalog.Profile(id) : null;
  public NarrativeEnding? Ending => _state.Ending is { } id ? _catalog.Ending(id) : null;
  public NarrativeEnding? PreviewEnding() => _catalog.OrderedEndings.FirstOrDefault(ending => Matches(ending.When));
  public IReadOnlyList<NarrativeDecision> Decisions => _state.Decisions.AsReadOnly();
  public int CompletedCount => _state.Completed.Count;
  public int PageCount => _state.Pages.Count;
  public bool Completed(string entry) => _state.Completed.Contains(entry);

  // Rebuild from the same decisions as saves and replays. Suspended scenes stay private.
  public IEnumerable<NarrativePage> Recollections(bool softened)
  {
    var decisions = _state.Decisions.ToLookup(decision => decision.Entry, StringComparer.Ordinal);
    foreach (var entry in _state.Completed)
    {
      var lines = new List<string>();
      foreach (var decision in decisions[entry])
      {
        if (_catalog.Node(decision.Node) is not { } node)
        {
          continue;
        }
        var speaker = node.TextKey is { } key ? _catalog.Line(key).Speaker ?? node.Speaker : node.Speaker;
        lines.Add($"{speaker}  ·  {Present(node.Text, node.TextKey, softened, node.Delivery)}");
        if (decision.Performed is { Length: > 0 } performed)
        {
          lines.Add($"Я  ·  {(softened ? Language.Soften(performed) : performed)}");
        }
      }
      if (lines.Count > 0 && Prompt(entry) is { Length: > 0 } title)
      {
        yield return new(entry, char.ToUpperInvariant(title[0]) + title[1..], string.Join("\n\n", lines));
      }
    }
  }
  public IEnumerable<NarrativePage> Pages
    => _state.Pages.Select(ProjectPage).OfType<NarrativePage>();

  private NarrativePage? ProjectPage(string id)
  {
    var page = _catalog.Page(id);
    return page is { Variants: { } variants } && _state.PageVariants.TryGetValue(id, out var selected)
      && Array.Find(variants, variant => variant.Id == selected) is { } variant
      ? page with { Text = variant.Text, Mood = variant.Mood ?? page.Mood }
      : page;
  }

  public NarrativeLanguage Language => _catalog.Language;
  public NarrativeEntry? NotebookPrompt => _catalog.Tagged("notebook").FirstOrDefault(entry => CanEnter(entry.Id));

  public string? Prompt(string id) => _catalog.Entry(id)?.Prompt;
  public NarrativeView? View => GetView();
  public NarrativeView? GetView(bool softened = false)
  {
    if (_state.ActiveEntry is not { } entry || _state.ActiveNode is not { } nodeId
      || _catalog.Node(nodeId) is not { } node)
    {
      return null;
    }

    var options = _catalog.Choices(node, _state.Profile is not null)
      .Where(choice => node.Deadline?.Choice != choice.Id && Matches(choice.When))
      .OrderByDescending(choice => choice.Voice is { } voice ? VoiceWeight(voice) : -1)
      .Select(choice => new NarrativeOption(choice.Id,
        choice.Voice is { } voice
          ? $"{_catalog.Voice(voice)!.Name} — {Present(choice.Text, choice.TextKey, softened)}"
          : Present(choice.Text, choice.TextKey, softened))).ToArray();
    var last = _state.Decisions.FindLast(decision => decision.Entry == entry);
    var interrupted = last is { Fumbled: true, Performed: { } performed }
      ? Present(performed, last.PerformedKey, softened, "interrupted") : null;
    var reaction = Array.Find(node.Reactions ?? [], candidate => Matches(candidate.When));
    var line = node.TextKey is { } key ? _catalog.Line(key) : null;
    var echoes = _state.ActiveEchoes.Count == 0 ? null
      : _state.ActiveEchoes.Select(key => Present(_catalog.Line(key).Text, key, softened)).ToArray();
    return new(Revision, entry, line?.Speaker ?? node.Speaker, Present(node.Text, node.TextKey, softened, node.Delivery), node.RevealMs,
      options, interrupted, reaction is null ? null : Present(reaction.Text, reaction.TextKey, softened),
      node.Deadline?.Milliseconds, line, echoes, node.TextKey);
  }

  private string Present(string text, string? key, bool softened, string? delivery = null)
  {
    if (key is null)
    {
      return softened ? Language.Soften(text) : text;
    }
    var line = _catalog.Line(key);
    var variant = delivery switch
    {
      "whisper" => line.Whisper,
      "interrupted" => line.Interrupted,
      _ => null
    };
    return softened ? (variant is null ? line.Softened : null) ?? Language.Soften(variant ?? line.Text)
      : variant ?? line.Text;
  }

  public bool CanEnter(string id)
    => _catalog.Entry(id) is { } entry && (!entry.OnceOnly || !_state.Completed.Contains(id))
      && (_state.Profile is null || _catalog.Node(entry.Start)?.PickProfile != true)
      && (_state.ActiveEntry is null ? Matches(entry.When) : _state.ActiveEntry == id);

  public bool Enter(string id)
  {
    if (!CanEnter(id))
    {
      return false;
    }

    if (_state.ActiveEntry is null)
    {
      _state.ActiveEntry = id;
      _state.Suspended.Remove(id, out var cursor);
      var entry = _catalog.Entry(id)!;
      ProcessPending(entry);
      if (cursor is not null)
      {
        SetNode(cursor.Node, cursor.RemainingMilliseconds);
      }
      else
      {
        _state.EntrySequence++;
        SetNode(SelectStart(entry));
      }
      Notify();
    }

    return true;
  }

  private string SelectStart(NarrativeEntry entry)
  {
    NarrativeStorylet? best = null;
    var bestSpecificity = -1;
    foreach (var candidate in entry.Storylets ?? [])
    {
      var key = $"{entry.Id}/{candidate.Id}";
      if ((_state.Storylets.TryGetValue(key, out var last)
        && (candidate.OnceOnly || _state.EntrySequence - last <= candidate.Cooldown))
        || !Matches(candidate.When))
      {
        continue;
      }

      var specificity = CountSpecificity(candidate.When);
      if (best is null || candidate.Salience > best.Salience
        || (candidate.Salience == best.Salience && (specificity > bestSpecificity
          || (specificity == bestSpecificity && string.CompareOrdinal(candidate.Id, best.Id) < 0))))
      {
        best = candidate;
        bestSpecificity = specificity;
      }
    }

    if (best is null)
    {
      return Array.Find(entry.Starts ?? [], start => Matches(start.When))?.Node ?? entry.Start;
    }

    _state.Storylets[$"{entry.Id}/{best.Id}"] = _state.EntrySequence;
    return best.Node;
  }

  private int CountSpecificity(NarrativeCondition[] conditions)
  {
    var matches = new HashSet<(string Kind, string? Actor, string? Id)>();
    addMatches(conditions);
    return matches.Count;

    void addMatches(NarrativeCondition[] group)
    {
      foreach (var condition in group)
      {
        if (!MatchesCondition(condition))
        {
          continue;
        }
        switch (condition.Kind)
        {
          case "all":
          case "any":
            addMatches(condition.Conditions!);
            break;
          case "not":
            var negated = condition.Conditions![0];
            if (negated.Conditions is null)
            {
              matches.Add(("not:" + negated.Kind, negated.Actor, negated.Id));
            }
            break;
          default:
            matches.Add((condition.Kind, condition.Actor, condition.Id));
            break;
        }
      }
    }
  }

  private void ProcessPending(NarrativeEntry entry)
  {
    for (var index = 0; index < _state.Pending.Count;)
    {
      var pending = _state.Pending[index];
      if (pending.Entry == entry.Id)
      {
        _state.Pending.RemoveAt(index);
        _state.Fired.Add(pending.Id);
        Apply(pending.Effects, pending.Id);
        continue;
      }

      if (!pending.EchoPlayed && pending.Echo is { } echo
        && (echo.At == entry.Id || (echo.At.StartsWith("tag:", StringComparison.Ordinal)
          && entry.Tags?.Contains(echo.At[4..], StringComparer.Ordinal) == true)))
      {
        _state.Pending[index] = pending with { EchoPlayed = true };
        if (echo.Journal is { } page)
        {
          UnlockPage(page);
        }
        if (echo.TextKey is { } line)
        {
          _state.ActiveEchoes.Add(line);
        }
      }
      index++;
    }
  }

  public bool Suspend()
  {
    if (_state.ActiveEntry is not { } entry || _state.ActiveNode is not { } node)
    {
      return false;
    }

    _state.Suspended.Add(entry, new(node, _state.RemainingMilliseconds));
    _state.ActiveEchoes.Clear();
    _state.ActiveEntry = null;
    SetNode(null);
    Notify();
    return true;
  }

  public bool Choose(long revision, string id)
  {
    if (revision != Revision || _state.ActiveEntry is not { } entry
      || _state.ActiveNode is not { } nodeId || _catalog.Node(nodeId) is not { } node
      || node.Deadline?.Choice == id
      || _catalog.Choices(node, _state.Profile is not null).FirstOrDefault(choice => choice.Id == id && Matches(choice.When)) is not { } option)
    {
      return false;
    }

    if (option.Postpone)
    {
      return Suspend();
    }

    Resolve(entry, nodeId, option, _catalog.Entry(entry)!.Lane);
    return true;
  }

  public void AdvanceDeadline(double seconds)
  {
    if (!double.IsFinite(seconds) || seconds <= 0 || _state.RemainingMilliseconds is not { } remaining
      || _state.ActiveEntry is not { } entry || _state.ActiveNode is not { } node
      || _catalog.Node(node) is not { Deadline: { } deadline } definition)
    {
      return;
    }

    var timeElapsed = seconds * 1000;
    if (timeElapsed < remaining)
    {
      _state.RemainingMilliseconds = remaining - timeElapsed;
      return;
    }

    var fallback = Array.Find(definition.Choices, choice => choice.Id == deadline.Choice)!;
    Resolve(entry, node, fallback, "automatic");
  }

  private void Resolve(string entry, string nodeId, NarrativeChoice option, string lane)
  {
    var id = option.Id;
    var attempt = option.Attempt;
    var fumbled = attempt is not null && Fumbles(attempt);
    var next = fumbled ? attempt!.OnFumble : option.Next;
    var decision = new NarrativeDecision(entry, nodeId, id, option.Text,
      fumbled ? attempt!.Interrupted : attempt?.Performed ?? option.Text, fumbled, lane, option.Voice, fumbled ? attempt!.InterruptedKey : attempt?.PerformedKey ?? option.TextKey);
    _state.Decisions.Add(decision);
    Apply(fumbled ? attempt!.Effects : option.Effects, $"{entry}/{nodeId}/{id}");
    _state.ActiveEchoes.Clear();
    SetNode(next);
    if (next is null)
    {
      if (!_state.Completed.Contains(entry))
      {
        _state.Completed.Add(entry);
      }
      _state.ActiveEntry = null;
    }

    Notify();
    events.Publish(new NarrativeChoiceResolved(decision));
  }

  private void SetNode(string? node, double? resume = null)
  {
    _state.ActiveNode = node;
    _state.RemainingMilliseconds = resume ?? (node is null ? null : _catalog.Node(node)?.Deadline?.Milliseconds);
  }

  private bool Fumbles(NarrativeAttempt attempt)
  {
    if (Meter(attempt.Resource) < attempt.Minimum)
    {
      return true;
    }
    if (attempt.Risk is not { } risk)
    {
      return false;
    }

    var chance = Math.Clamp(risk.BasePercent + (Meter(risk.Stress) * risk.StressWeight / 100)
      - (Meter(risk.Skill) * risk.SkillWeight / 100), 0, 100);
    if (chance is 0 or 100)
    {
      return chance == 100;
    }

    // The narrative owns its own random sequence so visual effects and reloads cannot change a choice.
    var state = _state.RiskState;
    state ^= state << 13;
    state ^= state >> 17;
    state ^= state << 5;
    _state.RiskState = state;
    return (((ulong)state * 100) >> 32) < (uint)chance;
  }

  private int VoiceWeight(string voice)
    => (Profile?.VoiceBias?.GetValueOrDefault(voice) ?? 0) + (4 * Beliefs(voice));

  private bool Matches(NarrativeCondition[]? conditions)
  {
    foreach (var condition in conditions ?? [])
    {
      if (!MatchesCondition(condition))
      {
        return false;
      }
    }
    return true;
  }

  private bool MatchesAny(NarrativeCondition[] conditions)
  {
    foreach (var condition in conditions)
    {
      if (MatchesCondition(condition))
      {
        return true;
      }
    }
    return false;
  }

  private bool MatchesCondition(NarrativeCondition condition) => condition.Kind switch
  {
    "knows" => Knows(condition.Actor!, condition.Id!),
    "meter" => Meter(condition.Id!) >= condition.Value,
    "profile" => _state.Profile == condition.Id,
    "belief" => Beliefs(condition.Id!) >= condition.Value,
    "completed" => _state.Completed.Contains(condition.Id!),
    "all" => Matches(condition.Conditions),
    "any" => MatchesAny(condition.Conditions!),
    "not" => !MatchesCondition(condition.Conditions![0]),
    _ => false
  };

  private void Apply(NarrativeEffect[]? effects, string origin)
  {
    var index = 0;
    foreach (var effect in effects ?? [])
    {
      switch (effect.Kind)
      {
        case "learn":
          var fact = new KnownFact(effect.Actor!, effect.Id);
          if (!_state.Knowledge.Contains(fact))
          {
            _state.Knowledge.Add(fact);
          }
          break;
        case "adjust":
          _state.Meters[effect.Id] = Math.Clamp(Meter(effect.Id) + effect.Value, 0, 100);
          break;
        case "profile":
          ApplyProfile(effect.Id);
          break;
        case "ending":
          _state.Ending ??= PreviewEnding()?.Id;
          break;
        case "journal":
          UnlockPage(effect.Id);
          break;
        case "schedule":
          var id = effect.Key is { } key ? $"{origin}/key:{key}" : $"{origin}/{index}";
          if (_state.ActiveEntry != effect.Id && (!_state.Completed.Contains(effect.Id)
              || _catalog.Entry(effect.Id)?.OnceOnly == false)
            && !_state.Fired.Contains(id) && !_state.Pending.Exists(pending => pending.Id == id))
          {
            _state.Pending.Add(new(id, effect.Id, effect.Then!, effect.Echo));
          }
          break;
      }

      index++;
    }
  }

  private void UnlockPage(string id)
  {
    if (_state.Pages.Contains(id))
    {
      return;
    }

    _state.Pages.Add(id);
    if (_catalog.Page(id)?.Variants is { } variants
      && Array.Find(variants, variant => Matches(variant.When)) is { } match)
    {
      _state.PageVariants.Add(id, match.Id);
    }
  }

  private void ApplyProfile(string id)
  {
    if (_state.Profile is not null)
    {
      return;
    }

    var profile = _catalog.Profile(id)!;
    _state.Profile = profile.Id;
    if (profile.Meters is null)
    {
      return;
    }

    foreach (var (meter, start) in profile.Meters)
    {
      _state.Meters[meter] = Math.Clamp(Meter(meter) + start, 0, 100);
    }
  }

  public void Capture(Save.SaveDocument document)
    => document.Chunks[ChunkId] = JsonSerializer.SerializeToElement(_state, NarrativeStateJson.Default.NarrativeSave);

  public void Restore(Save.SaveDocument document)
  {
    if (!document.Chunks.TryGetValue(ChunkId, out var chunk))
    {
      _state = new();
      Notify();
      return;
    }

    var state = ReadState(chunk, _catalog);
    _state = state;
    SetNode(state.ActiveNode, state.RemainingMilliseconds);
    Notify();
  }

  private static NarrativeSave ReadState(JsonElement chunk, NarrativeCatalog content)
  {
    NarrativeSave? state;
    try
    {
      state = chunk.Deserialize(NarrativeStateJson.Default.NarrativeSave);
    }
    catch (JsonException exception)
    {
      throw new InvalidDataException($"Invalid narrative save chunk: {exception.Path}", exception);
    }
    if (state is not
      {
        Version: 1, Completed: not null, Knowledge: not null, Meters: not null,
        Pages: not null, PageVariants: not null, Pending: not null, Fired: not null, Decisions: not null, Suspended: not null, Storylets: not null, ActiveEchoes: not null
      }
      || (state.ActiveEntry is null) != (state.ActiveNode is null)
      || (state.ActiveEntry is { } entry && (!content.OwnsNode(entry, state.ActiveNode!)
        || state.Suspended.ContainsKey(entry) || (state.Completed.Contains(entry) && content.Entry(entry)?.OnceOnly != false)))
      || !ValidClock(content, state.ActiveNode, state.RemainingMilliseconds)
      || state.Suspended.Any(cursor => cursor.Value is null || !content.OwnsNode(cursor.Key, cursor.Value.Node)
        || (state.Completed.Contains(cursor.Key) && content.Entry(cursor.Key)?.OnceOnly != false) || !ValidClock(content, cursor.Value.Node, cursor.Value.RemainingMilliseconds))
      || (state.Profile is { } profile && content.Profile(profile) is null)
      || (state.Ending is { } ending && content.Ending(ending) is null)
      || state.Decisions.Any(decision => decision is null)
      || state.Knowledge.Any(fact => fact is null || string.IsNullOrWhiteSpace(fact.Actor) || string.IsNullOrWhiteSpace(fact.Id))
      || state.Completed.Any(id => string.IsNullOrWhiteSpace(id) || content.Entry(id) is null)
      || state.Pages.Any(id => string.IsNullOrWhiteSpace(id) || content.Page(id) is null)
      || state.PageVariants.Any(variant => !state.Pages.Contains(variant.Key) || string.IsNullOrWhiteSpace(variant.Value))
      || state.RiskState == 0 || state.EntrySequence < 0 || state.EntrySequence == long.MaxValue
      || state.Storylets.Any(item => item.Value <= 0 || item.Value > state.EntrySequence)
      || (state.ActiveEntry is null && state.ActiveEchoes.Count != 0)
      || state.ActiveEchoes.Any(string.IsNullOrWhiteSpace)
      || state.Meters.Values.Any(value => value is < 0 or > 100)
      || state.Pending.Any(pending => pending is null || string.IsNullOrWhiteSpace(pending.Id)
        || string.IsNullOrWhiteSpace(pending.Entry) || content.Entry(pending.Entry) is null
        || pending.Effects is null || pending.Effects.Any(effect => effect is null)))
    {
      throw new InvalidDataException("Invalid narrative save chunk.");
    }

    var pendingIds = new HashSet<string>(state.Fired, StringComparer.Ordinal);
    foreach (var pending in state.Pending)
    {
      if (!pendingIds.Add(pending.Id))
      {
        throw new InvalidDataException($"Duplicate narrative effect '{pending.Id}'.");
      }
      var address = $"save.narrative.pending[{pending.Id}]";
      content.ValidateEffects(pending.Effects, address, depth: 1);
      if (pending.Echo is { } echo)
      {
        content.ValidateEcho(echo, pending.Entry, address);
      }
    }

    content.ValidateSnapshotVariables(state.Knowledge, state.Meters.Keys);
    foreach (var key in state.ActiveEchoes)
    {
      _ = content.Line(key);
    }
    foreach (var decision in state.Decisions)
    {
      if (decision.PerformedKey is { } key)
      {
        _ = content.Line(key);
      }
    }
    return state;
  }

  private static bool ValidClock(NarrativeCatalog content, string? node, double? remaining) => remaining is null
    || (node is not null && content.Node(node)?.Deadline is { } deadline
      && double.IsFinite(remaining.Value) && remaining.Value > 0 && remaining.Value <= deadline.Milliseconds);

  public NarrativeDebugState Inspect() => new(_state.Profile, _state.ActiveEntry, _state.ActiveNode, _state.RiskState,
    _state.Knowledge.Select(fact => $"{fact.Actor}/{fact.Id}").Order(StringComparer.Ordinal).ToArray(),
    new SortedDictionary<string, int>(_state.Meters, StringComparer.Ordinal),
    _state.Pending.Select(pending => new NarrativeQueuedEffect(pending.Id, pending.Entry, pending.Echo, pending.EchoPlayed)).ToArray(),
    _catalog.Endings.Select(ending => new NarrativeEndingCandidate(ending.Id, ending.Priority, Matches(ending.When))).ToArray());

  public void SetRiskSeed(uint seed)
  {
    ArgumentOutOfRangeException.ThrowIfZero(seed);
    _state.RiskState = seed;
    Notify();
  }

  public void ReplaceContent(NarrativeCatalog replacement)
  {
    ArgumentNullException.ThrowIfNull(replacement);
    var snapshot = JsonSerializer.SerializeToElement(_state, NarrativeStateJson.Default.NarrativeSave);
    _catalog.ValidateReplacement(replacement);
    var validated = ReadState(snapshot, replacement);
    _catalog = replacement;
    _state = validated;
    SetNode(validated.ActiveNode, validated.RemainingMilliseconds);
    Notify();
  }

  public void ResetForNewGame()
  {
    _state = FreshState(runSeed);
    if (_nextProfile is { } profile)
    {
      ApplyProfile(profile);
      _nextProfile = null;
    }
    Notify();
  }

  private static NarrativeSave FreshState(Func<uint>? seed)
    => new() { RiskState = Math.Max(1u, seed?.Invoke() ?? 1u) };

  private void Notify() => events.Publish(new NarrativeChanged(++Revision));
}
