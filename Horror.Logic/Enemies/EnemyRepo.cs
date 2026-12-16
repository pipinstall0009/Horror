namespace Horror.Logic.Enemies;

using System;
using Chickensoft.Collections;

/// <summary>
/// Per-enemy state. The repository owns health so both the logic block and the
/// view can observe it; damage and death are raised as events.
/// </summary>
public interface IEnemyRepo : IDisposable
{
  event Action<int>? Damaged;
  event Action? Died;

  IAutoProp<int> Health { get; }
  IAutoProp<int> MaxHealth { get; }

  bool IsAlive { get; }

  void SetMaxHealth(int maxHealth);
  void Damage(int amount);
  void Reset();
}

public class EnemyRepo : IEnemyRepo
{
  private readonly AutoProp<int> _health = new(100);
  private readonly AutoProp<int> _maxHealth = new(100);

  public event Action<int>? Damaged;
  public event Action? Died;

  public IAutoProp<int> Health => _health;
  public IAutoProp<int> MaxHealth => _maxHealth;

  public bool IsAlive => _health.Value > 0;

  public void SetMaxHealth(int maxHealth)
  {
    _maxHealth.OnNext(Math.Max(maxHealth, 1));
    _health.OnNext(Math.Min(_health.Value, _maxHealth.Value));
  }

  public void Damage(int amount)
  {
    if (amount <= 0 || !IsAlive)
    {
      return;
    }

    _health.OnNext(Math.Max(_health.Value - amount, 0));
    Damaged?.Invoke(amount);

    if (_health.Value == 0)
    {
      Died?.Invoke();
    }
  }

  public void Reset() => _health.OnNext(_maxHealth.Value);

  public void Dispose()
  {
    _health.OnCompleted();
    _health.Dispose();
    _maxHealth.OnCompleted();
    _maxHealth.Dispose();

    GC.SuppressFinalize(this);
  }
}
