namespace Horror.Logic.Narrative;

using System.Collections.Frozen;
using System.Globalization;
using System.Text;

public sealed class NarrativeLanguage
{
  private readonly FrozenDictionary<string, string> _lexicon;

  public NarrativeLanguage(IEnumerable<NarrativeLexeme> entries)
  {
    ArgumentNullException.ThrowIfNull(entries);
    var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    foreach (var entry in entries)
    {
      if (entry is null || string.IsNullOrWhiteSpace(entry.Id) || !entry.Id.All(IsWord)
        || string.IsNullOrWhiteSpace(entry.Replacement) || !words.TryAdd(entry.Id, entry.Replacement))
      {
        throw new InvalidDataException($"Narrative lexicon: invalid or duplicate word '{entry?.Id}'");
      }
    }

    _lexicon = words.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
  }

  public string Soften(string text)
  {
    ArgumentNullException.ThrowIfNull(text);
    StringBuilder? result = null;
    var copied = 0;
    for (var index = 0; index < text.Length;)
    {
      if (!IsWord(text[index]))
      {
        index++;
        continue;
      }

      var start = index;
      while (index < text.Length && IsWord(text[index]))
      {
        index++;
      }

      var word = text[start..index];
      if (!_lexicon.TryGetValue(word, out var replacement))
      {
        continue;
      }

      result ??= new StringBuilder(text.Length);
      result.Append(text.AsSpan(copied, start - copied));
      result.Append(MatchCase(replacement, word));
      copied = index;
    }

    return result is null ? text : result.Append(text.AsSpan(copied)).ToString();
  }

  private static bool IsWord(char value)
    => char.IsLetterOrDigit(value) || value == '_' || char.GetUnicodeCategory(value) is
      UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

  private static string MatchCase(string replacement, string word)
  {
    if (word.All(character => !char.IsLetter(character) || char.IsUpper(character)))
    {
      return replacement.ToUpperInvariant();
    }
    return char.IsUpper(word[0]) ? char.ToUpperInvariant(replacement[0]) + replacement[1..] : replacement;
  }
}
