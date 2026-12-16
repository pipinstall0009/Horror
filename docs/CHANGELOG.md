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
  `IEnemyFactory` + `SpawnDirector` instead of a hard-coded enemy path. (The single
  weapon definition later became `WeaponCatalog` — see the combat section.)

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

## Combat: firearms and hand-to-hand

The single-weapon hitscan of the first pass became one combat system covering
shooting and melee, with the rules in `Horror.Logic` and thin engine shells.

### Added

* **`Horror.Logic/Combat/`** — `WeaponStats`/`MeleeStats` (all tuning as data),
  `Ballistics` (spread and bloom, recovery, damage falloff, hit-zone multipliers,
  melee combo damage, knockback impulse), `CombatRules` (block, parry, stamina),
  `CombatRepo` (slots, per-slot ammo, bloom, stance) and `CombatLogic` (`Idle`,
  `Firing`, `Reloading`, `Blocking`, `Staggered`, `Dead`, `Meleeing.Windup`/
  `Recovery`). Fire modes are semi, auto and burst; a press that lands inside the
  fire interval is remembered instead of swallowed, the last round starts a
  reload, a melee swing cancels a reload, and attacks cost stamina.
* **Engine layer** — `HitscanResolver` (multi-pellet spread traces and melee
  sweeps that resolve against hitboxes), `Hitbox` (Body/Head/Limbs zones on
  physics layer 6), `ImpactEffects` (pooled flashes, bullet marks, tracers, blood
  and spark bursts, impact light), `WeaponView` (procedural viewmodel with sway,
  bob, recoil, ADS, magazine drop and swing animations).
* **Loadout content** — `WeaponCatalog.tres` holds the carried weapons. The pistol
  (`sidearm`), a shotgun (8 pellets) and a knife ship with it, each carrying its
  own melee profile (pistol whip, butt stroke, knife) plus a bare-hands fallback,
  so a new weapon is a `.tres` and one array entry.
* **Player and HUD** — guard and parry in `Player.ApplyDamage` (frontal hits
  only), camera recoil and aim FOV, `Crosshair` (opens with bloom, shows a
  hitmarker), weapon status widget (name, fire mode, magazine and reserve) and a
  directional damage indicator.
* **Input and console** — `secondary` (aim with a firearm, guard with a melee
  slot), `melee`, `heavy`, `weapon_next`, `weapon_1..3`, rebindable from the
  options menu; console commands `weapon`, `ammo` and `kill`.
* **Enemy reactions** — knockback impulse, flinch squash, a `Staggered` state
  whose length depends on where the hit landed, and head/torso/legs hitboxes.
* **Save compatibility** — the `weapon` chunk now stores the loadout and the ammo
  of every slot while still reading the old single-weapon fields. Chunk ids and
  the document version are unchanged, so older saves load.
* **Audio plumbing** — `AudioManager.LoadStream` resolves `.wav`, then `.ogg`,
  then `.mp3`, and warns once per missing name, so sound files can be dropped into
  `res://assets/audio/sfx/` without touching code.

### Fixed while doing it (the new tests found both)

* **A trigger press during the fire cooldown was swallowed**, so a semi-automatic
  weapon dropped clicks. `Firing` now buffers the press and fires as soon as the
  interval is over.
* **`EnemyLogic.Input.Stagger` ignored the duration it was given**, so every
  stagger used the default 0.55 s lockout.
* **Melee picked the wrong zone**: a chest-height stab counted as a head hit
  because the sweep volume also brushed the head. The zone now comes from the
  hitbox most along the swing direction, and vulnerability only breaks a tie.

### Tests and verification

* New suites: `CombatLogicTest`, `BallisticsTest`, `CombatRulesTest`,
  `CombatRepoTest`, `WeaponCatalogTest` and `CombatIntegrationTest` — the last one
  runs against the real enemy scene and real physics (torso and head shots,
  distance falloff, a scene without hitboxes, melee reach and arc, killing an
  enemy). Plus enemy stagger cases. The full suite is **157 tests, 0 failures**.
* In the running game: four enemies spawned, one alerted, the shotgun killed it
  with a head hit, the player took damage and the death screen appeared — the
  whole loop, not just the maths.
* `WeaponLogic`/`IWeaponRepo` survive only as the ammo store the combat system
  reuses; the old single-weapon state machine is superseded.
