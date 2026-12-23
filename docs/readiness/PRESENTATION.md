# Интерфейс и подача

[К реестру](README.md)

В окне новой истории исправлено распределение ширины цитаты профиля. Сборка Debug прошла без предупреждений. Визуальную проверку выбора профилей в игре следует повторить.

| Система | Статус | Реализация и следующий шаг |
| --- | --- | --- |
| Меню и пауза | PARTIAL | [MainMenu](../../src/ui/MainMenu.cs), [PauseMenu](../../src/ui/PauseMenu.cs), настройки и слоты. Послесловие ждёт авторского финала |
| HUD | PARTIAL | [Hud](../../src/ui/Hud.cs), [StoryGuide](../../src/ui/StoryGuide.cs), [NarrativePanel](../../src/ui/NarrativePanel.cs) показывают подсказки и диалоги. Проверять читаемость в новых сценах |
| Тетрадь | PARTIAL | [JournalNotebook](../../src/ui/JournalNotebook.cs) показывает историю и заметки. Итоговый портрет ещё проектируется |
| Персонажи | PARTIAL | [Модели и риги](../../art/characters/README.md) и [ConversationActor](../../src/game/characters/ConversationActor.cs) обеспечивают движения и реакции. Полная лицевая анимация и озвучка требуют работы |
| Звук | PARTIAL | [AudioManager](../../src/framework/AudioManager.cs) и [AudioRepo](../../Horror.Logic/Audio/AudioRepo.cs) поддерживают управление звуком. Баланс новых локаций требует прослушивания |
| Настройки | PARTIAL | [SettingsPanel](../../src/ui/menu/SettingsPanel.cs), [OptionsStore](../../src/framework/OptionsStore.cs), [InputBindingStore](../../src/framework/InputBindingStore.cs) поддерживают настройки и ввод. Проверять новые параметры и сброс |

Автопроверки меню, настроек и аудио находятся в [test/src](../../test/src/). Визуальная оценка новых материалов проводится в работающей игре.
