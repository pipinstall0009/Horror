# Horror — architecture

A first-person horror game on Godot 4.8 + C# (.NET 10), built so that **adding a
system never means editing the systems that already exist**. This document
describes the layers, the boot path, the extension points, and the commands used
to verify a change.

## Layers

```mermaid
flowchart TB
  subgraph L["Horror.Logic — pure C#, no Godot"]
    LB["LogicBlocks<br/>App / Game / World / Player / Enemy / Weapon"]
    RP["Repositories<br/>Game / Player / World / Enemy / Inventory<br/>Interaction / Objective / Weapon"]
    BUS["IEventBus<br/>damage, pickups, kills, flags, level loads"]
    SAV["ISaveChunkProvider<br/>+ SaveSystem"]
    SES["ISessionFlags"]
  end

  subgraph F["src/framework — engine + global lifetime"]
    BOOT["Bootstrap (autoload)<br/>ModuleHost + ModuleCatalog"]
    SVC["Services<br/>app scope + scene scope + validation"]
    MOD["Modules: Logging, Scene, Input, Events, Audio,<br/>Content, Options, Save, Blackout, Console,<br/>Debug, GameplayCommands"]
    FW["Managers: SceneManager, SaveManager, OptionsStore,<br/>AudioManager, GameConsole, InputBindingStore,<br/>DebugPanel, BlackoutOverlay, ComponentManager"]
  end

  subgraph G["src/game — shells and content"]
    CTRL["Controllers: Game, World, Player, Enemy,<br/>PlayerProvider, SpawnDirector"]
    CMP["Components (central ComponentManager):<br/>movement, mouse look, camera FX, interaction, weapon"]
    INT["Interactables: PickupItem, SimpleInteractable"]
    CAT["Catalogs (.tres): LevelCatalog, ItemCatalog,<br/>ObjectiveCatalog, WeaponDefinition"]
    SAVE["Chunk providers: player, session, world,<br/>inventory, objectives, weapon"]
  end

  UI["src/ui — Hud, MainMenu, PauseMenu, SettingsPanel, GameOverMenu"]

  BOOT --> SVC
  MOD --> FW
  BOOT --> MOD
  CTRL --> CMP
  CTRL --> LB
  CTRL --> CAT
  CMP --> RP
  LB --> RP
  RP --> BUS
  SAVE --> SAV
  RP --> SAV
  LB --> SES
  UI --> RP
  UI --> BUS
```

* **`Horror.Logic`** (separate assembly) holds every decision: state machines,
  repositories, events, save orchestration. It has no Godot reference, so it is
  unit-testable without a scene.
* **`src/framework`** owns engine lifetime: the `Bootstrap` autoload, the service
  registry, the modules, and the managers that touch the engine.
* **`src/game`** holds the thin node shells that feed input into logic blocks and
  turn their outputs into engine side effects, plus all content.
* **`src/ui`** renders state that comes from repositories; it never reaches into
  gameplay nodes.

## Boot sequence

`Bootstrap` (autoload, `res://src/framework/Bootstrap.tscn`) is a composition root
and nothing more:

1. `_EnterTree`
   * build `ModuleHost` from `ModuleCatalog.CreateDefaults()`
   * `RegisterServices` for every module (create + register app-scoped services)
   * `Initialize` for every module (subscriptions, files, child nodes)
2. `_Ready`
   * `RegisterCommands` for every module (console surface)
   * `AutoAcceptQuit = false`, optional `--autostart` smoke path
3. `_Process` pumps `IGameModule.Process` (used by the debounced options save)
4. `_ExitTree` flushes and disposes modules in reverse order

Module order lives in one file: `src/framework/modules/ModuleCatalog.cs`.

### Module lifecycle

