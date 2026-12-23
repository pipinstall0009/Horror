[К указателю](../OTHER.md)

### src_cs/Framework/AI

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `BehaviorTreeRunner.cs` — Godot-узел запуска дерева поведения (BehaviorTreeRunner) с настраиваемой частотой тика и пресетами ИИ.
- `Blackboard.cs` — Типизированная доска контекста (Blackboard) для обмена данными между узлами дерева поведения с поддержкой унаследованных областей видимости (parent scope).
- `BtNode.cs` — Базовый узел дерева поведения (Behavior Tree) с жизненным циклом Enter / Tick / Exit / Abort.
- `BtStatus.cs` — Состояние выполнения узла дерева поведения (Behavior Tree).

