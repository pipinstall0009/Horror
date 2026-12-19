namespace Horror.Logic;

public interface IReadOnlyValue<T>
{
  T Value { get; }
  event Action<T>? Sync;
  event Action<T>? Changed;
}

/// <summary>Sync replays the current value on subscription. Changed observes transitions only.</summary>
internal sealed class ObservableValue<T>(T initial) : IReadOnlyValue<T>, IDisposable
{
  private bool _disposed;
  public T Value { get; private set; } = initial;
  public event Action<T>? Changed;

  public event Action<T>? Sync
  {
    add
    {
      ObjectDisposedException.ThrowIf(_disposed, this);
      Changed += value;
      value?.Invoke(Value);
    }
    remove => Changed -= value;
  }

  public void Set(T next)
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
    if (!EqualityComparer<T>.Default.Equals(Value, next))
    {
      Value = next;
      Changed?.Invoke(next);
    }
  }

  public void Dispose()
  {
    _disposed = true;
    Changed = null;
  }
}