```csharp
public interface IGameModule : IDisposable
{
  string Name { get; }
  int Order { get; }                                   // smaller boots first
  void RegisterServices(ModuleContext context);        // create + register
  void Initialize(ModuleContext context);              // wire side effects
  void RegisterCommands(GameConsole console, ModuleContext context);
  void Process(double delta);
  void Dispose();                                       // reverse order
}
```

## Service scopes

`Services` implements `IServiceRegistry` with two scopes:

| Scope | Registered by | Cleared | Use for |
| --- | --- | --- | --- |
| **app** | `RegisterApp<T>` from a module | never | logging, audio, options, saves, event bus, catalogs |
| **scene** | `RegisterScene<T>` (alias `Register<T>`) from nodes | on `SceneManager.SceneChangeAccepted` | session repositories owned by `App`/`Game`/`World` |

`Get<T>`/`TryGet<T>` resolve **scene first, then app**. Dependencies can be
declared up front and checked once:

```csharp
services.Require<IGameRepo>();
services.Require<IPlayerRepo>();
services.Require<IWorldRepo>();
// later, once the scene is ready:
Bootstrap.Instance.ValidateServices();   // logs every missing name in one line
```

`App._EnterTree` declares the session requirements and `App._Ready` validates
them, so a forgotten registration shows up as a clear log line at startup instead
of an exception in the middle of a level.

## Event bus

`IEventBus` (app-scoped, `Bootstrap.Instance.Events`) is the decoupling point for
cross-system reactions. Events are plain structs with no engine types:
`LevelLoaded`, `PlayerDamaged`, `PlayerDied`, `EnemyDied`, `ItemPickedUp`,
`ItemRemoved`, `InteractionFocusChanged`, `ObjectiveChanged`, `FlagSet`.

```csharp
using var subscription = events.Subscribe<GameEvents.ItemPickedUp>(
  e => GD.Print($"picked up {e.ItemId}"));
events.Publish(new GameEvents.ItemPickedUp("battery", 1));
```

Two properties of the bus are load-bearing:

* **Publishing allocates nothing.** Handlers live in an immutable snapshot array
  that is replaced on subscribe/unsubscribe, so `Publish` never copies the list
  (`test/src/EventBusTest.cs:PublishingDoesNotAllocate` measures this directly).
  A subscriber may therefore subscribe or unsubscribe *while* an event is being
  delivered.
* **One bad subscriber cannot take down the rest.** Each handler call is isolated;
  the exception goes to `EventBus.OnHandlerError`, which `EventsModule` points at
  the game log at boot (the logic layer has no logger of its own, by rule 1). With
  no sink set it goes to `Console.Error`, so a failure is never silent.

## Saving

`SaveSystem` holds `ISaveChunkProvider`s and nothing else:

```csharp
public interface ISaveChunkProvider
{
  string ChunkId { get; }        // stable id inside the document ("player", …)
  int Order { get; }             // capture/restore order
  void Capture(SaveDocument document);
  void Restore(SaveDocument document);
  void ResetForNewGame();
}
```

A system that owns saveable state **publishes its own provider to the container**
and does not edit `Game`:

```csharp
// in the node that owns the state
Bootstrap.Instance.Services.Contribute<ISaveChunkProvider>(new WorldChunkProvider(this));
```

`Game` then fills the save system from everything published —
`services.GetAll<ISaveChunkProvider>()` — and orders it by each provider's `Order`,
so publication order does not matter. The six chunks in play are logged once per
level load (`Чанки сохранения: player, session, world, inventory, objectives,
weapon`), which is how a system silently dropping out of a save becomes visible.
`Services.Contribute`/`GetAll` exist for this: unlike `Register`, several
contributions of one type coexist and they are dropped with the scene.

Chunk ids and the document version are unchanged, so saves written before this
refactor still load (v1 legacy files are upgraded).

**Writes are atomic.** `SaveManager.Write` assembles the file at `<slot>.json.tmp`
and then moves it over the real name, so a crash, a full disk or a killed process
cannot leave a half-written slot where a good save used to be; `Delete` clears a
stray staging file too.

