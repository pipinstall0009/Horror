# Инженерия

[К реестру](README.md)

| Система | Статус | Реализация и следующий шаг |
| --- | --- | --- |
| Запуск и сервисы | PARTIAL | [Bootstrap](../../src/framework/Bootstrap.cs), [ModuleCatalog](../../src/framework/modules/ModuleCatalog.cs), [Services](../../src/framework/Services.cs) задают модули и области жизни. [ArchitectureTest](../../test/src/ArchitectureTest.cs) проверяет границы |
| События | PARTIAL | [EventBus](../../Horror.Logic/Events/EventBus.cs) доставляет типизированные события. [EventBusTest](../../test/src/EventBusTest.cs) проверяет шину |
| Сохранения | PARTIAL | [SaveSystem](../../Horror.Logic/Save/SaveSystem.cs), [SaveManager](../../src/framework/SaveManager.cs) и чанки сохраняют состояние. [SaveManagerTest](../../test/src/SaveManagerTest.cs) и [SaveSystemTest](../../test/src/SaveSystemTest.cs) покрывают правила |
| Контент | PARTIAL | [ContentIndex](../../Horror.Logic/Content/ContentIndex.cs), каталоги ресурсов и [NarrativeCatalog](../../Horror.Logic/Narrative/NarrativeCatalog.cs) проверяют определения. Новые пакеты требуют валидации |
| Переходы и пауза | PARTIAL | [GameLogic](../../Horror.Logic/Game/GameLogic.cs), [WorldLogic](../../Horror.Logic/World/WorldLogic.cs) и [SceneManager](../../src/framework/SceneManager.cs) управляют состояниями и сценами |
| Диагностика | PARTIAL | [GameConsole](../../src/framework/GameConsole.cs), [DebugPanel](../../src/framework/DebugPanel.cs) и тесты Godot поддерживают проверку. Повторять игровой смоук после изменений |

## Проверки

Команды сборки и запуска тестов приведены в [архитектуре](../engineering/architecture/OVERVIEW.md) и [AGENTS.md](../../AGENTS.md). Новые чанки и версии требуют проверки миграции старых сохранений.
