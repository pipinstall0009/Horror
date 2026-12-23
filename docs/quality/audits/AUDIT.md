# Паспорт и аудит, 19.12.2026
[Исходные команды и пакеты](BASELINE.txt) · [Карта сцен](../../engineering/architecture/SCENES.md)

Параметр | Локальный результат
---|---
База | main d199028, 13 коммитов. PauseMenu отличается пробелами. Локальные MCPRuntimeServer, addons и .mcp.json исключены из коммитов.
Движок | 4.8 stable mono, C#, Forward Plus. Bootstrap и локальный MCPRuntimeServer в autoload. Main.tscn выбирает тесты или App.
Сборка | Horror.slnx → Horror.csproj + Horror.Logic/Horror.Logic.csproj. net10.0, latest на SDK 10.0.405. Нет Directory.Build.props. global.json задаёт 4.7.2 для CI при явном SDK 4.8.0.
Стиль | .editorconfig, предупреждения анализаторов, file scoped namespaces. Полный Debug Rebuild дал 88 предупреждений. Format нашёл 803 ENDOFLINE, 655 WHITESPACE, 10 FINALNEWLINE и 2 IMPORTS.
Отклонения | Есть тест границы Logic, миграции и замена файла. Нет checksum. В src 95 строк с Bootstrap.Instance, включая комментарии. В C# src и Logic поиск async void пуст.

~~~mermaid
flowchart TD
 Bootstrap --> ModuleCatalog
 ModuleCatalog --> Logging
 ModuleCatalog --> Scene
 ModuleCatalog --> Input
 ModuleCatalog --> Events
 ModuleCatalog --> Audio
 ModuleCatalog --> Content
 ModuleCatalog --> Options
 ModuleCatalog --> Save
 ModuleCatalog --> Blackout
 ModuleCatalog --> Console
 ModuleCatalog --> Debug
 ModuleCatalog --> GameplayCommands
 Main --> App --> Game --> World
 Main --> GoDotTest
 World --> Player
 World --> Enemy
 Game --> UI
 Game --> SaveSystem
 Game --> Services
 World --> Services
 Bootstrap --> Services
 UI --> MenuGameBridge --> SceneTree
 Game --> Logic
 World --> Logic
 Player --> Logic
 Enemy --> Logic
 Logic --> Repositories --> EventBus
~~~

Стрелки показывают создание или использование. Главные точки концентрации обязанностей — Bootstrap.Instance, Game, MainMenu и WeaponView.

Модуль | Граница | Наблюдение | Риск роста | Решение | Приоритет
---|---|---|---|---|---
Загрузка приложения | Bootstrap, Services | глобальный доступ | скрытые зависимости | оставить модули, внедрять контракты | P1
Сессия | Game и LogicBlocks | пути UI и регистрация чанков вместе | ручная сборка каждого режима | разделить | P1
Игрок и камера | Player и компоненты | nullable Head, строковые пути | сломанный префаб | проверять до активации | P1
ИИ | Enemy, спавн World | запасной путь к одной сцене | все типы врагов идут через World | фабрика по каталогу | P1
Бой | CombatLogic, HitscanResolver | default Random без seed | невоспроизводимые попадания | передавать seed | P1
Предметы | InventoryRepo | строковые ключи | опечатки | оставить, проверять ссылки | P1
Взаимодействие | SimpleInteractable | нет условия на карту | обход прогресса | вынести правило | P0
Цели | ObjectiveRepo | повторный поиск ключей, флаги строками | рассинхронизация контента | оставить события, проверить граф | P1
Сейвы | SaveManager, SaveSystem | JSON без проверки целостности, фильтрация имён создаёт коллизии | потеря слота | единый кодек | P0
Главное меню и пауза | контроллеры и два bridge | подбор имён методов, fallback на голую сцену | обход Game | заменить адаптеры | P0
HUD и локализация | Hud, тексты меню | строки встроены в C# | дорогой перевод | выделить ключи | P2
Аудио | AudioManager, MenuSoundBank | нет weapon_switch, разные владельцы настроек | тишина, конфликт громкости | общий каталог и лимиты | P1
VFX | ImpactEffects, WeaponView | процедурные Mesh и материалы | стоимость спавна | измерять повторное использование | P2
Настройки | OptionsRepo и MenuSettingsStore | два пути сохранения | расходящиеся значения | единый адаптер | P1
Сцены | World и LoadingOverlay | GD.Load против LoadThreadedRequest | блокировка или двойная загрузка | единый загрузчик | P1
Консоль и диагностика | GameConsole, DebugPanel | Skip/ToArray и форматирование | лишние строки | оставить диагностику, измерить | P2
Тесты и CI | GoDotTest, Shouldly | CI получает старый SDK | локально зелёный, CI красный | выровнять и добавить проверки | P0

## Ресурсы и время жизни
- Проверить выход во время TweenAlphaAsync и AutostartAsync. Подписки Game на Starting и Options.Changed симметрично сняты.
- CA1001 у MenuDiorama и WeaponComponent требует различать владельца дерева и ссылки адаптера. У тестовых репозиториев проверить Cleanup. Предупреждение анализатора само по себе не доказывает утечку.
- Проверять Callable и подписки навигации повторными входами в меню. Долгоживущий издатель способен удерживать уже закрытое меню.

## Кандидаты для измерения GC
- DebugPanel создаёт строки. GameConsole выделяет массив на команду, не на каждый кадр.
- JsonSerializerOptions в мосте и экспорте создаются при каждом вызове. Материалы ImpactEffects проверять под серией попаданий.
- Публикация EventBus уже защищена тестом аллокаций. Проверять отдельно от регистрации слушателей.

## Недостаточная валидация
- ID предмета двери, ссылки каталогов, допустимые параметры оружия, формат файла слота и версия, совпадение имён после очистки.
- Время выбора seed берётся из DateTime.UtcNow в представлении. Связь между выбором пользователя и боевым RNG нужно проверить при воспроизведении.
