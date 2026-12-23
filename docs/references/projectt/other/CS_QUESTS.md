[К указателю](../OTHER.md)

### src_cs/Core/Quests

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `DialogueAndWorldStateCSharp.cs` — Pure C# Dialogue & World-Flag State Machine coupled directly to QuestDagEngineCSharp.
- `QuestDagEngineCSharp.cs` — Pure C# DAG Quest Engine with Kahn topological cycle validation, event-driven objective advancement, and branch choice locking.
- `RadiantBountyAndFactionCSharp.cs` — C# Faction Standing Matrix (with rival reputation ripple effects) and deterministic seeded radiant contract generator.

