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

  UI["src/ui — Hud, MainMenu, PauseMenu, OptionsMenu, GameOverMenu"]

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
| **scene** | `RegisterScene<T>` (alias `Register<T>`) from nodes | on `SceneManager.PreSceneChanged` | session repositories owned by `App`/`Game`/`World` |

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

`Game` registers one provider per session system (player, session, world,
inventory, objectives, weapon). Adding a saveable system means writing a provider
and registering it — `Game.CaptureDocument`/`RestoreFromDocument` no longer exist
and nothing else changes. Chunk ids and the document version are unchanged, so
saves written before this refactor still load (v1 legacy files are upgraded).

## Content catalogs

Content is data. `ContentModule` loads these and registers them app-scoped:

| Resource | Path | Read by |
| --- | --- | --- |
| `LevelCatalog` | `src/game/level/LevelCatalog.tres` | `World.ResolveLevelPath` |
| `ItemCatalog` | `src/game/items/ItemCatalog.tres` | `PickupItem`, `Hud` |
| `ObjectiveCatalog` | `src/game/objectives/ObjectiveCatalog.tres` | `Game.InstallObjectives` |
| `WeaponDefinition` | `src/game/weapons/WeaponDefinition.tres` | `WeaponComponent` |

`World` also accepts a `LevelCatalog` export and falls back to the
`res://src/game/level/<id>.tscn` convention, so old level ids keep working.

Enemies are spawned by `SpawnDirector` from `enemy_spawn` markers; a marker may
carry `enemy_type` metadata to select a kind from `IEnemyFactory`, which defaults
to the scene exported on `World`.

## Gameplay systems and where they live

| System | Logic | Repository / service | Shell |
| --- | --- | --- | --- |
| Player locomotion | `PlayerLogic` | `IPlayerRepo` | `Player` + components |
| Enemy AI | `EnemyLogic` (Idle → Alert → Chase → Search → Attack → Dead) | `IEnemyRepo` | `Enemy` |
| Damage | — | `IDamageable`, `DamageInfo` | `Player`, `Enemy` |
| Weapon | `WeaponLogic` (Idle → Cooldown → Reloading → Empty) | `IWeaponRepo` | `WeaponComponent` |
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
