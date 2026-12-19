namespace Horror.Logic.Enemies;

using System;

/// <summary>
/// Per-enemy state. The repository owns health so both the logic block and the
/// view can observe it; damage and death are raised as events.
/// </summary>
public interface IEnemyRepo : IDisposable
{
  event Action<int>? Damaged;
  event Action? Died;

  IReadOnlyValue<int> Health { get; }
  IReadOnlyValue<int> MaxHealth { get; }

  bool IsAlive { get; }

  void SetMaxHealth(int maxHealth);
  void Damage(int amount);
  void Reset();
}

public class EnemyRepo : IEnemyRepo
{
  private readonly ObservableValue<int> _health = new(100);
  private readonly ObservableValue<int> _maxHealth = new(100);

  public event Action<int>? Damaged;
  public event Action? Died;

  public IReadOnlyValue<int> Health => _health;
  public IReadOnlyValue<int> MaxHealth => _maxHealth;

  public bool IsAlive => _health.Value > 0;

  public void SetMaxHealth(int maxHealth)
  {
    _maxHealth.Set(Math.Max(maxHealth, 1));
    _health.Set(Math.Min(_health.Value, _maxHealth.Value));
  }

  public void Damage(int amount)
  {
    if (amount <= 0 || !IsAlive)
    {
      return;
    }

    _health.Set(Math.Max(_health.Value - amount, 0));
    Damaged?.Invoke(amount);

    if (_health.Value == 0)
    {
      Died?.Invoke();
    }
  }

  public void Reset() => _health.Set(_maxHealth.Value);

  public void Dispose()
  {
    _health.Dispose();
    _maxHealth.Dispose();

    GC.SuppressFinalize(this);
  }
}
