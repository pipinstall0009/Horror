# Changelog

## Architecture, scalability and gameplay systems

Work carried out to make the project easy to extend — "adding a system should
never mean editing the ones that already exist" — plus the gameplay systems that
were missing.

### Fixed first (blocked everything else)

* **`Horror.csproj` referenced `_references/DeBroglie/…`,** a folder listed in
  `.gitignore`. Every fresh clone and every CI run failed to restore. The
  reference was dead code (nothing in the project used DeBroglie) and is gone;
  the project now builds from a clean checkout.
* **`OptionsMenu` crashed at startup** with
  `KeyNotFoundException: 'reload'` because it looked translations up with
  `labels[action]`. It now falls back to the raw action name, so adding a
  rebindable action cannot break the menu again.

### Scalable foundations

* **Module system.** `Bootstrap` went from a 338-line god object that knew every
  subsystem to a composition root that drives
  `ModuleCatalog.CreateDefaults()` through a four-phase lifecycle
  (`RegisterServices` → `Initialize` → `RegisterCommands` → per-frame `Process`,
  plus reverse `Dispose`). Subsystems now live in `src/framework/modules/`, and
  console commands belong to the module that owns the feature.
* **Scoped services with validation.** `Services` gained an app scope and a scene
  scope with `RegisterApp`/`RegisterScene`, scene-first resolution, and
  `Require<T>()` + `Validate()` so a missing dependency is reported once, by
  name, at startup instead of throwing mid-level.
* **Event bus.** `IEventBus` (app-scoped) carries `LevelLoaded`, `PlayerDamaged`,
  `PlayerDied`, `EnemyDied`, `ItemPickedUp`, `ItemRemoved`,
  `InteractionFocusChanged`, `ObjectiveChanged`, `FlagSet`.
* **Save-chunk registry.** `SaveSystem` + `ISaveChunkProvider` replaced the
  hand-written `Game.CaptureDocument`/`RestoreFromDocument`. Six providers (player,
  session, world, inventory, objectives, weapon) each own their chunk; old v1 and
  v2 saves still load.
* **Data-driven content.** `LevelCatalog`, `ItemCatalog`, `ObjectiveCatalog`,
  `WeaponDefinition` are `.tres` resources loaded by `ContentModule`; `World` uses
  `IEnemyFactory` + `SpawnDirector` instead of a hard-coded enemy path.

### New systems

* **Enemy AI on LogicBlocks** — Idle → Alert → Chase → Search → Attack → Dead,
  with perception, patrol requests and cooldowns as inputs/outputs. Replaces the
  procedural `Enemy.cs`; fully unit tested.
* **Damage** — `IDamageable` + `DamageInfo` + `DamageTargets`; enemies and the
  weapon only know the interface.
* **Weapon** — `WeaponLogic` (Idle → Cooldown → Reloading → Empty), hitscan
  trace, ammo in `IWeaponRepo`, `attack`/`reload` input actions, HUD counter.
* **Interaction** — `IInteractable` + `InteractionComponent` raycast on the
  `Interactable` physics layer, focus reported through `IInteractionRepo`, HUD
  prompt built from the actual bound key.
* **Inventory** — `IInventoryRepo` with stacking and capacity, `PickupItem`,
  `ItemCatalog`, HUD panel.
* **Objectives and progression** — `IObjectiveRepo` completes objectives from
  item/enemy/flag events, flags persist through `ISessionFlags`, HUD tracker.

### Performance and diagnostics

* Per-frame traces in the player movement, mouse look and physics paths are now
  guarded by `DebugOutput.Verbose` (`trace on` in the console), so the
  interpolated strings are not built during normal play. Measured before/after at
  the same spot: 98 → 98 FPS average, 81 → 80 FPS 1% low — the logging was not a
  bottleneck; the change removes needless allocation and log noise.

### Tests and docs

* New GoDotTest suites: `EnemyLogicTest`, `WeaponLogicTest`, `InventoryRepoTest`,
  `ObjectiveRepoTest`, `EventBusTest`, `ServicesScopeTest`, `SaveSystemTest`.
  The full suite is 81 tests, all passing.
* `AGENTS.md`, `docs/ARCHITECTURE.md`, `docs/ADD_A_SYSTEM.md`; CI now builds both
  Debug and Release before running the suite.
