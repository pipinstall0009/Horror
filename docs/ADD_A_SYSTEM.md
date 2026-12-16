# Adding a system

Recipes for extending the project. Each one is intentionally short, and none of
them requires editing the code of an existing system.

Read [`ARCHITECTURE.md`](ARCHITECTURE.md) first for the layer map.

---

## 1. A pure game rule (no engine types)

Put it in `Horror.Logic`. It is unit-testable without a scene.

1. Add a repository interface + implementation next to its peers:

```csharp
// Horror.Logic/Stamina/StaminaRepo.cs
public interface IStaminaRepo : IDisposable
{
  IAutoProp<float> Value { get; }
  void Drain(float amount);
}
```

2. If it has behaviour with states, add a logic block, splitting each state into
   its own file (see `Horror.Logic/Enemies/EnemyLogic*`):

```csharp
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class StaminaLogic : LogicBlock<StaminaLogic.State>, IStaminaLogic
{
  public override Transition GetInitialState() => To<State.Fresh>();
  public class Data { /* tunables */ }
}
```

3. Declare inputs/outputs as nested `record struct`s
   (`StaminaLogic.Input.cs`, `StaminaLogic.Output.cs`).
4. Write the states in `StaminaLogic.State*.cs`.
5. Add a test in `test/src/StaminaLogicTest.cs` (copy the shape of
   `test/src/EnemyLogicTest.cs`).

## 2. An engine-side feature

Put nodes and components in `src/game`, and drive them from a logic block.

```csharp
public sealed class StaminaComponent : Component           // centralized pattern
{
  public StaminaComponent(Player player) : base(player) { }

  // Ready() runs from the base constructor, so read the owner through Owner.
  protected override void Ready()
  {
    var player = GetOwner<Player>();
    _repo = Bootstrap.Instance.Services.Get<IStaminaRepo>();
    SetPhysicsProcess(true);
  }

  protected override void PhysicsProcess(double delta) { /* … */ }
}
```

Register it from the node that owns it (`Player._Ready`) next to the other
components. Components are pumped by the single `ComponentManager`, so thousands
of them cost one set of engine callbacks.

## 3. Make it saveable

One file, one registration:

```csharp
// src/game/save/StaminaChunkProvider.cs
public sealed class StaminaChunkProvider : ISaveChunkProvider
{
  public string ChunkId => "stamina";
  public int Order => 70;                                  // pick a free slot
  public void Capture(SaveDocument document) => document.SetChunk(ChunkId, new StaminaSaveChunk { … });
  public void Restore(SaveDocument document) { … }
  public void ResetForNewGame() { … }
}
```

Add the chunk POCO to `Horror.Logic/Save/SaveDocument.cs`, then register the
provider in `Game.RegisterSaveChunks()`. Nothing else in the save path changes —
`SaveDocument.CurrentVersion` and existing chunk ids stay untouched, so old saves
keep loading.

## 4. Content (a level, an item, an objective)

Content is a `.tres` entry, not code.

* **Level** — add a `Level_XX.tscn` under `src/game/level/` and add a
  `LevelDefinition` entry to `LevelCatalog.tres` (a missing entry is fine: the
  `<id>.tscn` convention is the fallback).
* **Item** — add an `ItemDefinition` to `ItemCatalog.tres`, then place a
  `PickupItem.tscn` and set `ItemId`.
* **Objective** — add an `ObjectiveDefinition` to `ObjectiveCatalog.tres` with one
  rule: `RequiredItemId`, `RequiredEnemyKind` or `RequiredFlag`. Set
  `AutoActivate` to have it active from the start of a run. It completes itself
  from gameplay events.
* **Enemy kind** — register a `PackedScene` in `IEnemyFactory` (the default kind
  comes from `World.EnemyScene`) and set `enemy_type` metadata on a spawn marker.

## 5. A console command

Register it from the module that owns the feature; commands are grouped by module
in `helpme`:

```csharp
public override void RegisterCommands(GameConsole console, ModuleContext context)
  => console.RegisterCommand("stamina", args =>
  {
    if (context.Services.TryGet<IStaminaRepo>(out var stamina))
      context.Logger.Log($"Стало: {stamina!.Value.Value:0}");
  }, "stamina — показать выносливость");
```

Framework-wide commands live in `src/framework/modules/*`; gameplay commands in
`GameplayCommandModule`.

## 6. A framework module

Only when you add a new *global* subsystem (a new engine manager):

```csharp
public sealed class AnalyticsModule : GameModule
{
  public override string Name => "Аналитика";
  public override int Order => 45;                     // between Options and Save

  public override void RegisterServices(ModuleContext context)
  {
    var analytics = new AnalyticsManager(context.Logger);
    context.Services.RegisterApp(analytics);
  }

  public override void Dispose() { /* release manager */ }
}
```

Then add one line to `src/framework/modules/ModuleCatalog.cs`. That file is the
only boot-path list in the project.

---

## Checklist before calling it done

1. `dotnet build` — no errors.
2. `dotnet build -c Release` — the shipping configuration still compiles.
3. `godot --headless --run-tests --quit-on-finish` — no new failures.
4. Run the game and confirm the feature in the editor (`--autostart` jumps
   straight into a level). Use `trace on` in the console (F12) if you need
   per-frame detail — never leave unconditional per-frame `GD.Print`/`Trace`
   calls on a hot path.
