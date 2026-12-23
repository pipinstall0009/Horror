# Project rules (agents and contributors)

Start with the [documentation map](docs/README.md). For feature work, read the
task in [production/backlog](docs/production/backlog/README.md) and its linked
design and engineering documents. For narrative self-description and behavior,
see [character development](docs/design/character-development/README.md).
After EVERY task, review and update the [readiness register](docs/readiness/README.md)
and affected subsystem pages before reporting completion. Record what is
implemented, what remains, evidence and checks run or not run. If the task
does not change readiness, verify the affected entries and leave their statuses
unchanged. Never mark a mechanic VERIFIED without tests and an in-game check.
Keep implemented behavior and proposed design clearly distinguished.

A first-person horror game on Godot 4.8 + C# (.NET 10). Architecture, boot path
and extension points are documented in [architecture](docs/engineering/architecture/OVERVIEW.md);
step-by-step recipes are in [adding a system](docs/engineering/integration/ADD_A_SYSTEM.md).

## Hard rules

1. **`Horror.Logic` must not reference Godot.** Decisions (state machines, rules,
   save orchestration, events) live there and are unit-tested without the engine.
   Nodes are thin shells that feed inputs in and turn outputs into engine calls.
2. **Systems talk through repositories, the event bus and outputs — never by
   reaching into another node's internals.** A new system subscribes to
   `IEventBus` instead of being called by existing systems.
3. **Adding a system must not require editing existing systems.** Use the
   extension points:
   * boot wiring → `src/framework/modules/ModuleCatalog.cs` (one line)
   * persistence → implement `ISaveChunkProvider` and register it in
     `Game.RegisterSaveChunks()`
   * content → a `.tres` entry in `src/game/**/…Catalog.tres`
   * global behaviour → `IEventBus`
   If a change forces you to edit several unrelated files, stop and reconsider:
   something is missing an extension point.
4. **Register services with the right scope.** App-lifetime systems use
   `RegisterApp` from a module; repositories owned by a scene use `RegisterScene`
  / `Register` from the node that owns them. Declare dependencies with
   `Require<T>()` so `ValidateServices()` reports them by name.
5. **Never write to `project.godot` by hand.** Use the editor or the project
   setting tools; input actions included.
6. **No unconditional per-frame logging.** Event-level messages use
   `DebugOutput.Log`; hot paths guard a `DebugOutput.Trace` call with
   `if (DebugOutput.Verbose)` so the interpolated string is not built.
7. **Saves stay forward-compatible.** Never change `SaveDocument.CurrentVersion`
   or an existing chunk id without a migration in `SaveMigrations` and a test in
   `test/src/SaveManagerTest.cs`.

## Verification

```bash
dotnet build                                    # Debug, includes the test suite
dotnet build -c Release                         # shipping config, test/ excluded
godot --headless --run-tests --quit-on-finish    # C# test suite
```

In the editor: **F12** console (`helpme`, `debug_output on`, `trace on`), **F1**
state/FPS overlay. `--autostart` as a user argument starts a new game
immediately, which is the quickest runtime smoke test.

A change is done when the build is clean, the test suite has no new failures, and
the behaviour was seen in the running game — not when the code compiles.

## Repository layout

```
Horror.Logic/        pure C# logic: logic blocks, repos, events, saves
src/framework/       Bootstrap, modules, engine managers, component manager
src/game/            node shells, components, interactables, content, save providers
src/game/combat/     hitscan resolver, hitboxes, impact effects, weapon viewmodel
src/game/weapons/    weapon/melee definitions, catalogs, the combat driver
src/ui/              menus and HUD (repository-driven)
test/src/            GoDotTest suites
docs/                architecture and how-to guides
```

Damageable scenes put `Hitbox` areas on physics layer 6 (value 32); bullets and
melee trace layers 1 and 6 only, so zones are exact. Combat content is data: a new
weapon or melee style is a `.tres` entry, not code.
