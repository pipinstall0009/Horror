# Bug fixes: management systems

> **This file used to lie.** An earlier revision described six fixes that were
> never applied to the code — `SaveManager.ReadDocument` still replaced a broken
> save with an empty one, `OptionsStore.Save` still broke its promise silently,
> and `SceneManager.ChangeScene` still let one listener stop a scene change. The
> descriptions were written as if the work were done. It is done now, and every
> item below names the test that holds it in place.

## 1. `SaveManager.ReadDocument` — legacy upgrade silently discarded saves

**File**: `src/framework/SaveManager.cs`

**Was**: `document = ReadLegacyV1(json) ?? new SaveDocument();` — a v1 file that
failed to parse became an **empty** document, which read back as a successful load
with no player, no world and no progress.

**Now**: the failure is logged and `Read` returns `null`, the same "this save
cannot be loaded" answer a missing or unparsable file already gives, so callers
take their existing not-found path instead of starting a blank run on top of the
player's slot.

**Verified by**: `SaveManagerTest.CorruptLegacySaveIsReportedInsteadOfReplaced`.

## 2. `InputBindingStore.Rebind` — missing action

**File**: `src/framework/InputBindingStore.cs`

**Was**: `InputMap.ActionEraseEvents(action)` ran without checking that the action
exists.

**Now**: a missing action is reported and the call returns before anything is
written to `user://input_bindings.cfg`.

**Verified by**: `FrameworkGuardsTest.RebindingAnActionThatDoesNotExistChangesNothing`.

## 3. `InputBindingStore.ResetAll` / `ResetAction` — silent partial failure

**File**: `src/framework/InputBindingStore.cs`

**Was**: a missing action was skipped without a word and the partial result was
saved as if the reset had succeeded.

**Now**: missing actions are collected and reported once; the ones that exist are
still reset (stopping the whole reset would leave the player with no working
defaults at all). `Apply` guards the same case, since a config written by an older
build can name an action this build dropped.

**Verified by**: `FrameworkGuardsTest.ResettingAnActionThatDoesNotExistChangesNothing`
and `TheRebindableActionsAllExist`, which fails if a rebindable action is renamed
out of `project.godot`.

## 4. `SceneManager.ChangeScene` — a subscriber could block the scene change

**File**: `src/framework/SceneManager.cs`

**Was**: `PreSceneChanged?.Invoke()` ran unguarded, so an exception in one listener
aborted `ChangeScene` and stranded the game on the old scene.

**Now**: the notification is isolated, the failure is logged, and the scene change
proceeds. `SceneManager` takes the logger through its constructor
(`SceneModule` passes `context.Logger`).

**Verified by**: build and the scene-change path exercised in play; a dedicated
test would have to swap the running scene out from under the test runner, so this
one is deliberately left to the integration path.

## 5. `OptionsStore.Save` — settings lost without telling anyone

**File**: `src/framework/OptionsStore.cs`

**Was**: `public void Save(...)` returned early when `FileAccess.Open` failed, so
the caller could not tell a successful write from a lost one.

**Now**: it returns `bool`, and `OptionsModule.Flush` reports the failure. The path
is injectable (`OptionsStore(logger, filePath)`), which is what makes both branches
testable without touching `user://options.json`.

**Verified by**: `FrameworkGuardsTest.SavingSettingsReportsSuccess` and
`SavingSettingsReportsFailure`.

## 6. `GameRepo.Save` / `Load` with no subscriber — dropped, and here is why

The old note here (which also had the wrong path: `GameRepo` lives in
`Horror.Logic/Game/`, not `src/framework/`) proposed adding debug logging to
`GameRepo`. That cannot be done cleanly: `Horror.Logic` has no logger by design
(rule 1 in `AGENTS.md`), and "nobody is listening" is not a fact a repo can act on
— it is a wiring fact, so it belongs to the framework layer that does the wiring.

The user-visible half of it is real, and fixed there instead: the `save` and `load`
console commands now say what happened when no game session is running, rather
than doing nothing.

**Verified by**: `SaveModule` (the `else` branches) — visible in the console.

## 7. `OptionsStore.Load` — an unreadable settings file was replaced by the defaults

**File**: `src/framework/OptionsStore.cs`, `src/framework/modules/OptionsModule.cs`

**Was**: a settings file that failed to parse was silently turned into
`new OptionsSnapshot()`, i.e. the defaults, and `OptionsModule.Flush` then wrote
that snapshot back over the file on the way out. A transient read failure became
permanent: `FieldOfView` dropped to its 60° floor and `Difficulty` to 0, with
nothing in the log. This one was not in the original list — it was found while
checking the list.

**Now**: `Load()` returns `null` for a file that exists but cannot be read. The
module then keeps the defaults **in memory only** and blocks persistence for the
session, so the unreadable file is left exactly as it is, for inspection.

**Verified by**: `FrameworkGuardsTest.AnUnreadableSettingsFileIsNotSilentlyReplacedByDefaults`
and `AFirstRunWithoutASettingsFileMeansDefaults`, plus a live check: with a
deliberately broken `options.json` the game logs "Настройки не прочитаны — файл
оставлен без изменений." and the file is unchanged afterwards.

---

*Revised after the claims above were checked against the code. If you add a fix
here, add the test that proves it, or it does not belong in this file.*