The `weapon` chunk stores the whole loadout: the current slot plus ammo per slot
(`WeaponSlotSaveChunk`). The old single-weapon fields are still written and read,
so a save from before the combat system loads with its weapon and ammo intact.

## Content catalogs

Content is data. `ContentModule` loads these and registers them app-scoped:

| Resource | Path | Read by |
| --- | --- | --- |
| `LevelCatalog` | `src/game/level/LevelCatalog.tres` | `World.ResolveLevelPath` |
| `ItemCatalog` | `src/game/items/ItemCatalog.tres` | `PickupItem`, `Hud` |
| `ObjectiveCatalog` | `src/game/objectives/ObjectiveCatalog.tres` | `Game.InstallObjectives` |
| `WeaponCatalog` | `src/game/weapons/WeaponCatalog.tres` | `ContentModule`, `WeaponComponent` |

`WeaponCatalog` is the player's loadout: an ordered list of `WeaponDefinition`s
(a firearm profile plus its melee profile) and the bare-hands `MeleeDefinition`
used as a fallback. Adding a weapon is a `.tres` and one array entry.

`World` also accepts a `LevelCatalog` export and falls back to the
`res://src/game/level/<id>.tscn` convention, so old level ids keep working.

Enemies are spawned by `SpawnDirector` from `enemy_spawn` markers; a marker may
carry `enemy_type` metadata to select a kind from `IEnemyFactory`, which defaults
to the scene exported on `World`.

### Enemy perception budget

An enemy does **not** trace a ray every physics frame. `PerceptionCadence`
(`Horror.Logic/Enemies`) decides when a sight sample is due (default 0.15 s, set by
`Enemy.SightSampleInterval`) and the view keeps using the last answer in between, so
the cost stops scaling with the frame rate. Two further guards:

* distance is recomputed every frame (nearly free, and the AI needs it for its
  ranges) but the ray is traced only for a player within `Enemy.SightRange` —
  default twice the detect range, so an enemy that has already noticed the player
  does not lose it exactly on the detect radius;
* every enemy starts its cadence at a different phase (from its instance id), so a
  room full of them does not trace all the rays on the same frame.

`PerceptionCadence` lives in the logic layer and is unit tested
(`test/src/PerceptionCadenceTest.cs`); `Enemy` only feeds it the frame delta and the
ray result.

## Combat

One system covers firearms and hand-to-hand, split along the usual line:

| Piece | Where | What it does |
| --- | --- | --- |
| `WeaponStats`, `MeleeStats` | `Horror.Logic/Combat/CombatTypes.cs` | All tuning: fire mode, spread, falloff, damage, combo, guard. |
| `Ballistics` | `Horror.Logic/Combat/Ballistics.cs` | The maths: spread and bloom, damage falloff, hit-zone multipliers, combo damage, knockback impulse. |
| `CombatRules` | `Horror.Logic/Combat/CombatRules.cs` | What an incoming hit does through a guard (block, parry, stamina). |
| `CombatLogic` | `Horror.Logic/Combat/CombatLogic*.cs` | States: `Idle`, `Firing`, `Reloading`, `Blocking`, `Staggered`, `Dead`, `Meleeing.Windup`/`Recovery`. |
| `CombatRepo` | `Horror.Logic/Combat/CombatRepo.cs` | Slots and per-slot ammo, bloom, stance. Registered by `Game`. |
| `WeaponComponent` | `src/game/weapons/WeaponComponent.cs` | The driver: reads input, feeds `CombatLogic`, fires `HitscanResolver`, drives viewmodel and events. |
| `HitscanResolver` | `src/game/combat/HitscanResolver.cs` | Traces pellets, sweeps melee arcs, applies the numbers `Ballistics` produced. |
| `Hitbox` | `src/game/combat/Hitbox.cs` | One hit zone (`Body`/`Head`/`Limbs`) on a damageable body. |
| `ImpactEffects`, `WeaponView` | `src/game/combat/` | Pooled flashes, marks, tracers and blood; the procedural viewmodel. |

