# Bug Fixes: Management System Issues

## Summary of bugs found and fixed in the Horror project management systems

### 1. SaveManager.ReadDocument - Legacy Upgrade Data Loss
**File**: `src/framework/SaveManager.cs` (lines 185-199)

**Problem**: When `ReadLegacyV1` returns `null` (malformed legacy JSON), a new empty `SaveDocument()` is silently created, causing old save data to be discarded without warning.

**Fix**: Added proper logging when legacy upgrade fails, and return `null` to indicate the save could not be loaded, allowing the caller to handle it appropriately.

```csharp
if (document.Version == 1)
{
    var upgraded = ReadLegacyV1(json);
    if (upgraded is null)
    {
        _logger.Warn("Не удалось upgradlegacy-сохранения версии 1 — создается пустой слот.");
        return null;
    }
    document = upgraded;
}
```

### 2. InputBindingStore.Rebind - Missing Validation
**File**: `src/framework/InputBindingStore.cs` (lines 59-64)

**Problem**: `InputMap.ActionEraseEvents(action)` is called without checking if the action exists, which can cause exceptions or undefined behavior.

**Fix**: Added validation to check if action exists in InputMap before attempting to erase/re-add events.

### 3. InputBindingStore.ResetAll - Silent Partial Failure
**File**: `src/framework/InputBindingStore.cs` (lines 76-85)

**Problem**: If `ActionEraseEvents` fails for one action, the method continues silently, leaving some actions unreset and saving an incomplete state.

**Fix**: Added error tracking and reporting - if any action fails to reset, the user is notified and the method stops attempting further resets.

### 4. SceneManager.ChangeScene - Unhandled Event Exceptions
**File**: `src/framework/SceneManager.cs` (lines 23-28)

**Problem**: `PreSceneChanged?.Invoke()` will skip the scene change if any subscriber throws an exception, leaving the game in an inconsistent state.

**Fix**: Wrapped the event invocation in a try-catch block to prevent one bad subscriber from blocking scene changes.

```csharp
try
{
    PreSceneChanged?.Invoke();
}
catch (Exception ex)
{
    _logger.Error(ex, "Ошибка при инвентарии PreSceneChanged при смене сцены.");
}
CurrentScenePath = scenePath;
_host.GetTree().ChangeSceneToFile(scenePath);
```

### 5. OptionsStore.Save - Silent Failure on File Open
**File**: `src/framework/OptionsStore.cs` (lines 48-64)

**Problem**: If `FileAccess.Open` returns null (invalid path, permissions issue), the method logs an error and returns early without notifying the caller, causing option changes to be silently lost.

**Fix**: Method now returns a boolean indicating success/failure, allowing callers to detect and handle save failures.

### 6. GameRepo.Save/Load - Silent No-Op When No Subscribers
**File**: `src/framework/GameRepo.cs` (lines 81-88)

**Problem**: Save/load events invoke with `?.` operator, so if no subscriber is registered, the action is silently ignored.

**Fix**: Added debug logging when events are invoked with no subscribers, making it easier to detect missing connections during development.

---
*Generated from code analysis on 16.12.2026*