# Adding a system

Recipes for extending the project. Each one is intentionally short, and none of
them requires editing the code of an existing system.

Read [`ARCHITECTURE.md`](../architecture/OVERVIEW.md) first for the layer map.

---

## 1. A pure game rule (no engine types)

Put it in `Horror.Logic`. It is unit-testable without a scene.

1. Add a repository interface + implementation next to its peers:

```csharp
// Horror.Logic/Stamina/StaminaRepo.cs
public interface IStaminaRepo : IDisposable
{
  IReadOnlyValue<float> Value { get; }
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

Add the chunk POCO to `Horror.Logic/Save/SaveDocument.cs`, then publish the provider
from the node that owns the state — no existing file changes:

```csharp
// in the node that owns the stamina, e.g. its _Ready
Bootstrap.Instance.Services.Contribute<ISaveChunkProvider>(new StaminaChunkProvider(_staminaRepo));
```

`Game` collects everything published (`Services.GetAll<ISaveChunkProvider>()`) and
orders it by `Order`, so publication order does not matter and `Game.cs` stays
untouched. `SaveDocument.CurrentVersion` and existing chunk ids stay untouched, so
old saves keep loading. The registered chunks are logged once per level load
(`Чанки сохранения: …`) — check that line if a new chunk does not seem to be saved.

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
* **Weapon** — add a `WeaponDefinition.tres` next to the others, then add it to the
  weapons array in `WeaponCatalog.tres`. Its `Melee` field is the profile used
  while it is equipped (a pistol whip, a bayonet), so a new firearm is one file.
* **Melee style** — a `MeleeDefinition.tres`: damage, reach, swing arc, windup and
  recovery, combo length and finisher, stamina cost, guard numbers. Reference it
  from a weapon's `Melee` or from `WeaponCatalog.Unarmed` (bare hands).
* **Hitbox** — a `Hitbox` area on the damageable body, on physics layer 6, with the
  zone it represents. See section 7.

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

## 7. A damageable body with hit zones

Anything implementing `IDamageable` can be hit; hits land on zones when the body
carries hitboxes:

1. Add `Hitbox` (`Area3D`, script `src/game/combat/Hitbox.cs`) nodes as children of
   the body and set `Zone` (`Body`, `Head` or `Limbs`).
2. Set each hitbox's **collision layer to 6** (bit value 32). Bullets and melee
   sweeps trace layers 1 and 6 only — the body capsule stays out of the way, so
   the zone is exact instead of guessed from how high the ray hit.
3. Put one `CollisionShape3D` inside each hitbox, placed on that part of the body.
4. Optional: `KnockbackMultiplier` and `StaggerMultiplier` tune how that zone
   reacts (head hits push less and ring the bell longer, by default).

A body without hitboxes is still hurtable — `Enemy.EnsureHitboxes` adds a body
hitbox mirroring the collision shape at spawn. Reacting to a hit (knockback,
flinch, stagger, death) is up to the body: see `Enemy.ApplyDamage`.

## 8. Sounds

`AudioManager.LoadStream` looks for `res://assets/audio/sfx/<name>.wav`, then
`.ogg`, then `.mp3`, and warns once per missing name — so an empty project simply
stays silent. Combat asks for `gunshot`, `shotgun`, `dry_fire`, `reload`,
`reload_end`, `weapon_switch`, `melee_swing`, `melee_heavy_swing`, `melee_hit`,
`hurt`, `parry`, `block`, `block_hit`, `no_stamina`, `enemy_hurt`,
`enemy_head_hit`, `enemy_death`. Drop files with those names in and they play;
nothing needs wiring.

---

## Checklist before calling it done

1. `dotnet build` — no errors.
2. `dotnet build -c Release` — the shipping configuration still compiles.
3. `godot --headless --run-tests --quit-on-finish` — no new failures.
4. Run the game and confirm the feature in the editor (`--autostart` jumps
   straight into a level). Use `trace on` in the console (F12) if you need
   per-frame detail — never leave unconditional per-frame `GD.Print`/`Trace`
   calls on a hot path.

## Narrative content

For a new dialogue, extend the JSON packs under `src/game/narrative/content` and the matching `locale/ru/*.lines.json` tables. Register facts and meters in `facts.schema.json`. Attach a `NarrativeInteraction` with the entry ID to the scene. The [narrative guide](../systems/narrative/README.md) covers storylets, delayed echoes, validation, presets and reload. Run `dotnet test test/narrative` to validate the content.