Rules that matter when extending it:

* **Bullets resolve against hitboxes, not the body capsule.** `HitMask` is
  `1 (World) | 32 (layer 6, hitbox)`. Give a damageable scene `Hitbox` areas on
  layer 6; a scene without any gets a body hitbox added by `Enemy.EnsureHitboxes`,
  so custom enemies are hurtable out of the box.
* **One input stream drives the fight**: `CombatLogic.Input.Tick(delta,
  triggerHeld, stamina)` plus discrete inputs (`LightAttack`, `HeavyAttack`,
  `Reload`, `Aim`, `Block`, `EquipSlot`, `Stagger`, `Die`). Nothing reads input
  more than once, so combat is deterministic and testable without the engine.
* **One button, two meanings**: `secondary` aims with a firearm and raises the
  guard with a melee slot (a parry when it is raised in time). `melee`/`heavy`
  swing the current slot's melee profile; mashing light attacks chains the combo.
* **Every weapon carries a melee profile**, so a rifle butt or a pistol whip is
  the same system with different numbers.
* Combat talks through `IEventBus`: `ShotFired`, `HitLanded`, `EnemyDied`,
  `PlayerDamaged`, `WeaponChanged`, `ReloadStarted`, `ReloadFinished`. The HUD
  listens to those and never polls the weapon.

## Gameplay systems and where they live

| System | Logic | Repository / service | Shell |
| --- | --- | --- | --- |
| Player locomotion | `PlayerLogic` | `IPlayerRepo` | `Player` + components |
| Enemy AI | `EnemyLogic` (Idle → Alert → Chase → Search → Attack → Dead) | `IEnemyRepo` | `Enemy` |
| Damage | — | `IDamageable`, `DamageInfo` | `Player`, `Enemy`, `Hitbox` |
| Combat | `CombatLogic`, `Ballistics`, `CombatRules` | `ICombatRepo`, `IWeaponRepo` | `WeaponComponent`, `HitscanResolver`, `WeaponView` |
| Interaction | — | `IInteractionRepo` | `InteractionComponent`, `IInteractable` |
| Inventory | — | `IInventoryRepo` | `PickupItem`, `Hud` |
| Objectives / flags | — | `IObjectiveRepo`, `ISessionFlags` | `Hud`, `SimpleInteractable` |
| Level streaming | `WorldLogic` | `IWorldRepo` | `World`, `PlayerProvider` |
| App / game flow | `AppLogic`, `GameLogic` | `IAppRepo`, `IGameRepo` | `App`, `Game` |

## Verification

```bash
# compile everything (Debug includes the test suite)
dotnet build

# compile the shipping configuration (test/ is excluded)
dotnet build -c Release

# run the C# test suite headless
godot --headless --run-tests --quit-on-finish
```

Inside the editor: **F12** opens the developer console (`helpme` lists commands,
`debug_output on` enables logging, `trace on` enables per-frame tracing), **F1**
toggles the state/FPS overlay.

Diagnostics that helped find real bugs:

* `dotnet build` on a clean checkout — a `ProjectReference` into the git-ignored
  `_references/` folder used to break every fresh clone and CI run.
* `OptionsMenu` translated action names with `labels[action]`; adding a
  rebindable action without a label threw `KeyNotFoundException` at startup. It
  now falls back to the raw action name.

## Narrative and playable locations

The narrative module registers the validated catalog at application startup. The game owns a scene-scoped narrative session and saves it through the chunk system. Godot interaction nodes and the dialogue HUD communicate through typed events. The playable catalog starts at `FamilyHome` and includes `FriendHome`. See [Narrative system](../systems/narrative/README.md) for content, localization, storylets, echoes and debug commands.
