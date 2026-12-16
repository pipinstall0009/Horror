namespace Horror.Framework.Modules;

using System;

/// <summary>
/// A self-contained slice of the framework (logging, audio, options, saves…).
/// <para>
/// Modules are the single extension point of the boot process: adding a system
/// means adding a module and one line in <see cref="ModuleCatalog"/>, never
/// editing the existing ones. Lifecycle order:
/// <list type="number">
/// <item><see cref="RegisterServices"/> for every module (create + register),</item>
/// <item><see cref="Initialize"/> for every module (wire up side effects),</item>
/// <item><see cref="RegisterCommands"/> for every module (console surface),</item>
/// <item><see cref="Process"/> every frame, then <see cref="Dispose"/> in reverse.</item>
/// </list>
/// </para>
/// </summary>
public interface IGameModule : IDisposable
{
  /// <summary>Human-readable name used in logs.</summary>
  string Name { get; }

  /// <summary>Boot order; smaller runs first.</summary>
  int Order { get; }

  void RegisterServices(ModuleContext context)
  {
  }

  void Initialize(ModuleContext context)
  {
  }

  void RegisterCommands(GameConsole console, ModuleContext context)
  {
  }

  void Process(double delta)
  {
  }

  void Dispose()
  {
  }
}

/// <summary>Convenience base class so modules only override what they need.</summary>
public abstract class GameModule : IGameModule
{
  public abstract string Name { get; }

  public virtual int Order => 100;

  public virtual void RegisterServices(ModuleContext context)
  {
  }

  public virtual void Initialize(ModuleContext context)
  {
  }

  public virtual void RegisterCommands(GameConsole console, ModuleContext context)
  {
  }

  public virtual void Process(double delta)
  {
  }

  public virtual void Dispose()
  {
  }
}
