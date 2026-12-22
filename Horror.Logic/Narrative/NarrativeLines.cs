namespace Horror.Logic.Narrative;

using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

public sealed record NarrativeLine(string Text, string? Softened = null, string? Whisper = null,
  string? Interrupted = null, string? Speaker = null, string? VoiceTag = null, string? Tone = null);

internal sealed record NarrativeLineTable(string Locale, Dictionary<string, NarrativeLine> Lines);
internal sealed record NarrativeVariables(int Version, string[] Actors, string[] Meters, string[] Facts);

internal sealed class NarrativeLines
{
  private readonly FrozenDictionary<string, NarrativeLine> _fallback;
  private readonly FrozenDictionary<string, NarrativeLine> _selected;

  public NarrativeLines(IEnumerable<(string Name, Stream Data)> sources, string locale)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(locale);
    var tables = new Dictionary<string, Dictionary<string, NarrativeLine>>(StringComparer.OrdinalIgnoreCase);
    foreach (var source in sources)
    {
      var table = NarrativeCatalog.ReadAuxiliary(source, NarrativeContentJson.Default.NarrativeLineTable);
      if (string.IsNullOrWhiteSpace(table.Locale) || table.Lines is null)
      {
        throw new InvalidDataException($"{source.Name}: expected locale and lines.");
      }

      if (!tables.TryGetValue(table.Locale, out var lines))
      {
        lines = new(StringComparer.Ordinal);
        tables.Add(table.Locale, lines);
      }
      foreach (var (key, line) in table.Lines)
      {
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(line?.Text) || !lines.TryAdd(key, line))
        {
          throw new InvalidDataException($"{source.Name}: invalid or duplicate line '{key}'.");
        }
      }
    }

    _fallback = (tables.GetValueOrDefault("ru") ?? []).ToFrozenDictionary(StringComparer.Ordinal);
    var normalized = locale.Replace('_', '-');
    var separator = normalized.IndexOf('-', StringComparison.Ordinal);
    var neutral = separator >= 0 ? normalized[..separator] : normalized;
    var selected = new Dictionary<string, NarrativeLine>(tables.GetValueOrDefault(neutral) ?? [], StringComparer.Ordinal);
    if (separator >= 0 && tables.TryGetValue(normalized, out var regional))
    {
      foreach (var (key, line) in regional)
      {
        selected[key] = line;
      }
    }
    _selected = selected.ToFrozenDictionary(StringComparer.Ordinal);
    foreach (var (language, lines) in tables)
    {
      foreach (var key in lines.Keys)
      {
        if (!_fallback.ContainsKey(key))
        {
          throw new InvalidDataException($"{language}: line '{key}' is missing from the Russian source table.");
        }
      }
    }
  }

  public IEnumerable<string> Keys => _fallback.Keys;

  public NarrativeLine Get(string key)
  {
    var source = _fallback.GetValueOrDefault(key)
      ?? throw new InvalidDataException($"Narrative localization: unknown line '{key}'.");
    return _selected.TryGetValue(key, out var localized) ? localized with
    {
      Speaker = localized.Speaker ?? source.Speaker,
      VoiceTag = localized.VoiceTag ?? source.VoiceTag,
      Tone = localized.Tone ?? source.Tone
    } : source;
  }
}

public sealed partial class NarrativeCatalog
{
  private NarrativeLines Lines { get; }
  private readonly HashSet<string> _lineReferences = new(StringComparer.Ordinal);

  public NarrativeLine Line(string key) => Lines.Get(key);

  internal static T ReadAuxiliary<T>((string Name, Stream Data) source, JsonTypeInfo<T> type) where T : class
  {
    try
    {
      return JsonSerializer.Deserialize(source.Data, type) ?? throw Invalid(source.Name, "empty document");
    }
    catch (JsonException exception)
    {
      throw new InvalidDataException($"{source.Name}:{exception.Path}: {exception.Message}", exception);
    }
  }

  private NarrativeContent Localize(NarrativeContent content) => content with
  {
    Entries = RequireItems(content.Entries, "entries").Select(entry => entry with { Prompt = ResolveLine(entry.Prompt, entry.PromptKey) }).ToArray(),
    Nodes = RequireItems(content.Nodes, "nodes").Select(node => node with
    {
      Text = ResolveLine(node.Text, node.TextKey),
      Speaker = node.Speaker ?? (node.TextKey is { } key ? Line(key).Speaker! : null!),
      Choices = RequireItems(node.Choices, "choices").Select(choice => choice with
      {
        Text = ResolveLine(choice.Text, choice.TextKey),
        Attempt = choice.Attempt is { } attempt ? attempt with
        {
          Performed = ResolveLine(attempt.Performed, attempt.PerformedKey),
          Interrupted = ResolveLine(attempt.Interrupted, attempt.InterruptedKey)
        } : null
      }).ToArray(),
      Reactions = RequireItems(node.Reactions, "reactions").Select(reaction => reaction with
      {
        Text = ResolveLine(reaction.Text, reaction.TextKey)
      }).ToArray()
    }).ToArray(),
    Pages = RequireItems(content.Pages, "pages").Select(page => page with
    {
      Title = ResolveLine(page.Title, page.TitleKey),
      Text = ResolveLine(page.Text, page.TextKey),
      Mood = page.MoodKey is { } moodKey ? ResolveLine(page.Mood, moodKey) : page.Mood,
      Variants = RequireItems(page.Variants, "variants").Select(variant => variant with
      {
        Text = ResolveLine(variant.Text, variant.TextKey),
        Mood = variant.MoodKey is { } key ? ResolveLine(variant.Mood, key) : variant.Mood
      }).ToArray()
    }).ToArray(),
    Profiles = RequireItems(content.Profiles, "profiles").Select(profile => profile with
    {
      Name = ResolveLine(profile.Name, profile.NameKey),
      Description = ResolveLine(profile.Description, profile.DescriptionKey)
    }).ToArray(),
    Voices = RequireItems(content.Voices, "voices").Select(voice => voice with { Name = ResolveLine(voice.Name, voice.NameKey) }).ToArray(),
    Endings = RequireItems(content.Endings, "endings").Select(ending => ending with
    {
      Title = ResolveLine(ending.Title, ending.TitleKey),
      Text = ResolveLine(ending.Text, ending.TextKey),
      Letter = ending.LetterKey is { } key ? ResolveLine(ending.Letter, key) : ending.Letter
    }).ToArray()
  };

  private static T[] RequireItems<T>(T[]? values, string section) where T : class
  {
    if (values?.Any(value => value is null) == true)
    {
      throw Invalid(section, "null records are not allowed");
    }
    return values ?? [];
  }

  private string ResolveLine(string? inline, string? key)
  {
    if (key is null)
    {
      return inline!;
    }
    if (inline is not null)
    {
      throw Invalid(key, "a line cannot have both inline text and a localization key");
    }
    _lineReferences.Add(key);
    return Line(key).Text;
  }
}
