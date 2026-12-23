# Миграция и проверка

Исходный путь | Текущее место | Изменение и проверка
---|---|---
Horror.csproj и Horror.Logic/Horror.Logic.csproj | Directory.Build.props | net10.0, C# 14, nullable, предупреждения как ошибки, SDK-анализаторы
global.json | тот же | версия Godot для CI совпадает с SDK проекта
test/src/*ControllerTest.cs, IntroAndSettingsTest, LoadingTimelineTest | те же | 6 фикстур подключены к TestClass, 30 сценариев
Horror.Logic/Menu/PauseController.cs | тот же | отмена возвращает фокус без зависимости от UI
src/framework/Bootstrap.cs | тот же | снятие ссылок и ожидание финализаторов при завершении
src/game/{interaction,enemy,combat} | те же | управление временем жизни временных массивов и результатов физики
src/ui/menu/MenuSoundBank.cs | тот же | ограниченные голоса принадлежат меню, остановка при скрытии
src/framework/GameConsole.cs | тот же | снятие подписок при выходе
test/src/ArchitectureTest.cs | тот же | граница публичных типов Logic, исключение только для генерируемого TypeRegistry

## Применение
1. Сохранить локальные изменения, сверить project.godot и подключённые плагины. В этой итерации нет переносов, изменений сцен, UID или autoload.
2. Для будущего переноса создать каталог, выполнить git mv для исходника и его .uid вместе. Проверить namespace, using, включение в csproj.
3. Открыть ресурсы в редакторе, сверить связи сцен и autoload. Обновлять настройки проекта через редактор. Сверить пути по [карте](../architecture/SCENES.md).
4. Выполнить dotnet build, dotnet build -c Release, dotnet format Horror.slnx --verify-no-changes, godot --headless --import и godot --headless --run-tests --quit-on-finish. Повторить в чистой копии состава коммита.
5. Проверить CI visual_tests.yaml. Для блокировки слияния требуется назначить проверку обязательной на стороне хостинга.

## Смоук
- Запустить без аргументов, проверить интро и ввод в меню. Затем запустить с --headless --fixed-fps 60 --quit-after 420 -- --autostart. Ожидать Standby → Starting → Playing, мир InWorld и успешную проверку сервисов.
- Записать слот, изменить предметы, восстановить, сверить предметы и цели. Повторить загрузку родного дома.
- Проверить смерть, повтор, паузу, обе отмены выхода и возврат в главное меню.
- Изменить громкость и режим окна, перезапустить и сверить значения.
- Проверить код выхода, stderr и user://logs/godot.log. Искать Fatal error, ObjectDB, ERROR и ресурсы, оставшиеся при выходе. В тестах OptionsStore ожидаются сообщения об ошибке чтения заведомо испорченного файла и записи в несуществующий каталог.

## Автозапуск

Bootstrap читает --autostart один раз, MainMenu пропускает BootIntro на этом пути. Новый assets/audio/sfx/weapon_switch.wav загружается существующим AudioManager. Для новой звуковой реакции достаточно добавить одноимённый файл.

## Команды и взаимодействия

Пути существующих модулей сохранены. MenuGameBridge и PauseBridge принимают IGameRepo и IAppRepo. RequestPause обрабатывает только Playing. Хост Game отражает состояние на UI. Быстрое сохранение в памяти доступно в обычной паузе. Начиная с этой версии только Starting инициирует новую сессию.

Для нового замка создать экземпляр SimpleInteractable, указать RequiredItemId, LockedPrompt и уникальный Flag. Для двери, исчезающей после открытия, задать RemoveOnUse и слой мира вместе со слоем взаимодействия. Для одноразового предмета задать стабильный CollectedFlag. Флаги хранятся в существующем session. В старых файлах без такого флага история подбора неизвестна. InteractionGate в Horror.Logic/Interaction проверяет условие и защищает от повторного входа.

Проверка Debug в CI — godot --headless --fixed-fps 60 --quit-after 900 -- --autostart --smoke-session. Требуются код 0 и отдельная строка SMOKE PASS. Тест проходит маршрут дом → двор → друг → дом и проверяет быстрое сохранение в памяти.

## Аудит игровой сессии

- `src/game/save/FileSaveSlotReader.cs` → `src/framework/FileSaveSlotReader.cs`. UID сохранён. Оба меню вызывают RefreshAsync и отменяют чтение в _ExitTree.
- WeaponLogic → CombatLogic. PauseMenuLogic → PauseBridge. Старый LoadingOverlay удалён.
- IAutoProp → IReadOnlyValue. Владельцы публикуют изменения через ObservableValue.
- Game.tscn хранит ссылки на World, Hud, MainMenu и PauseMenu. При замене узлов назначьте их в инспекторе.
- Локальная настройка MCP хранится в override.cfg. Для запуска игры плагин не требуется.

## Один вечер

- `src/game/level/home/Child.tscn` → тот же путь с отдельным `src/game/characters/ChildHero.glb`. В `Player.tscn` назначается сцена внешности. Для повторного экспорта четырёх моделей используйте [рецепт Blender](../../../art/characters/README.md).
- `src/ui/MainMenu.cs` → параметры истории перенесены в `Horror.Logic/Menu/MenuModels.cs`, хранение в `src/ui/menu/MenuSettingsStore.cs`, общие подписи слотов в `src/ui/menu/StorySlots.cs`. Запуск новой игры и быстрый старт используют `RunRules.BeginStory`.
- `src/ui/NarrativePanel.cs` → диалог и переписка остаются в панели, тетрадь оформляет `JournalNotebook.cs`, маршрут показывает `StoryGuide.cs`. Действия ввода регистрируются в `src/framework/InputBindingStore.cs`.
- `src/game/narrative/content/FriendVisit.json` → встреча и возвращение остаются здесь, осмысление вынесено в `Evening.json` и `locale/ru/Evening.lines.json`. Идентификатор сохранения нарратива сохранён. Подробности в [описании главы](../../production/milestones/01_HOME_AND_FRIEND/README.md).
