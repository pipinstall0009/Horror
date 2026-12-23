# Changelog

## Один вечер

- Обещание на кухне, сообщение из дома друга и решение у окна меняют встречу с мамой и последнюю запись в тетради. Переписка открывается по Tab, временное направление по H.
- Меню новой истории задаёт помощь и темп ответов. Из паузы можно записать отдельное сохранение на диск.
- Четыре модели получили скелеты с пальцами и дополнительные реакции. Результаты и ограничения собраны в [отчёте](milestones/01_HOME_AND_FRIEND/README.md).

## Тетрадь и домашний эпизод

- Журнал открывается справа по J. Blender MCP использован для создания модели и рендера тетради. В Godot работают вкладки разговоров и заметок, перелистывание и прокрутка.
- Герой, мать и друг получили игровые риги и анимации. Мать и друг используют временные модели на основе героя. Реплики управляют жестами и ожиданием ответа.
- Добавлены подсказки маршрута, звуки двора и телефона, записи о сообщении матери. Проверены обе ветки домашнего маршрута и возврат управления.

## Narrative and home route

* Added a pure C# narrative session with profiles, dialogue choices, deterministic risk, journal, endings and save support.
* Added localized line tables, storylet selection, delayed echoes, registry validation and dependency reports. Debug commands support presets, reload and RNG control.
* Connected the family home and friend home through persistent choices and staging. Added a Blender-rendered dialogue icon and a narrative HUD.
* Removed the old test level and its fixtures. Session smoke now verifies the playable home route and save restoration.
* Added standalone narrative tests and CI coverage. See [the narrative guide](../engineering/systems/narrative/README.md).

## Hardening pass: the bus, saves, enemy sight and the extension points

Work driven by a review of the repository. Each item below is small, measurable and
has the test that holds it; what was deliberately **not** adopted is listed at the
end with the reason.

### Event bus

* **Publishing no longer allocates.** `EventBus.Publish` used to call
  `list.ToArray()` on every publish. Handlers now live in an immutable snapshot that
  is replaced on subscribe/unsubscribe, so `Publish` copies nothing — measured by
  `EventBusTest.PublishingDoesNotAllocate`, which asserts zero allocated bytes over
  1024 publishes. A subscriber may still subscribe or unsubscribe mid-dispatch.
* **A failing handler no longer breaks the chain.** Every call is isolated; the
  exception goes to `EventBus.OnHandlerError`, which `EventsModule` routes to the
  game log at boot, and with no sink set it goes to `Console.Error`. Previously one
  throwing subscriber silently stopped every later one.

### Saves

* **Writes are atomic.** `SaveManager.Write` assembles `«slot».json.tmp` and moves it
  over the real name, so a crash or a full disk cannot leave a half-written slot
  where a good save was. `Delete` clears a stray staging file.
* **`OptionsStore.Load` no longer turns an unreadable file into the defaults.** It
  returns `null`, and `OptionsModule` keeps the defaults in memory only and blocks
  persistence, so a file that cannot be parsed is left alone instead of being
  overwritten by FOV 60° / difficulty 0 — which is exactly how a player's settings
  used to disappear for good.

### Extension points (the project's own rule 3)

* **`Services.Contribute<T>` / `GetAll<T>`** — additive registrations, unlike
  `Register` where one service owns a type. Cleared with the scene.
* **`Game` no longer names the save chunks.** Each system publishes its own provider
  and `Game` collects them; `World` publishes the chunk that saves the level it owns.
  Adding a saveable system is now one line in that system, and `AGENTS.md` rule 3
  holds. The registered chunks are logged once per level load.

### Enemy perception

* **An enemy no longer traces a ray every physics frame.** `PerceptionCadence`
  (logic layer, unit tested) samples sight every 0.15 s and the view keeps the last
  answer in between; distance is still recomputed every frame. The ray is traced only
  within `Enemy.SightRange` (default twice the detect range) and each enemy staggers
  its phase from its instance id, so a group does not trace on one frame.

### Fixed

* The console's `save`/`load` now say what happened when no session is running
  instead of doing nothing.
* `BUG_FIXES_SUMMARY.md` described six fixes that were not in the code. Five are now
  real, each with a test; the file says so at the top.

### Not adopted, and why

The same review proposed a larger programme. These parts were left out on purpose:

* **New packages** (AutoInject, Pure.DI, R3/Sync, ArchUnitNET, FsCheck, TUnit/xUnit,
  Friflo ECS, Sentry, OpenTelemetry). The project has a standing "no new NuGet
  dependencies" rule, and none of these is needed for the problems above. The
  dependency-free halves of those ideas *were* taken: snapshot dispatch instead of an
  external reactive library, an architecture rule enforced by a test rather than
  ArchUnitNET, and `Services` extended with contributions instead of a DI container.
* **Replacing `Bootstrap.Instance` with tree DI.** It is a service locator and the
  98 call sites are real, but a migration touches every shell and every test in one
  step with no measured win; it should be done incrementally, one system at a time,
  and only with a concrete pain point driving it.
* **ECS / MultiMesh / fixed-point maths / job system.** The game has a handful of
  enemies per level. These answer a problem this project does not have yet, and
  fixed-point would be a rewrite of the logic layer with no determinism requirement.
  Measure first: if a level ever needs hundreds of agents, revisit.
* **Threaded level loading (`ResourceLoader.LoadThreadedRequest`).** Worth doing, but
  it changes the loading state machine and its failure paths; it deserves its own
  pass with a progress UI, not a drive-by edit.
* **`AutoProp` → `Chickensoft.Sync`.** Still the plan recorded in the csproj comment;
  deferred because it touches every repository at once.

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

## 2026-12-19 · refactor/aaa

- Pinned C# 14 and Godot SDK 4.8.0. Debug and Release treat warnings as errors.
- Enabled six previously undiscovered GoDotTest fixtures and corrected pause cancellation.
- Scoped menu voices to their scene. Released temporary physics collections, console subscriptions and application references before engine shutdown.
- See [audit](../quality/audits/AUDIT.md), [decisions](../engineering/decisions/ADR.md) and [migration](../engineering/integration/MIGRATION.md).

## 2026-12-19 · Session and interaction

- Routed menu operations through session and application contracts. Loading a world no longer clears restored inventory.
- Released pooled audio streams on teardown and handled interrupted music fade-outs.
- Added persistent pickup and lock conditions and an in-engine regression scenario to CI.

## Исправления по аудиту игровой сессии

- Восстановление с откатом, контрольная точка текущего прохождения, проверка слотов и отмена удаления вместе с превью.
- Правила прохождения, инвентарь, бой, настройки и время жизни сервисов получили регрессионные проверки.
- Обычные переходы загружают PackedScene в фоне. Загрузка из сейва остаётся синхронной для отката.
