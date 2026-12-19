namespace Horror.Logic.Content;

using System.Collections.Frozen;

public readonly record struct ContentId<T>(string Value) where T : class;

public sealed class ContentIndex<T> where T : class
{
  private readonly FrozenDictionary<ContentId<T>, T> _entries;

  public ContentIndex(string source, IEnumerable<T> entries, Func<T, string> key)
  {
    ArgumentNullException.ThrowIfNull(entries);
    ArgumentNullException.ThrowIfNull(key);
    var values = new Dictionary<ContentId<T>, T>();
    foreach (var entry in entries)
    {
      var value = entry is null ? null : key(entry);
      if (entry is null || string.IsNullOrWhiteSpace(value))
      {
        throw new InvalidDataException($"{source}[{values.Count}].Id is missing");
      }

      var id = new ContentId<T>(value);
      if (!values.TryAdd(id, entry))
      {
        throw new InvalidDataException($"{source}[{values.Count}].Id duplicates '{id.Value}'");
      }
    }

    _entries = values.ToFrozenDictionary();
  }

  public T? Find(ContentId<T> id) => _entries.GetValueOrDefault(id);

  public T Require(ContentId<T> id, string field)
    => Find(id) ?? throw new InvalidDataException($"{field} references unknown id '{id.Value}'");
}
