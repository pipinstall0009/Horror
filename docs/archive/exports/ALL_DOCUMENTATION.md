> Исторический снимок. Актуальные материалы доступны в [карте документации](../../README.md). Внутренние пути отражают состояние на момент сборки снимка.

# ВСЁ В ОДНОМ — полная документация Horror

> Собранный документ со всеми разделами лора, геймдизайна, персонажей, сцен, локаций и технической философии проекта.

---

## aaa\ADR.md

# Целевые границы

~~~text
Horror.Logic/
  <Feature>/                 правила, события, контракты
  Save/                      документы и миграции
src/
  framework/modules/         точка сборки приложения
  game/<feature>/            адаптеры, ресурсы, сцены
  ui/                        представления, ввод
test/src/                    контракты, регрессии, движок
~~~

## 01 · Сборки и вертикальные срезы
Контекст — Godot загружает скрипты по существующим путям. Решение — две сборки, разделение Bootstrap и Presentation по пространствам имён внутри Horror. Альтернатива — три сборки с переносом всех скриптов. Последствия — нет миграции сцен ради нового имени, направление зависимостей внутри Horror проверяем отдельно.
Как это упрощает добавление новой механики — правило и его тест независимы от Godot, адаптер располагается рядом с ресурсом.

## 02 · Композиция
Контекст — Services различает приложение и сцену. Решение — оставить два времени жизни, разрешать зависимости на границе дерева и передавать их чистым объектам в конструктор. Порядок отказа от Bootstrap.Instance — мосты меню, взаимодействия, фабрики противников, аудио. Альтернатива — новый DI-контейнер и вторая модель времени жизни. Последствия — существующие обращения нужно убирать по одному модулю. IEventBus для уведомлений, явные команды IGameRepo для запроса действия.
Как это упрощает добавление новой механики — новый обработчик подписывается на тип события, издатель остаётся прежним.

## 03 · Контент
Контекст — редактор уже понимает Resource. Решение — оставить каталоги .tres и проверять id при построении индекса. Указатели на сцены по возможности PackedScene, для ленивой загрузки — идентификатор каталога. Альтернатива — перенос всех ресурсов в JSON. Последствия — строковые значения на границах старых файлов требуют проверки до преобразования в доменные типы.
Как это упрощает добавление новой механики — новый тип оружия или двери задаётся данными.

## 04 · Сохранения
Контекст — существуют плоские v1 и чанки. Цель — общий кодек System.Text.Json с генерацией метаданных, проверкой целостности и миграциями до применения данных. Альтернатива — два файла с раздельной записью суммы и документа. Последствия — одна атомарная замена, старые версии требуют отдельных тестов. Контрольная сумма обнаруживает случайную порчу.
Как это упрощает добавление новой механики — ISaveChunkProvider отвечает только за свой фрагмент.

## 05 · Пакеты, тесты и анализ
Контекст — [локальные версии NuGet](BASELINE.txt). Решение — сохранить LogicBlocks 5.16.0 и Introspection 2.2.0 с их генераторами, GoDotTest 1.6.1 и Shouldly 4.3.0. Один тестовый раннер проверяет и сборку Logic, и Godot. Альтернатива — xUnit v3 и дублирование фикстур для движка. Ограничение — тесты требуют запуска Godot. Для быстродействия нужен отдельный процесс без движка. Использовать NetAnalyzers из SDK 10.0.405. Сторонние наборы правил оценивать отдельно по полезным находкам для Godot, особенно по владению узлами.
Как это упрощает добавление новой механики — одна команда выполняет проверки правил, контрактов и интеграции.

## 06 · Язык
Контекст — latest меняет поведение между SDK. Решение — C# 14 и net10.0 централизованно, проверка типов при сборке, обязательные partial для Godot. Альтернатива — копировать настройки в каждый проект. Последствия — обновление языка отдельно от обновления SDK.
Как это упрощает добавление новой механики — новый проект наследует правила сборки.

## Владение файлами сохранений

Меню и консоль читали данные через игровой адаптер. Чтение перенесено в Framework, контракты и кодек остаются в Logic. Отдельная сборка для одного адаптера увеличила бы число проектов. Фоновая работа использует только System.IO и кодек. Отмена удаления перемещает файлы в том же каталоге, после аварийного выхода могут остаться файлы .undo.

Как это упрощает добавление новой механики — новый провайдер сохраняет собственный блок данных без изменений в меню и коде отмены удаления.


---

## aaa\AUDIT.md

# Паспорт и аудит, 19.12.2026
[Исходные команды и пакеты](BASELINE.txt) · [Карта сцен](SCENES.md)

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


---

## aaa\JOURNAL.md

# Журнал (добавлять записи в конец)

## 2026-12-19 · База d199028

Цель — воспроизводимый старт. Гипотеза — инкрементальная сборка скрывает диагностику, а часть тестов меню отсутствует в отчёте. Эксперимент — Rebuild и подключение шести классов к TestClass. Измерение — 88 предупреждений, 183 → 213 обнаруженных тестов, 1 сбой ConfirmCancelBacks. Вывод — переход отмены зависел от обработчика UI. Перенос в контроллер дал 213/213. Следующий шаг — сверить изолированный импорт и сборку с локальной копией.

## 2026-12-19 · Завершение Godot

Цель — устранить 0xC0000005 при выходе. Гипотеза — финализатор массива вызывает godotsharp_array_destroy после отключения interop. Эксперимент — отдельно освободить результаты запросов и временные массивы, затем очистить реестр и ссылку на Bootstrap, убрать статические материалы, дождаться финализаторов только при выходе из приложения. Локальная GodotSharp 4.8.0 содержит IDisposable на нетипизированном Array, оператор Array<T> → Array возвращает поле обёртки. Использовать приведение только для собственных временных результатов.

Измерение — освобождения временных объектов оказалось недостаточно. После очистки остались две пары AudioStreamWAV / AudioStreamPlaybackWAV. Перенос голосов в меню и остановка при скрытии дали 5/5 чистых завершений с --verbose (420, 600, 300, 480, 900 кадров). Отдельный импорт без плагинов и запуск с системным хранилищем сертификатов прошли, 214/214, обе сборки и проверка формата успешны. Вывод — сбой в этой серии не воспроизводится. Конкретный экземпляр массива не установлен. Осталось предупреждение weapon_switch. Дальше — сравнить с графическим запуском, проверить команды паузы и сохранения.

## 2026-12-19 · Автозапуск и звук

Цель — сразу показать игру. Гипотеза — CanvasLayer заставки переживает скрытие Control. Эксперимент — две записи --write-movie по 150 кадров, 30 fps, 1080p на RTX 3070. В 1.67 с до правки видна заставка, после правки с 1.0 с видны уровень и HUD. В первом кадре остаётся вспышка меню. Исходная PCM дорожка имела сигнал лишь в кадрах 0–1. После добавления синтезированного weapon_switch сигнал в кадрах 11–21 (0.37–0.73 с), пик 4135/32768, без цифрового клиппинга. MP4 проверены через Video Understanding. Измерение времени кодирования не позволяет судить о frame pacing. Оба прогона без действий игрока, атаки и микс боя ещё не измерены. Следующий шаг — команда запуска без промежуточного кадра меню.

## 2026-12-19 · Сессия, звук и взаимодействие

Цель — не терять прогресс при паузе и загрузке. Гипотеза — повторное событие Starting очищает инвентарь после восстановления. Эксперимент — в Debug через --autostart --smoke-session проверить замок и карту, сохранить из паузы, очистить инвентарь, загрузить, проверять предмет ещё 60 кадров. Первая версия дала SMOKE FAIL Restored inventory lost the keycard. После удаления повторного события получен SMOKE PASS. Ресурсы звука экипировки оставались у голосов, пока Dispose не начал явно останавливать их и сбрасывать Stream.

Итог — 221/221, чистые Debug и Release, формат и изолированный импорт. 2 000 seed относятся к модели замка, не к полным прохождениям. 100 циклов паузы проверены в GameLogic. В сценарии движка нет сообщений о ресурсах при выходе. Тесты боевых сцен сообщают о недостающих enemy_death, enemy_head_hit, enemy_hurt. Следующий шаг — защитить целостность сохранений.

## Проверка сессии и границ модулей

Цель — проверить переходы и сохранность прогресса. Гипотеза — прямой вызов GameOver пропускает ошибки обработки смерти. Эксперимент — обнулить здоровье через Damage после загрузки, проверить паузу и возрождение. Измеряем результат по SMOKE PASS и отсутствию ошибок движка. Отдельно проверяем отмену чтения слотов, байты неизвестной версии и превью. Следующий шаг — сверить запуск из чистого индекса с локальной копией.
Итог — 253/253, Debug и Release без предупреждений, формат чистый. Оба смоука прошли после добавления hurt.wav. Чистый импорт прошёл с локальным кэшем NuGet. При локальном импорте HotReloadAssemblyWatcher дважды сообщил об ошибке таймера.


---

## aaa\MIGRATION.md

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
3. Открыть ресурсы в редакторе, сверить связи сцен и autoload. Обновлять настройки проекта через редактор. Сверить пути по [карте](SCENES.md).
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


---

## aaa\SCENES.md

# Прямые зависимости сцен на d199028 с локальными изменениями

Сцена | Скрипты и дочерние сцены
---|---
src/app/App.tscn | src/app/App.cs, src/game/Game.tscn
src/framework/Bootstrap.tscn | src/framework/Bootstrap.cs, src/framework/components/GameComponentManager.cs
src/game/enemy/Enemy.tscn | src/game/enemy/Enemy.cs, src/game/combat/Hitbox.cs
src/game/Game.tscn | src/game/Game.cs, src/game/World.tscn, src/ui/MainMenu.cs, src/ui/Hud.cs, src/ui/PauseMenu.cs, src/ui/GameOverMenu.cs
src/game/interaction/PickupItem.tscn | src/game/interaction/PickupItem.cs
src/game/interaction/SimpleInteractable.tscn | src/game/interaction/SimpleInteractable.cs
src/game/player/Player.tscn | src/game/Player.cs
src/game/World.tscn | src/game/World.cs, src/game/enemy/Enemy.tscn
src/Main.tscn | src/Main.cs
src/ui/MainMenu.tscn | src/ui/MainMenu.cs


---

## ADD_A_SYSTEM.md

# Adding a system

Recipes for extending the project. Each one is intentionally short, and none of
them requires editing the code of an existing system.

Read [`ARCHITECTURE.md`](ARCHITECTURE.md) first for the layer map.

---

## 1. A pure game rule (no engine types)

Put it in `Horror.Logic`. It is unit-testable without a scene.

1. Add a repository interface + implementation next to its peers:

```csharp
// Horror.Logic/Stamina/StaminaRepo.cs
public interface IStaminaRepo : IDisposable
{
  IReadOnlyValue<float> Value { get; }
  void Drain(float amount);
}
```

2. If it has behaviour with states, add a logic block, splitting each state into
   its own file (see `Horror.Logic/Enemies/EnemyLogic*`):

```csharp
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class StaminaLogic : LogicBlock<StaminaLogic.State>, IStaminaLogic
{
  public override Transition GetInitialState() => To<State.Fresh>();
  public class Data { /* tunables */ }
}
```

3. Declare inputs/outputs as nested `record struct`s
   (`StaminaLogic.Input.cs`, `StaminaLogic.Output.cs`).
4. Write the states in `StaminaLogic.State*.cs`.
5. Add a test in `test/src/StaminaLogicTest.cs` (copy the shape of
   `test/src/EnemyLogicTest.cs`).

## 2. An engine-side feature

Put nodes and components in `src/game`, and drive them from a logic block.

```csharp
public sealed class StaminaComponent : Component           // centralized pattern
{
  public StaminaComponent(Player player) : base(player) { }

  // Ready() runs from the base constructor, so read the owner through Owner.
  protected override void Ready()
  {
    var player = GetOwner<Player>();
    _repo = Bootstrap.Instance.Services.Get<IStaminaRepo>();
    SetPhysicsProcess(true);
  }

  protected override void PhysicsProcess(double delta) { /* … */ }
}
```

Register it from the node that owns it (`Player._Ready`) next to the other
components. Components are pumped by the single `ComponentManager`, so thousands
of them cost one set of engine callbacks.

## 3. Make it saveable

One file, one registration:

```csharp
// src/game/save/StaminaChunkProvider.cs
public sealed class StaminaChunkProvider : ISaveChunkProvider
{
  public string ChunkId => "stamina";
  public int Order => 70;                                  // pick a free slot
  public void Capture(SaveDocument document) => document.SetChunk(ChunkId, new StaminaSaveChunk { … });
  public void Restore(SaveDocument document) { … }
  public void ResetForNewGame() { … }
}
```

Add the chunk POCO to `Horror.Logic/Save/SaveDocument.cs`, then publish the provider
from the node that owns the state — no existing file changes:

```csharp
// in the node that owns the stamina, e.g. its _Ready
Bootstrap.Instance.Services.Contribute<ISaveChunkProvider>(new StaminaChunkProvider(_staminaRepo));
```

`Game` collects everything published (`Services.GetAll<ISaveChunkProvider>()`) and
orders it by `Order`, so publication order does not matter and `Game.cs` stays
untouched. `SaveDocument.CurrentVersion` and existing chunk ids stay untouched, so
old saves keep loading. The registered chunks are logged once per level load
(`Чанки сохранения: …`) — check that line if a new chunk does not seem to be saved.

## 4. Content (a level, an item, an objective)

Content is a `.tres` entry, not code.

* **Level** — add a `Level_XX.tscn` under `src/game/level/` and add a
  `LevelDefinition` entry to `LevelCatalog.tres` (a missing entry is fine: the
  `<id>.tscn` convention is the fallback).
* **Item** — add an `ItemDefinition` to `ItemCatalog.tres`, then place a
  `PickupItem.tscn` and set `ItemId`.
* **Objective** — add an `ObjectiveDefinition` to `ObjectiveCatalog.tres` with one
  rule: `RequiredItemId`, `RequiredEnemyKind` or `RequiredFlag`. Set
  `AutoActivate` to have it active from the start of a run. It completes itself
  from gameplay events.
* **Enemy kind** — register a `PackedScene` in `IEnemyFactory` (the default kind
  comes from `World.EnemyScene`) and set `enemy_type` metadata on a spawn marker.
* **Weapon** — add a `WeaponDefinition.tres` next to the others, then add it to the
  weapons array in `WeaponCatalog.tres`. Its `Melee` field is the profile used
  while it is equipped (a pistol whip, a bayonet), so a new firearm is one file.
* **Melee style** — a `MeleeDefinition.tres`: damage, reach, swing arc, windup and
  recovery, combo length and finisher, stamina cost, guard numbers. Reference it
  from a weapon's `Melee` or from `WeaponCatalog.Unarmed` (bare hands).
* **Hitbox** — a `Hitbox` area on the damageable body, on physics layer 6, with the
  zone it represents. See section 7.

## 5. A console command

Register it from the module that owns the feature; commands are grouped by module
in `helpme`:

```csharp
public override void RegisterCommands(GameConsole console, ModuleContext context)
  => console.RegisterCommand("stamina", args =>
  {
    if (context.Services.TryGet<IStaminaRepo>(out var stamina))
      context.Logger.Log($"Стало: {stamina!.Value.Value:0}");
  }, "stamina — показать выносливость");
```

Framework-wide commands live in `src/framework/modules/*`; gameplay commands in
`GameplayCommandModule`.

## 6. A framework module

Only when you add a new *global* subsystem (a new engine manager):

```csharp
public sealed class AnalyticsModule : GameModule
{
  public override string Name => "Аналитика";
  public override int Order => 45;                     // between Options and Save

  public override void RegisterServices(ModuleContext context)
  {
    var analytics = new AnalyticsManager(context.Logger);
    context.Services.RegisterApp(analytics);
  }

  public override void Dispose() { /* release manager */ }
}
```

Then add one line to `src/framework/modules/ModuleCatalog.cs`. That file is the
only boot-path list in the project.

## 7. A damageable body with hit zones

Anything implementing `IDamageable` can be hit; hits land on zones when the body
carries hitboxes:

1. Add `Hitbox` (`Area3D`, script `src/game/combat/Hitbox.cs`) nodes as children of
   the body and set `Zone` (`Body`, `Head` or `Limbs`).
2. Set each hitbox's **collision layer to 6** (bit value 32). Bullets and melee
   sweeps trace layers 1 and 6 only — the body capsule stays out of the way, so
   the zone is exact instead of guessed from how high the ray hit.
3. Put one `CollisionShape3D` inside each hitbox, placed on that part of the body.
4. Optional: `KnockbackMultiplier` and `StaggerMultiplier` tune how that zone
   reacts (head hits push less and ring the bell longer, by default).

A body without hitboxes is still hurtable — `Enemy.EnsureHitboxes` adds a body
hitbox mirroring the collision shape at spawn. Reacting to a hit (knockback,
flinch, stagger, death) is up to the body: see `Enemy.ApplyDamage`.

## 8. Sounds

`AudioManager.LoadStream` looks for `res://assets/audio/sfx/<name>.wav`, then
`.ogg`, then `.mp3`, and warns once per missing name — so an empty project simply
stays silent. Combat asks for `gunshot`, `shotgun`, `dry_fire`, `reload`,
`reload_end`, `weapon_switch`, `melee_swing`, `melee_heavy_swing`, `melee_hit`,
`hurt`, `parry`, `block`, `block_hit`, `no_stamina`, `enemy_hurt`,
`enemy_head_hit`, `enemy_death`. Drop files with those names in and they play;
nothing needs wiring.

---

## Checklist before calling it done

1. `dotnet build` — no errors.
2. `dotnet build -c Release` — the shipping configuration still compiles.
3. `godot --headless --run-tests --quit-on-finish` — no new failures.
4. Run the game and confirm the feature in the editor (`--autostart` jumps
   straight into a level). Use `trace on` in the console (F12) if you need
   per-frame detail — never leave unconditional per-frame `GD.Print`/`Trace`
   calls on a hot path.


---

## ARCHITECTURE.md

# Horror — architecture

A first-person horror game on Godot 4.8 + C# (.NET 10), built so that **adding a
system never means editing the systems that already exist**. This document
describes the layers, the boot path, the extension points, and the commands used
to verify a change.

## Layers

```mermaid
flowchart TB
  subgraph L["Horror.Logic — pure C#, no Godot"]
    LB["LogicBlocks<br/>App / Game / World / Player / Enemy / Weapon"]
    RP["Repositories<br/>Game / Player / World / Enemy / Inventory<br/>Interaction / Objective / Weapon"]
    BUS["IEventBus<br/>damage, pickups, kills, flags, level loads"]
    SAV["ISaveChunkProvider<br/>+ SaveSystem"]
    SES["ISessionFlags"]
  end

  subgraph F["src/framework — engine + global lifetime"]
    BOOT["Bootstrap (autoload)<br/>ModuleHost + ModuleCatalog"]
    SVC["Services<br/>app scope + scene scope + validation"]
    MOD["Modules: Logging, Scene, Input, Events, Audio,<br/>Content, Options, Save, Blackout, Console,<br/>Debug, GameplayCommands"]
    FW["Managers: SceneManager, SaveManager, OptionsStore,<br/>AudioManager, GameConsole, InputBindingStore,<br/>DebugPanel, BlackoutOverlay, ComponentManager"]
  end

  subgraph G["src/game — shells and content"]
    CTRL["Controllers: Game, World, Player, Enemy,<br/>PlayerProvider, SpawnDirector"]
    CMP["Components (central ComponentManager):<br/>movement, mouse look, camera FX, interaction, weapon"]
    INT["Interactables: PickupItem, SimpleInteractable"]
    CAT["Catalogs (.tres): LevelCatalog, ItemCatalog,<br/>ObjectiveCatalog, WeaponDefinition"]
    SAVE["Chunk providers: player, session, world,<br/>inventory, objectives, weapon"]
  end

  UI["src/ui — Hud, MainMenu, PauseMenu, SettingsPanel, GameOverMenu"]

  BOOT --> SVC
  MOD --> FW
  BOOT --> MOD
  CTRL --> CMP
  CTRL --> LB
  CTRL --> CAT
  CMP --> RP
  LB --> RP
  RP --> BUS
  SAVE --> SAV
  RP --> SAV
  LB --> SES
  UI --> RP
  UI --> BUS
```

* **`Horror.Logic`** (separate assembly) holds every decision: state machines,
  repositories, events, save orchestration. It has no Godot reference, so it is
  unit-testable without a scene.
* **`src/framework`** owns engine lifetime: the `Bootstrap` autoload, the service
  registry, the modules, and the managers that touch the engine.
* **`src/game`** holds the thin node shells that feed input into logic blocks and
  turn their outputs into engine side effects, plus all content.
* **`src/ui`** renders state that comes from repositories; it never reaches into
  gameplay nodes.

## Boot sequence

`Bootstrap` (autoload, `res://src/framework/Bootstrap.tscn`) is a composition root
and nothing more:

1. `_EnterTree`
   * build `ModuleHost` from `ModuleCatalog.CreateDefaults()`
   * `RegisterServices` for every module (create + register app-scoped services)
   * `Initialize` for every module (subscriptions, files, child nodes)
2. `_Ready`
   * `RegisterCommands` for every module (console surface)
   * `AutoAcceptQuit = false`, optional `--autostart` smoke path
3. `_Process` pumps `IGameModule.Process` (used by the debounced options save)
4. `_ExitTree` flushes and disposes modules in reverse order

Module order lives in one file: `src/framework/modules/ModuleCatalog.cs`.

### Module lifecycle

```csharp
public interface IGameModule : IDisposable
{
  string Name { get; }
  int Order { get; }                                   // smaller boots first
  void RegisterServices(ModuleContext context);        // create + register
  void Initialize(ModuleContext context);              // wire side effects
  void RegisterCommands(GameConsole console, ModuleContext context);
  void Process(double delta);
  void Dispose();                                       // reverse order
}
```

## Service scopes

`Services` implements `IServiceRegistry` with two scopes:

| Scope | Registered by | Cleared | Use for |
| --- | --- | --- | --- |
| **app** | `RegisterApp<T>` from a module | never | logging, audio, options, saves, event bus, catalogs |
| **scene** | `RegisterScene<T>` (alias `Register<T>`) from nodes | on `SceneManager.SceneChangeAccepted` | session repositories owned by `App`/`Game`/`World` |

`Get<T>`/`TryGet<T>` resolve **scene first, then app**. Dependencies can be
declared up front and checked once:

```csharp
services.Require<IGameRepo>();
services.Require<IPlayerRepo>();
services.Require<IWorldRepo>();
// later, once the scene is ready:
Bootstrap.Instance.ValidateServices();   // logs every missing name in one line
```

`App._EnterTree` declares the session requirements and `App._Ready` validates
them, so a forgotten registration shows up as a clear log line at startup instead
of an exception in the middle of a level.

## Event bus

`IEventBus` (app-scoped, `Bootstrap.Instance.Events`) is the decoupling point for
cross-system reactions. Events are plain structs with no engine types:
`LevelLoaded`, `PlayerDamaged`, `PlayerDied`, `EnemyDied`, `ItemPickedUp`,
`ItemRemoved`, `InteractionFocusChanged`, `ObjectiveChanged`, `FlagSet`.

```csharp
using var subscription = events.Subscribe<GameEvents.ItemPickedUp>(
  e => GD.Print($"picked up {e.ItemId}"));
events.Publish(new GameEvents.ItemPickedUp("battery", 1));
```

Two properties of the bus are load-bearing:

* **Publishing allocates nothing.** Handlers live in an immutable snapshot array
  that is replaced on subscribe/unsubscribe, so `Publish` never copies the list
  (`test/src/EventBusTest.cs:PublishingDoesNotAllocate` measures this directly).
  A subscriber may therefore subscribe or unsubscribe *while* an event is being
  delivered.
* **One bad subscriber cannot take down the rest.** Each handler call is isolated;
  the exception goes to `EventBus.OnHandlerError`, which `EventsModule` points at
  the game log at boot (the logic layer has no logger of its own, by rule 1). With
  no sink set it goes to `Console.Error`, so a failure is never silent.

## Saving

`SaveSystem` holds `ISaveChunkProvider`s and nothing else:

```csharp
public interface ISaveChunkProvider
{
  string ChunkId { get; }        // stable id inside the document ("player", …)
  int Order { get; }             // capture/restore order
  void Capture(SaveDocument document);
  void Restore(SaveDocument document);
  void ResetForNewGame();
}
```

A system that owns saveable state **publishes its own provider to the container**
and does not edit `Game`:

```csharp
// in the node that owns the state
Bootstrap.Instance.Services.Contribute<ISaveChunkProvider>(new WorldChunkProvider(this));
```

`Game` then fills the save system from everything published —
`services.GetAll<ISaveChunkProvider>()` — and orders it by each provider's `Order`,
so publication order does not matter. The six chunks in play are logged once per
level load (`Чанки сохранения: player, session, world, inventory, objectives,
weapon`), which is how a system silently dropping out of a save becomes visible.
`Services.Contribute`/`GetAll` exist for this: unlike `Register`, several
contributions of one type coexist and they are dropped with the scene.

Chunk ids and the document version are unchanged, so saves written before this
refactor still load (v1 legacy files are upgraded).

**Writes are atomic.** `SaveManager.Write` assembles the file at `<slot>.json.tmp`
and then moves it over the real name, so a crash, a full disk or a killed process
cannot leave a half-written slot where a good save used to be; `Delete` clears a
stray staging file too.

The `weapon` chunk stores the whole loadout: the current slot plus ammo per slot
(`WeaponSlotSaveChunk`). The old single-weapon fields are still written and read,
so a save from before the combat system loads with its weapon and ammo intact.

## Content catalogs

Content is data. `ContentModule` loads these and registers them app-scoped:

| Resource | Path | Read by |
| --- | --- | --- |
| `LevelCatalog` | `src/game/level/LevelCatalog.tres` | `World.ResolveLevelPath` |
| `ItemCatalog` | `src/game/items/ItemCatalog.tres` | `PickupItem`, `Hud` |
| `ObjectiveCatalog` | `src/game/objectives/ObjectiveCatalog.tres` | `Game.InstallObjectives` |
| `WeaponCatalog` | `src/game/weapons/WeaponCatalog.tres` | `ContentModule`, `WeaponComponent` |

`WeaponCatalog` is the player's loadout: an ordered list of `WeaponDefinition`s
(a firearm profile plus its melee profile) and the bare-hands `MeleeDefinition`
used as a fallback. Adding a weapon is a `.tres` and one array entry.

`World` also accepts a `LevelCatalog` export and falls back to the
`res://src/game/level/<id>.tscn` convention, so old level ids keep working.

Enemies are spawned by `SpawnDirector` from `enemy_spawn` markers; a marker may
carry `enemy_type` metadata to select a kind from `IEnemyFactory`, which defaults
to the scene exported on `World`.

### Enemy perception budget

An enemy does **not** trace a ray every physics frame. `PerceptionCadence`
(`Horror.Logic/Enemies`) decides when a sight sample is due (default 0.15 s, set by
`Enemy.SightSampleInterval`) and the view keeps using the last answer in between, so
the cost stops scaling with the frame rate. Two further guards:

* distance is recomputed every frame (nearly free, and the AI needs it for its
  ranges) but the ray is traced only for a player within `Enemy.SightRange` —
  default twice the detect range, so an enemy that has already noticed the player
  does not lose it exactly on the detect radius;
* every enemy starts its cadence at a different phase (from its instance id), so a
  room full of them does not trace all the rays on the same frame.

`PerceptionCadence` lives in the logic layer and is unit tested
(`test/src/PerceptionCadenceTest.cs`); `Enemy` only feeds it the frame delta and the
ray result.

## Combat

One system covers firearms and hand-to-hand, split along the usual line:

| Piece | Where | What it does |
| --- | --- | --- |
| `WeaponStats`, `MeleeStats` | `Horror.Logic/Combat/CombatTypes.cs` | All tuning: fire mode, spread, falloff, damage, combo, guard. |
| `Ballistics` | `Horror.Logic/Combat/Ballistics.cs` | The maths: spread and bloom, damage falloff, hit-zone multipliers, combo damage, knockback impulse. |
| `CombatRules` | `Horror.Logic/Combat/CombatRules.cs` | What an incoming hit does through a guard (block, parry, stamina). |
| `CombatLogic` | `Horror.Logic/Combat/CombatLogic*.cs` | States: `Idle`, `Firing`, `Reloading`, `Blocking`, `Staggered`, `Dead`, `Meleeing.Windup`/`Recovery`. |
| `CombatRepo` | `Horror.Logic/Combat/CombatRepo.cs` | Slots and per-slot ammo, bloom, stance. Registered by `Game`. |
| `WeaponComponent` | `src/game/weapons/WeaponComponent.cs` | The driver: reads input, feeds `CombatLogic`, fires `HitscanResolver`, drives viewmodel and events. |
| `HitscanResolver` | `src/game/combat/HitscanResolver.cs` | Traces pellets, sweeps melee arcs, applies the numbers `Ballistics` produced. |
| `Hitbox` | `src/game/combat/Hitbox.cs` | One hit zone (`Body`/`Head`/`Limbs`) on a damageable body. |
| `ImpactEffects`, `WeaponView` | `src/game/combat/` | Pooled flashes, marks, tracers and blood; the procedural viewmodel. |

Rules that matter when extending it:

* **Bullets resolve against hitboxes, not the body capsule.** `HitMask` is
  `1 (World) | 32 (layer 6, hitbox)`. Give a damageable scene `Hitbox` areas on
  layer 6; a scene without any gets a body hitbox added by `Enemy.EnsureHitboxes`,
  so custom enemies are hurtable out of the box.
* **One input stream drives the fight**: `CombatLogic.Input.Tick(delta,
  triggerHeld, stamina)` plus discrete inputs (`LightAttack`, `HeavyAttack`,
  `Reload`, `Aim`, `Block`, `EquipSlot`, `Stagger`, `Die`). Nothing reads input
  more than once, so combat is deterministic and testable without the engine.
* **One button, two meanings**: `secondary` aims with a firearm and raises the
  guard with a melee slot (a parry when it is raised in time). `melee`/`heavy`
  swing the current slot's melee profile; mashing light attacks chains the combo.
* **Every weapon carries a melee profile**, so a rifle butt or a pistol whip is
  the same system with different numbers.
* Combat talks through `IEventBus`: `ShotFired`, `HitLanded`, `EnemyDied`,
  `PlayerDamaged`, `WeaponChanged`, `ReloadStarted`, `ReloadFinished`. The HUD
  listens to those and never polls the weapon.

## Gameplay systems and where they live

| System | Logic | Repository / service | Shell |
| --- | --- | --- | --- |
| Player locomotion | `PlayerLogic` | `IPlayerRepo` | `Player` + components |
| Enemy AI | `EnemyLogic` (Idle → Alert → Chase → Search → Attack → Dead) | `IEnemyRepo` | `Enemy` |
| Damage | — | `IDamageable`, `DamageInfo` | `Player`, `Enemy`, `Hitbox` |
| Combat | `CombatLogic`, `Ballistics`, `CombatRules` | `ICombatRepo`, `IWeaponRepo` | `WeaponComponent`, `HitscanResolver`, `WeaponView` |
| Interaction | — | `IInteractionRepo` | `InteractionComponent`, `IInteractable` |
| Inventory | — | `IInventoryRepo` | `PickupItem`, `Hud` |
| Objectives / flags | — | `IObjectiveRepo`, `ISessionFlags` | `Hud`, `SimpleInteractable` |
| Level streaming | `WorldLogic` | `IWorldRepo` | `World`, `PlayerProvider` |
| App / game flow | `AppLogic`, `GameLogic` | `IAppRepo`, `IGameRepo` | `App`, `Game` |

## Verification

```bash
# compile everything (Debug includes the test suite)
dotnet build

# compile the shipping configuration (test/ is excluded)
dotnet build -c Release

# run the C# test suite headless
godot --headless --run-tests --quit-on-finish
```

Inside the editor: **F12** opens the developer console (`helpme` lists commands,
`debug_output on` enables logging, `trace on` enables per-frame tracing), **F1**
toggles the state/FPS overlay.

Diagnostics that helped find real bugs:

* `dotnet build` on a clean checkout — a `ProjectReference` into the git-ignored
  `_references/` folder used to break every fresh clone and CI run.
* `OptionsMenu` translated action names with `labels[action]`; adding a
  rebindable action without a label threw `KeyNotFoundException` at startup. It
  now falls back to the raw action name.


---

## CHANGELOG.md

# Changelog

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
- See [audit](aaa/AUDIT.md), [decisions](aaa/ADR.md) and [migration](aaa/MIGRATION.md).

## 2026-12-19 · Session and interaction

- Routed menu operations through session and application contracts. Loading a world no longer clears restored inventory.
- Released pooled audio streams on teardown and handled interrupted music fade-outs.
- Added persistent pickup and lock conditions and an in-engine regression scenario to CI.

## Исправления по аудиту игровой сессии

- Восстановление с откатом, контрольная точка текущего прохождения, проверка слотов и отмена удаления вместе с превью.
- Правила прохождения, инвентарь, бой, настройки и время жизни сервисов получили регрессионные проверки.
- Обычные переходы загружают PackedScene в фоне. Загрузка из сейва остаётся синхронной для отката.


---

## INTRO.md

# Вступление Horror

Вступление показывает тот же двор, что и главное меню. `BootIntro` проявляет фон и титры поверх сцены меню. После первого запуска карточка «PIPINSTALL0009» пропускается. Титр и янтарная линия затем плавно уступают место кнопкам, а движение фона продолжается. В режиме уменьшенного движения титр и линия проявляются на месте.

## Авторы и сторонние компоненты

- Фон `assets/ui/family_home.png` создан для меню по пользовательскому референсу частного дома.
- Шрифты Inter и Oswald поставляются по SIL Open Font License 1.1. Полные тексты находятся в assets/ui/fonts/Inter-license.txt и assets/ui/fonts/OFL.txt.
- Движок Godot распространяется по MIT. Сведения об атрибуции опубликованы на [официальной странице лицензии Godot](https://godotengine.org/license/).
- Эти сведения относятся к указанным компонентам. Лицензию самого проекта Horror определяет правообладатель.


---

## lore\README.md

# Лор и сюжет Horror

Рабочая папка для истории хоррор-триллера от первого лица. Файлы можно свободно дополнять. Подтверждённые идеи записаны отдельно от вопросов и вариантов, чтобы не потерять авторский замысел.

## С чего начать

- [Весь лор в одном файле](ВЕСЬ_ЛОР.md) — собранная версия всех разделов.

- [Основа истории](ОСНОВА.md) — жанр, герой, мир и тон.
- [Геймплейный дизайн](ГЕЙМПЛЕЙ.md) — психологический профиль, механика срыва, личный журнал, структура сюжета.
- [Мат и оскорбления в диалогах](МАТ_В_ДИАЛОГАХ.md) — использование нецензурной лексики как психологического инструмента, банк фраз, примеры сцен, правила применения.
- [Этапы сюжета](сюжет/ЭТАПЫ.md) — последовательность от дома до страшного события.
- [Сцены](сцены/СЦЕНЫ.md) — заготовки отдельных игровых эпизодов.
- [Персонажи](персонажи/ПЕРСОНАЖИ.md) — герой, мать и друг.
- [Локации](локации/ЛОКАЦИИ.md) — дом, путь к другу и будущий полуоткрытый мир.
- [Повороты и загадки](загадки/ПОВОРОТЫ.md) — открытые вопросы и место для будущих откровений.

## Как дополнять

Добавляй идею в ближайший раздел и помечай её как **основа**, **вариант** или **вопрос**. Когда сцена или персонаж разрастётся, можно создать отдельный файл в соответствующей папке и добавить ссылку в указатель. Изменения в истории удобно отражать также в этапах сюжета.


---

## lore\ВСЁ_В_ОДНОМ.md

# ВСЁ В ОДНОМ — полная документация Horror

> Собранный документ со всеми разделами лора, геймдизайна, персонажей, сцен, локаций и технической философии проекта.

---

## 1. Указатель лора (README)

# Лор и сюжет Horror

Рабочая папка для истории хоррор-триллера от первого лица. Файлы можно свободно дополнять. Подтверждённые идеи записаны отдельно от вопросов и вариантов, чтобы не потерять авторский замысел.

## С чего начать

- [Весь лор в одном файле](ВЕСЬ_ЛОР.md) — собранная версия всех разделов.
- [Основа истории](ОСНОВА.md) — жанр, герой, мир и тон.
- [Геймплейный дизайн](ГЕЙМПЛЕЙ.md) — психологический профиль, механика срыва, личный журнал, структура сюжета.
- [Мат и оскорбления в диалогах](МАТ_В_ДИАЛОГАХ.md) — использование нецензурной лексики как психологического инструмента, банк фраз, примеры сцен, правила применения.
- [Этапы сюжета](сюжет/ЭТАПЫ.md) — последовательность от дома до страшного события.
- [Сцены](сцены/СЦЕНЫ.md) — заготовки отдельных игровых эпизодов.
- [Персонажи](персонажи/ПЕРСОНАЖИ.md) — герой, мать и друг.
- [Локации](локации/ЛОКАЦИИ.md) — дом, путь к другу и будущий полуоткрытый мир.
- [Повороты и загадки](загадки/ПОВОРОТЫ.md) — открытые вопросы и место для будущих откровений.

## Как дополнять

Добавляй идею в ближайший раздел и помечай её как **основа**, **вариант** или **вопрос**. Когда сцена или персонаж разрастётся, можно создать отдельный файл в соответствующей папке и добавить ссылку в указатель. Изменения в истории удобно отражать также в этапах сюжета.


---

## lore\ГЕЙМПЛЕЙ.md

# Геймплейный дизайн

Этот документ собирает подтверждённые игровые механики и системы взаимодействия. Статусы (основа / вариант / вопрос) помогают отличать утверждённое от того, что ещё предстоит проработать.

## 1. Жанр и тон

**Подтверждено:**
* Жанр — психологический триллер от первого лица с социальным давлением, без классических монстров и скримеров.
* Главный страх — тотальное одиночество, обесценивание, выученная беспомощность и ощущение «я не хочу так жить».
* Цель — вызвать эмпатию к обычному парню через текст, звук, паузы и механики выбора, а не через дорогую графику.

**Открыто:**
* Природа угрозы (реальный человек, расстройство, семейная тайна, криминал).

---

## 2. Главный герой

**Подтверждено:**
* Возраст: 10–12 лет в прологе, 17–18 лет в основной игре.
* Максимально обычный, узнаваемый парень — не гений, не амбал, не карикатурный задрот.
* Находится под тихим постоянным психологическим давлением: буллинг, пассивная агрессия матери, обесценивание со стороны друга.

**Открыто:**
* Имя, точный возраст в каждом периоде, характер, цели, страхи, как изменился с детства.

---

## 3. Система психологического профиля (защитные механизмы)

**Статус:** основа

В начале игры (или органично в первых диалогах) определяется, как герой привык справляться со стрессом. Игрок выбирает не силу или ум, а реакцию:

| Вариант | Защитный механизм |
|---|---|
| «Я молчу» | Избегание |
| «Я отшучиваюсь» | Защитная ирония |
| «Я стараюсь угодить» | Угодничество |
| «Я виню себя» | Самообвинение |
| «Я злюсь» | Защитная агрессия |
| «Всё нормально» | Отрицание |
| «Я анализирую» | Интеллектуализация |

**Влияние профиля:**
* Доступные реплики в диалогах.
* Тон записей в личном журнале.

**Открыто:**
* Точный момент выбора профиля (начало игры или первые диалоги).
* Как именно профиль блокирует или открывает реплики.

---

## 4. Механика «Срыва» (ограничение агентства)

**Статус:** основа

Самая сильная механика игры. Игрок видит в диалоге «здоровый», правильный вариант ответа (например: «Мама, хватит меня контролировать»), но при нажатии:

1. Герой начинает запинаться. Текст на экране печатается с ошибками или зачеркивается.
2. Звучит учащённое сердцебиение, камера слегка дрожит.
3. NPC замечает слабость и бьёт ещё больнее: «Что ты бормочешь? Говори нормально или молчи».
4. «Здоровый» вариант исчезает. Игроку приходится выбирать из оставшихся унизительных вариантов (например: «Прости, я сейчас уберу»).

**Эффект:** мощнейшее чувство бессилия и эмпатии к герою.

**Открыто:**
* Первый конкретный диалог со срывом (мать или друг).
* Условия появления срыва и частота использования.

---

## 5. Личный журнал (в стиле The Last of Us)

**Статус:** основа

После ключевых сцен или выборов игра показывает страницу из тетради героя.

* Это не пересказ сюжета, а внутренний монолог, боль и попытки понять себя.
* Визуал: почерк меняется в зависимости от стресса (дрожащий, перечёркнутый, размазанный).
* Компенсирует простую графику — игрок «дорисовывает» эмоции в голове.

**Открыто:**
* Какие именно сцены сопровождаются записью.
* Как визуально связывать почерк с уровнем стресса.

---

## 6. Структура сюжета

**Статус:** основа

1. **Пролог (детство).** Мир глазами ребёнка. Всё выглядит благополучно, но сквозь детские игры просачиваются обрывки тревожных взрослых разговоров. Близкие говорят «мы любим тебя», но интонации и детали говорят об обратном.
2. **Переход.** Скачок во времени к 17–18 годам.
3. **Начало основной игры.** Бытовый, но напряжённый разговор с матерью на кухне. Выход во двор, обучение управлению.
4. **Эпизод со щенком.** Щенок убегает, герой идёт за ним и становится свидетелем чего-то странного или важного — первая трещина в иллюзии нормальности.
5. **Встреча с другом.** Казалось бы весёлое времяпрепровождение, но друг постоянно (даже «по-доброму») обесценивает чувства героя.
6. **Переломный момент.** Страшное или странное событие, меняющее восприятие всей «обычной жизни» и запускающее основной триллер.

**Открыто:**
* О чём именно были тревожные разговоры в детстве.
* Что именно видит или слышит герой, идя за щенком.
* Что именно является главным монстром / угрозой.
* Диалог с первым срывом.

---

## 7. Связанные материалы

* [Основа истории](ОСНОВА.md)
* [Этапы сюжета](сюжет/ЭТАПЫ.md)
* [Персонажи](персонажи/ПЕРСОНАЖИ.md)
* [Повороты и загадки](загадки/ПОВОРОТЫ.md)


---

## lore\загадки\ПОВОРОТЫ.md

# Повороты и загадки

## Разговоры в детстве

**Основа:** ребёнок слышит обрывки непонятных и немного тревожных разговоров, хотя внешне всё хорошо и близкие говорят, что любят его.

**Открыто:** кто и о чём говорит, что ребёнок понимает, имеют ли разговоры отношение к дальнейшим событиям и узнает ли игрок их смысл позднее.

## Щенок и находка

**Основа:** во время игры щенок убегает. Герой идёт за ним и что-то видит или слышит.

**Открыто:** куда убегает щенок, что именно замечает герой, связано ли это с другими загадками и когда происходит эта сцена относительно перехода во времени и встречи с другом.

## Первое открытие

**Основа:** герой узнаёт нечто важное до визита к другу.

**Открыто:** что именно, от кого или из чего он об этом узнаёт и к каким последствиям это приведёт.

## Страшное событие

**Основа:** после весёлого и обыденного начала происходит что-то страшное и странное.

**Открыто:** что случится, кто это увидит, что игрок будет знать в этот момент и как событие повлияет на героя.


## Первый «срыв»

**Статус:** вопрос

Игрок видит «здоровый» вариант ответа, но при нажатии герой запинается, текст зачеркивается, звучит сердцебиение, камера дрожит, а NPC замечает слабость и бьёт ещё больнее. Здоровый вариант исчезает, и игроку приходится выбирать унизительную реплику.

**Открыто:** конкретный диалог с первым срывом (мать или друг), условия появления и частота использования.
## Природа угрозы

**Направление:** приземлённый психологический триллер.

**Открыто:** источник угрозы, мотивы участников и степень неопределённости для игрока.

## Шаблон поворота

### Название

**Статус:** вариант / основа  
**Что узнаёт игрок:**  
**Когда и как:**  
**Что подводит к этому заранее:**  
**Как меняется цель героя:**  
**Открытые вопросы:**


---

## lore\локации\ДОМ_60М2_ПЛАН_BLENDER.md

# Дом героя · план 3D-локации на 60 м²

Одноэтажный частный дом семьи среднего достатка. Интерьер ухоженный и современный по бытовым меркам. Простые фасады, мебель из разных покупок, техника без показного дизайна и следы ежедневной жизни. Днём дом должен выглядеть привычным и безопасным. В сумерках знакомые предметы читаются по свету из кухни, звукам двора и силуэтам за стеклом.

Это рабочий план игровой локации. Размеры нужны для моделирования и проверки маршрутов.

## 1. Что берём из референсов

| Референс | Что использовать | Как адаптировать для дома |
| --- | --- | --- |
| Кухня с чайником и столом | Окно у обеденной зоны, чайник, хлеб, кружки, тёплая подвесная лампа | Матовые фасады цвета шалфея или тёплого серого, компактная плита, современный холодильник с несколькими магнитами, клетчатые шторы по краям окна |
| Комната с компьютером | Кровать рядом с учебным столом, игрушка на виду, полка с книгами | Один монитор, обычное настольное освещение, коробка с игрушками, школьные вещи. Компьютер и декор можно заменить вариантами для другого возраста |
| Спальня, гостиная и прихожая | Своя композиция у каждой комнаты, семейные фото, обувь и куртки у входа | Тканевый диван, плоский телевизор, недорогой модульный шкаф, зеркало и обувница. Одна старая вещь может пережить ремонт |
| Санузел и жилые комнаты | Компактная сантехника, естественное размещение мебели, стол для двоих или троих | Светлая плитка, стекло душевой, стиральная машина и текстиль. Потёртости локальные, например у дверной ручки или возле обувницы |
| Фасад из меню | Вертикальная обшивка, тёмные фронтоны, тёплое окно кухни и низкое крыльцо | Один этаж. Два фронтона над смежными стенами, между ними угловой вход под коротким свесом. Над жилыми окнами глухая обшивка. Кухня и вход узнаваемы со двора |

Во всём доме повторяются светлые стены, тёплое дерево среднего тона и тёмный металл в мелких деталях. Кухня получает мягкий зелёный акцент, гостиная — серо-бежевый текстиль, комната героя — один приглушённый цвет в постельном белье или коробках. Семейный характер лучше показывать вещами в использовании: ключи на блюдце, кружка рядом с чайником, резинка для волос у зеркала, игрушка у кровати.

## 2. Планировка по кадру меню

![Дом со стороны дорожки](../../../assets/ui/family_home.png)

**Главная привязка — крыльцо.** Стоя на дорожке лицом к двери, игрок видит слева два узких окна на уходящей в глубину стене, справа одно большое окно кухни. Входная дверь обращена к зрителю. Слева от неё спускается водосток, справа горит бра. Верхушки обоих фронтонов глухие. На втором уровне жилых помещений нет.

**Что принято для модели.** Угол между оконными стенами считаем прямым, дверь ставим на срезе под 45°. Ближнее узкое окно отдаём гостиной, дальнее — комнате героя. Это даёт ребёнку вид на яблоню, а из гостиной можно заметить движение у крыльца. За кухней размещаем санузел и спальню матери. Форма скрытых стен, назначение двух левых окон и точные размеры остаются проектными решениями. По одному перспективному кадру их нельзя установить однозначно.

### Вид сверху

План повёрнут относительно изображения. Стена с двумя окнами идёт слева сверху вниз, кухонная — по верхнему краю вправо. Камера меню смотрит с верхнего левого угла по диагонали в сторону дома. Разрывы с цифрами обозначают внутренние проходы.

```text
  камера ↘       фасад с кухонным окном
       крыльцо   ┌───────────┬──────[ К ]──────────┐
               ╱             │   стол и подвес     │
         вход ╱  прихожая    │       кухня         │
             │               │     рабочий ряд     │
             │               └── 1 ──┬─────────────┤
        [ Б ]│   гостиная       холл  2   санузел   │
             │               3       │             │
             ├───────────────┤       ├─────────────┤
             │               4       │             │
        [ Д ]│ комната героя │       5   спальня   │
             │               │       │    матери   │
             └───────────────┴───────┴────[ М ]────┘
                       задняя стена
```

Из входной двери игрок попадает в открытую прихожую на краю гостиной. Если пройти по диагонали мимо дивана, справа на плане откроется короткий холл. Из него можно повернуть к кухне или уйти в спальни. Так из двора через открытую дверь видны край ковра и тёплая стена, а кровати скрыты за поворотом.

### Размеры для черновой модели

**60 м² по внешнему контуру.** Взять прямоугольник 8,00 × 7,625 м площадью 61 м². От его верхнего левого угла отложить по обеим сторонам по √2 м (примерно 1,414 м) и соединить отметки. Срез убирает ровно 1 м², длина входной стены получается 2,00 м. Крыльцо вынесено наружу. При толщине наружных стен 0,25 м и перегородок 0,12 м сумма чистых площадей без порогов составляет **около 49,96 м²**. Прихожая учтена в гостиной.

Координаты ниже даны в метрах от воображаемого пересечения **внутренних** плоскостей двух оконных стен до среза. X растёт вправо, Y вниз по схеме. Внутренний прямоугольник 7,50 × 7,125 м. Внутренняя грань входной стены проходит между (0; 1,268) и (1,268; 0). Высоты измерять от чистого пола.

| Помещение | X от–до | Y от–до | Площадь, м² |
| --- | --- | --- | ---: |
| Гостиная с прихожей | 0–3,05 | 0–3,60 со срезом угла | 10,18 |
| Комната героя | 0–3,05 | 3,72–7,125 | 10,39 |
| Кухня | 3,17–7,50 | 0–2,25 | 9,74 |
| Санузел | 4,45–7,50 | 2,37–3,97 | 4,88 |
| Спальня матери | 4,45–7,50 | 4,09–7,125 | 9,26 |
| Холл | 3,17–4,33 | 2,37–7,125 | 5,52 |

### Окна и двери

| Метка | Расположение центра | Ширина × высота, м | Подоконник, м | Что видно снаружи |
| --- | --- | --- | ---: | --- |
| Б | Левая стена, Y = 2,43 | 1,20 × 1,35 | 0,90 | Две створки, светлая штора, растение, слабый свет настольной лампы |
| Д | Левая стена, Y = 5,48 | 1,20 × 1,35 | 0,90 | Такой же переплёт, растение, более тёмная комната |
| К | Верхняя стена, X = 5,20 | 2,75 × 1,55 | 0,75 | Широкое стекло, узкая правая створка, шторы в клетку, подвес, стул, полки и чайник |
| М | Задняя стена, X = 6,10 | 1,40 × 1,35 | 0,90 | Предложенное окно спальни вне ракурса меню |

Входная дверь 0,95 × 2,10 м по центру среза. Для первой проверки открывать внутрь к участку стены между входом и кухней. При высоте потолка 2,60 м над окнами остаётся 0,30–0,35 м. Не добавлять на две видимые стены окна холла, санузла или мансарды.

| № | Проход | Грань помещения и координата центра | Ширина в свету, м |
| --- | --- | --- | ---: |
| 1 | Холл → кухня | Нижняя стена кухни, X = 3,75 | 0,90 |
| 2 | Холл → санузел | Левая стена санузла, Y = 3,17 | 0,80 |
| 3 | Гостиная → холл | Правая стена гостиной, Y = 2,98 | 1,00 |
| 4 | Холл → комната героя | Правая стена комнаты, Y = 4,50 | 0,85 |
| 5 | Холл → спальня матери | Левая стена спальни, Y = 5,10 | 0,85 |

Проходы 1 и 3 оставить открытыми для света и голоса из кухни. Двери спален открывать внутрь комнат. В санузле проверить открывание к свободной стене. Высота внутренних проёмов 2,05 м. Холл шириной 1,16 м оставить без мебели. На пути от входа до кухни сохранить минимум 0,90 м между коллизиями.

Крыльцо шириной около 2,00 м и глубиной 1,20 м развернуть параллельно двери. Две широкие ступени, миска и потёртый мяч слева от них при взгляде с дорожки. Отражение бра попадает на мокрые плиты. Под левыми окнами низкие кусты, дальше яблоня и забор. Оставить у стены свободный проход для щенка.

### Расстановка и характер комнат

**Кухня.** Ориентир для всей расстановки — вид с дорожки. Сразу за стеклом поставить стол 1,05 × 0,60 м длинной стороной вдоль окна, ближе к его левой половине. Над столом подвес с тёплым непрозрачным плафоном, нижний край на высоте около 1,55 м. Два стула у торцов, спинку одного развернуть к стеклу. Между столом и рабочей поверхностью оставить 1,05 м. На противоположной стене за проёмом 1 собрать ряд глубиной 0,60 м от X = 4,35 до 7,45. По порядку разместить мойку, рабочую поверхность, плиту, узкую тумбу и холодильник. Открытые полки с банками и чайник должны попадать в просвет между шторами. При взгляде под углом правый простенок может не скрыть холодильник. Проверить луч от камеры через центр стекла до столешницы. При ракурсе 45° луч дойдёт до X ≈ 6,85 м на передней кромке столешницы. Если холодильник попадает за чайник, переставить его в начало ряда у прохода и проверить открывание дверцы. Место матери у столешницы проверить с порога и со двора.

**Гостиная и вход.** Переход от плитки к ламинату отделяет прихожую. Участок пола от двери до прохода 3 оставить свободным. Под ближним окном поставить низкий двухместный диван 1,70 × 0,80 м со спинкой ниже подоконника. Напротив на перегородке кухни закрепить телевизор. Лампу поставить у дальнего подлокотника. Крючки и ключницу разместить на глухом участке кухонной стены со стороны входа вне хода полотна. Проверить из игры, что куртки не закрывают ручку и выключатель.

**Комната героя.** Стол 1,15 × 0,58 м поставить под дальним узким окном, кровать 0,90 × 2,00 м вдоль задней стены, шкаф у перегородки гостиной ближе к окну. В центре сохранить квадрат 1,20 × 1,20 м для игры. Ребёнок видит с пола ветки яблони, у стола — забор и двор. Крупный монитор старшей версии сместить к краю стола, чтобы сохранить узнаваемый силуэт окна. Если герой вернётся сюда спустя годы, коробка с отломанной защёлкой переедет с пола на шкаф.

**Спальня матери.** Изголовье у стены санузла, кровать 1,40 × 2,00 м смещена вправо. До задней стены остаётся около 1,04 м. Под окном низкая корзина с бельём. Шкаф с раздвижными дверями у стены холла за зоной открывания двери. На тумбе книга с закладкой и зарядный кабель. Через дверь из холла видны край кровати и свет от заднего окна.

**Санузел.** Душ 0,90 × 0,90 м у правого торца, вдоль стены кухни — компактная раковина, узкая стиральная машина и унитаз. При выступе чаши 0,65 м остаётся 0,95 м до противоположной стены. Проверить открывание двери и люка машины по отдельности и вместе. Матовая плитка, белая сантехника, однотонные полотенца. Освещение от потолочного плафона и зеркала.

### Как проверить сходство до детализации

1. На черновой модели поставить камеру у дорожки вблизи биссектрисы угла. Подобрать расстояние и поворот до совпадения вертикалей углов, линии цоколя и двух коньков с фоном меню. Сначала сравнивать общий силуэт, затем размеры проёмов.
2. Наложить исходный кадр меню с половинной прозрачностью. В кадре слева направо должны читаться дальнее окно, ближнее окно, водосток, дверь, бра и кухонное окно. Если перспектива расходится, сначала проверить камеру. Ширину мебели и дверей сохранять в реальном масштабе.
3. Включить только подвес, подсветку столешницы, лампу гостиной и бра. Кухня самая яркая, ближнее окно мягче, дальнее темнее. Проверить, что видимые полки, растения и спинка стула принадлежат реальным предметам внутри дома.
4. Пройти обратный маршрут. От кухонного стола видны дорожка и двор, из комнаты героя — яблоня, с порога при выходе — ступени и миска справа. Ни одна перегородка не упирается в стекло. С обеих высот взгляда игрок узнаёт место, которое видел в меню.

## 3. Игровой маршрут и постановка

Маршрут ниже нужен для проверки пространства. Возраст героя в эпизоде с матерью и возвращение в тот же дом остаются открытыми по [описанию сцен](../сцены/СЦЕНЫ.md).

1. **Комната героя.** С точки старта видны игрушка или мяч, дверь и полоса света из холла. Простое взаимодействие с предметом учит осматриваться и подбирать вещи.
2. **Холл.** Кухню можно опознать по звуку посуды и свету в дверном проёме. Из детской виден свет на полу холла. Чтобы увидеть мать и стол, нужно выйти из комнаты и повернуть к кухне.
3. **Кухня.** Оставить игроку место у стола, где можно слушать мать и смотреть в окно на двор. Её лёгкое беспокойство можно передать короткой паузой в бытовом разговоре или взглядом в сторону калитки.
4. **Крыльцо и двор.** От двери читаются ступени, дорожка и калитка. Мяч у крыльца и свободный участок травы дают повод попробовать бег и простое взаимодействие. Если эпизод со щенком будет во дворе, угол дома даёт естественную точку, где щенок на мгновение скрывается из виду.
5. **Выход на улицу.** За калиткой достаточно обозначить край дороги и силуэты соседних домов. Так ясно, куда позднее продолжится путь к другу.

Для оценки масштаба поставить в Blender две камеры на высоте глаз примерно **1,32 м** и **1,65 м**. Это рабочие значения для прогона детской и старшей перспективы. Сравнить вид на столешницу, дверные ручки, щенка у ног и калитку. Перспективу проверить с тем же углом обзора, что в игре.

## 4. Сборка в Blender

| Этап | Что сделать | Критерий готовности |
| --- | --- | --- |
| 1. Черновая геометрия | Поставить единицы в метрах. Собрать пол, стены, перегородки, проёмы, крыльцо, дверные полотна и двор из простых форм. Поставить обе камеры | Из комнаты можно дойти до кухни и калитки. Мебель задана габаритами, двери открываются, углы и ширина прихожей проходят проверку |
| 2. Архитектура | Заменить черновые формы стенами с толщиной. Сделать оконные откосы, рамы, плинтусы, стыки фасада, кровлю, водосток и ступени | Фасад узнаётся по двум фронтонам, входу и кухонному окну. Нет видимых щелей между модулями и освещения сквозь непрозрачные стены |
| 3. Мебель | Сначала собрать кухонный стол, кухонные модули, кровати, диван и шкафы. Затем поставить мелкие бытовые предметы по комнатам | Габариты мебели правдоподобны, у стола можно отодвинуть стул, спальни выглядят по-разному |
| 4. Материалы | Подготовить переиспользуемую штукатурку, фасадную доску, ламинат, плитку, пластик и ткань. Контактные следы добавить у пола, ручек и дверей | Масштаб рисунка согласован между комнатами. Дерево, ткань и металл различаются по бликам даже при мягком свете |
| 5. Свет и звуковые позиции | Собрать обычный дневной свет и вариант сумерек с кухонной лампой. Разместить точки источников посуды, разговора, шагов у крыльца и звуков улицы | Днём дом уютный. В сумерках сохраняется читаемый путь. Голос из кухни можно локализовать по направлению |
| 6. Интерактив и экспорт | Разделить статические объекты, двери и предметы. Задать точки вращения на петлях. Экспортировать в Godot и назначить упрощённые коллизии | Масштаб совпадает. Игрок проходит маршрут с обеими высотами камеры. Двери, предметы и свет можно менять по отдельности |
| 7. Проверка качества | Сделать контрольные кадры и запись прохода. Перепроверить материалы, силуэты, свет, коллизии и стабильность кадра в игре | Можно пройти от комнаты до калитки без застревания. Игровые ориентиры читаются при дневном свете и вечером |

### Как организовать сцену

- Коллекции по назначению: оболочка, двери и окна, мебель по комнатам, двор, освещение и камеры. Детскую и старшую версии декора хранить отдельно, если сюжет вернётся к дому спустя годы.
- Повторять одинаковые окна, ручки, планки и плиты через связанные экземпляры. Доски обшивки показать геометрией у углов и проёмов, дальние участки собрать материалом.
- Камеры и свет для презентационных кадров хранить отдельно от геометрии для игры. Для игры подходят отдельные части `HouseShell.glb`, `HouseProps.glb` и `Yard.glb` в общем масштабе и с общей точкой привязки.
- Для дверей оставить локальную точку вращения на петле, для переносимых предметов — удобную точку привязки. Статическую геометрию и коллизии именовать так, чтобы видно было комнату и назначение объекта.
- Плоским стенам и полу достаточно простых коллизий. Для мебели важнее проверить реальные проходы, чем повторять геометрией ручки, дверцы и отдельные ножки.
- В Blender сделать по одному контрольному кадру с крыльца, из комнаты героя и с порога кухни. К обратной связи прикладывать скриншот черновой сцены сверху, чтобы изменения интерьера можно было соотнести с маршрутом.

## 5. В каком порядке тратить время

**Сначала** собрать дом, крыльцо и двор в правильном масштабе, серые габариты мебели, проходы и простую постановку света. **Затем** довести комнату героя, кухню и выход во двор. Именно их игрок увидит с близкого расстояния в первой последовательности. **После** заполнить гостиную, спальню матери и санузел, собрать вторую версию света и довести фасад со стороны калитки.

Первый результат для оценки — игровой проход от игрушки в комнате до кухонного стола и калитки. Для него важны высота взгляда, понятные двери, естественное освещение и повседневные предметы, которыми, кажется, только что пользовались.


---

## lore\локации\ДОМ_60М2_ПЛАН_ГРАФИКИ.md

# Родной дом. План улучшения графики и каталог бесплатных ассетов

Цель — приблизить игровой дом к [кадру главного меню](../../../assets/ui/family_home.png) при взгляде с дорожки и сохранить качество на высоте глаз ребёнка внутри. Исходный дом занимает 60 м² по внешнему контуру. Для следующей версии целимся примерно в 82 м², сохраняя пять помещений, два фронтона, угловой вход, два узких окна слева и широкое кухонное окно справа. Семья живёт здесь сейчас: дерево местами выцвело, на пороге есть следы обуви, кухня и санузел в рабочем состоянии. Тревога появляется через свет, звук и поведение знакомого пространства.

План относится к визуальному обновлению локации. Сценарий с матерью и щенком сюда не входит.

## Исходное состояние

Проверены [генератор Blender](../../../art/home/build.py), [сцена Godot](../../../src/game/level/home/FamilyHome.tscn), [параметры импорта](../../../src/game/level/home/FamilyHouse.glb.import) и игровые кадры у крыльца, кухни и детской из предыдущего прогона. Кадры фиксируют исходное качество, замеры производительности предстоит провести перед первым изменением.

| Зона | Что есть | Что менять первым |
| --- | --- | --- |
| Двор | Трава из треугольников на плоском основании, кроны и кусты набраны процедурной геометрией | Сохранить поверхность и коллизию. Заменить травинки группами из нескольких прототипов, совместить цвет почвы и травы. Доработать силуэт яблони в ракурсе меню |
| Фасад, крыша и дорожка | Основные формы читаются. Генератор создаёт текстуры цвета 512² и задаёт грубость числом. UV выбираются отдельно для каждой грани по её основной оси | Начать с пробного участка у двери и водостока. Проверить направление волокон на откосах и срезе фасада. Добавить PBR-карты и вариацию влажности |
| Кухня и детская | Расстановка работает из первого лица. На кадре кухни пересвечен плафон. Блики и фактура крупных поверхностей однородны | Снизить яркость плафона, настроить отдельный источник под ним. Добавить карты грубости и нормалей на столешницу, стену, пол и текстиль |
| Освещение | Процедурное небо, направленный свет, локальные лампы, SSAO, SSIL, свечение и обычный туман. Узла LightmapGI в сцене нет | Проверить мягкое заполнение от неба, контактные тени и локальный туман отдельными сравнениями |
| Экспорт | Дом и двор в одном GLB, дверь в отдельном. Импорт уже генерирует Mesh LOD. Генератор сцены перезаписывает TSCN | Отделить обновляемые модели и данные от настроек декалей, света и эффектов. Сохранить UID, коллизию, выход во двор и флаг двери |

## P0. Расширить дом и исправить фасад

### Черновой контур и планировка

Текущая версия тесная по оценке игрока. Сначала расширить геометрию и проверить её в игре, затем фиксировать размеры под новую развёртку, декали и световые карты. [План на 60 м²](ДОМ_60М2_ПЛАН_BLENDER.md) остаётся описанием исходной версии.

| Зона | Новый ориентир для черновой модели | Как проверить |
| --- | --- | --- |
| Контур | **9,40 × 8,80 м** до среза. Отложить **1,55 м** по каждой стороне угла и соединить отметки. Итоговая площадь **≈ 81,5 м²** без крыльца. Это рабочее предложение для проверки в игре | Сохранить один этаж, позицию входа относительно трёх окон и два фронтона. Сравнить силуэт при прежней высоте камеры и FOV |
| Прихожая и холл | Холл 1,35 м в свету. У двери площадка около 1,80 × 1,80 м, свободная от шкафа и дуги полотна. После расстановки мебели на основном маршруте сохранить минимум 1,10 м | Пройти от двери до кухни и детской. У входа развернуться, при открытом полотне вернуться с крыльца |
| Кухня | Увеличить глубину примерно с 2,25 до 3,15 м. Сохранить стол у правого широкого окна. Между рабочим рядом и стульями оставить 1,10–1,20 м в наиболее тесном месте | Обойти стол и пройти к мойке при отодвинутом стуле. С дорожки видны подвес, стол и полки |
| Гостиная и детская | Увеличить ширину левого крыла с 3,05 до примерно 3,60 м. Оставить свободный пол у игрушек, отодвинуть точку старта от кровати и шкафа | Из детской с высоты глаз 1,32 м легко увидеть выход. В гостиной можно пройти между диваном и столиком |
| Санузел и спальня матери | Увеличить глубину санузла примерно с 1,60 до 1,90 м. В спальне проверить проход вдоль кровати, у двери и открытого шкафа | Пройти к душу мимо раковины. В спальне разворот у кровати не упирается в мебель |

Размеры уточнить после выставления перегородок, мебели и коллизий. Ширину набрать смещением стен и переразметкой проходов. Размеры мебели, рост персонажа и высоту потолка сохранить для первого сравнения. Обновить проёмы, рамы, крышу, ступени, коллизии и точки маршрута вместе с новым контуром.

### Правки по приложенным кадрам

| Что видно в текущей модели | Что изменить по референсу меню |
| --- | --- |
| На обоих скатах вдоль наклонных кромок видны светлые зубцы. Над дверью тяжёлый выступ из планок и несколько пересекающихся линий в стыке крыши | Проверить пересечения геометрии кровли, фронтонных досок и подшивки. Закрыть торцы планкой, сделать непрерывный край свеса и аккуратную ендову. После устранения артефактов добавить читаемый рельеф рядов черепицы |
| Перед дверью две широкие плиты с резкими выступами по краям | Собрать компактное крыльцо с площадкой и двумя читаемыми ступенями. Верхняя площадка даёт место открыть дверь и отойти. Согласовать свесы досок, высоту ступеней и наклон коллизии |
| Кусты тянутся вдоль стен плотной полосой, трава темнеет отдельными треугольниками | Сгруппировать посадки пятнами. Оставить просветы у стен, открытый цоколь у ступеней и чистый край дорожки. Добавить отдельные низкие растения и почву между кустами |
| Окна выглядят тёмными проёмами с толстыми рамами. В кухонном окне главной деталью становится высокий светлый предмет | Уточнить ширину рам и глубину откосов. С контрольного ракурса расположить за стеклом подвес, край стола, чайник и полки. Холодильник сместить из центральной части окна. Добавить шторы по бокам и слабый блик стекла |
| Фасад в модели читается ровным серо-коричневым пятном, у бра и на дорожке мало световых акцентов | Добавить вариацию оттенка досок, тёплое пятно под бра и локальный мокрый блик на плитах. Оставить фасад темнее кухни, как в меню |

Первый кадр показывает модель сверху и в другом освещении. Для приёмки повторить ракурс меню на уровне глаз со стороны дорожки. Отдельно пройти новый дом в Godot с закрытой и открытой входной дверью. Этап завершён, когда тесные места устранены по результатам прохода, а крыша и фасад читаются без светлых зубцов, щелей и пересечений.

## Бесплатные ассеты с прямыми ссылками

Основной набор берём из CC0. Правила опубликованы в [лицензии Poly Haven](https://polyhaven.com/en/license) и [лицензии ambientCG](https://docs.ambientcg.com/license/). В таблице ссылки ведут на карточки с выбором формата и разрешения.

| Приоритет | Где скачать | Что взять для дома |
| --- | --- | --- |
| P0 | [Poly Haven · Grass Medium 01](https://polyhaven.com/a/grass_medium_01) | Получить несколько пучков для края дорожки. Есть сухая вариация цвета и карта прозрачности. Исходная сборка тяжёлая. В игру готовить отдельные лёгкие прототипы |
| P0 | [Poly Haven · Grass Medium 02](https://polyhaven.com/a/grass_medium_02), [Grass Bermuda 01](https://polyhaven.com/a/grass_bermuda_01) | Сравнить силуэты на высоте глаз. Выбрать низкую основу газона и второй тип для некошеных зон. Сухой вариант сделать из одной из карт базового набора |
| P0 | [Poly Haven · Wood Planks Grey](https://polyhaven.com/a/wood_planks_grey) | PBR-основа для вертикального фасада и забора. Сделать два варианта цвета из одного набора. Проверить, чтобы швы скана не пересекали геометрические стыки досок |
| P0 | [ambientCG · Paving Stones 036](https://ambientcg.com/view?id=PavingStones036) | Донор фактуры камня и мха для существующих плит. Сохранить крупный размер и раскладку плит из меню. Проверить повторяющиеся швы исходного скана перед переносом |
| P0 | [Poly Haven · Kloppenheim 04](https://polyhaven.com/a/kloppenheim_04), [Pine Picnic](https://polyhaven.com/a/pine_picnic) | Первый HDRI для холодного пасмурного вечера и тумана, второй для проверки при нейтральном дневном освещении. Начать с 2K EXR |
| P1 | [Poly Haven · Moss 01](https://polyhaven.com/a/moss_01) | Исходник для небольшой декали или карты маски у цоколя, стыков плит и водостока. Подготовить прозрачный край и карту грубости |
| P1 | [ambientCG · Plaster 001](https://ambientcg.com/view?id=Plaster001), [Planks 037 A](https://ambientcg.com/view?id=Planks037A) | Мелкая фактура крашеной стены и тёплый деревянный пол. Проверить размер рисунка в метрах |
| P1 | [ambientCG · Roofing Tiles 001](https://ambientcg.com/view?id=RoofingTiles001) | Сравнить рисунок с кровлей меню. Сохранить геометрию коньков и свесов. Использовать скан на скатах при совпадении масштаба |
| P2 | [Poly Haven · Wooden Table 02](https://polyhaven.com/a/wooden_table_02), [Side Table 01](https://polyhaven.com/a/side_table_01) | Возможная замена кухонному столу и тумбе. Перед импортом проверить высоту, силуэт в окне и ширину прохода |

На Fab использовать карточки из [каталога Quixel](https://www.fab.com/sellers/Quixel%20Megascans) с пометкой Free, скачиваемыми исходниками и подходящей лицензией. Для названий Wet Grass Clump, Peeling Paint и Moss Edge конкретные бесплатные карточки не подтверждены. Пакеты для Unreal не требуются для выполнения плана. По [Fab Standard License](https://www.fab.com/eula?lang=en) допустимо встраивать приобретённые ресурсы в распространяемую игру. Свободное распространение исходного ассета отдельно ограничено. Перед публикацией исходников проверять конкретную карточку, формат и лицензию.

Для каждого принятого ассета записать название, автора, карточку, лицензию на дату скачивания, исходное разрешение, локальное имя и внесённые изменения. Хранить исходники отдельно от игровых текстур. Для первой проверки брать 1K для растительности и 2K для фасада и дорожки. Повышать разрешение по сравнению кадров, если при приближении виден недостаток.

## План работ

### 0. Зафиксировать исходную картинку и утвердить расширение

- Сделать в игре кадры при одинаковых FOV и экспозиции. Точки съёмки — дорожка по ракурсу меню, ступени, кухня у окна и детская на высоте 1,32 м.
- Замерить на одном маршруте в Release среднее и 95-й процентиль времени кадра, время GPU, количество отрисовок и примитивов, память текстур и время первого входа. Записать платформу, GPU, разрешение и настройки масштабирования. Сначала использовать текущий ПК и 1080p. Ориентир для 60 FPS — 16,7 мс на кадр, окончательный бюджет зависит от выбранного целевого ПК.
- Разметить в Blender зону первого прохода. В кадр должны попасть крыльцо, две стены, дорожка, яблоня, окно кухни и участок газона.

Перед этапом 1 собрать расширенный дом из простой геометрии, проверить маршруты и сравнить фасад с меню. После утверждения перенести коллизии и точку старта, затем повторить кадры и замеры. Это отделит влияние новой планировки от изменений материалов и освещения.

### 1. Двор и подход к крыльцу

- Сохранить землю, наклонную коллизию ступеней и форму дорожки. Сделать три прототипа низких пучков и один сухой. Плотность задавать масками в Geometry Nodes: вдоль плит низко и разреженно, у забора плотнее, на ступенях и под домом ноль. Случайность зафиксировать seed. Использовать разный поворот и небольшой разброс масштаба, сажать пучки на поверхность без воздушных зазоров.
- Экспортировать отдельные прототипы и трансформы пакетов по участкам. В Godot сравнить MultiMesh по типу травы и участку с простыми пакетными мешами. Избежать единого MultiMesh на весь двор. Проверить alpha scissor или alpha hash на мерцание кромок, а тени оставить там, где они заметны в движении. [LOD и MultiMesh в Godot](https://docs.godotengine.org/en/4.8/tutorials/3d/mesh_lod.html).
- На главной яблоне сохранить крупные ветви. Крону собрать из небольших ориентированных групп листьев. Дальние деревья доводить после сравнения с фасадом. Мокрота читается локально в швах и колеях дорожки. Сделать основную поверхность шероховатой, а пятна после дождя более гладкими. Проверить отражение бра с уровня дорожки и с крыльца.

**Приёмка** — силуэты пучков различимы у ступеней, трава не пересекает проход, при движении не мерцает, плитка отражает тёплое пятно бра.

### 2. Материалы, декали и перенос карт

- В Blender сделать один пробный пролёт фасада вместе со скошенным входом, откосом и водостоком. На длинных досках направить UV вдоль волокон. На цоколе, штукатурке и переходных деталях сравнить проекцию по трём осям с обычной развёрткой. Проверить, чтобы смешивание проекций не разворачивало рисунок дерева вокруг углов и не удваивало стыки.
- Базовый пайплайн — CC0 PBR, маски и Blender. Если Substance Painter уже есть, использовать его на двери и пролёте фасада для масок грязи, полировки ручек и стёртых краёв. Designer нужен, только если требуется повторяемая параметризация семейства материалов. Скан с картами и Smart Material Painter — разные форматы. В Godot передавать итоговые карты. [Экспорт Substance Painter](https://experienceleague.adobe.com/en/docs/substance-3d-painter/using/export/export).
- В офлайн-сцене использовать мелкий displacement только на крупных планах. Для игры запечь трещины и волокна в tangent-space Normal, контактные детали в отдельную AO, цвет в Base Color без освещения. Крупный рельеф, который меняет силуэт, оставить геометрией. Height Mapping в Godot имитирует глубину и не тесселирует сетку. Оценить его на одном материале и убрать при артефактах в скользящем ракурсе. [Запекание в Cycles](https://docs.blender.org/manual/en/5.0/render/cycles/baking.html) · [Высота и PBR в Godot](https://docs.godotengine.org/en/4.8/tutorials/3d/standard_material_3d.html).
- Цвет и эмиссия в sRGB, Normal в формате OpenGL, AO/Roughness/Metallic в линейном пространстве. Упаковка ORM — R для AO, G для Roughness, B для Metallic. Проверить направление нормалей переносным источником и работу карт при смене света. Combined оставить для офлайн-сравнения и не использовать как Base Color.
- Добавить несколько проектируемых узлов Decal у цоколя, под водостоком и на нижней части забора. Ограничить размеры проектора и слои принимающих мешей, проверить обратную сторону стен и затухание вдали. У отслоившейся краски маска уместна, если отделка действительно крашеная. Если декаль постоянно нужна на одном месте, сравнить с запечённой маской на самом материале. [Decal в Godot 4.8](https://docs.godotengine.org/en/4.8/tutorials/3d/using_decals.html).

**Приёмка** — во время подхода к двери фактура сохраняет масштаб и ориентацию. Видимы разные степени влажности, вокруг порога и водостока заметны следы эксплуатации.

### 3. Свет от двора до детской

- Сделать контрольный кадр в Blender Cycles. Сравнить холодное рассеянное небо, слабый контровой Area Light и тёплый кухонный подвес. Держать экспозицию постоянной между вариантами. Объём для офлайн-кадра ограничить боксом во дворе. В игре начать с холодного неба, мягкого направленного заполнения и локальных ламп. Добиться читаемости тёплой кухни через стекло до добавления тумана.
- В Forward+ проверить тонкий локальный FogVolume вдоль забора и в дальнем углу двора. Оставить воздух в доме чистым на спокойном этапе. Обычный туман может служить облегчённым вариантом. Лучи настраивать прямыми источниками: LightmapGI и SSIL не дают непрямой подсветки объёмному туману. [Объёмный туман](https://docs.godotengine.org/en/4.8/tutorials/3d/volumetric_fog.html) · [Environment](https://docs.godotengine.org/en/4.8/classes/class_environment.html).
- Провести A/B LightmapGI против текущей сцены. Сделать неперекрывающийся UV2 у стен, пола и стационарной мебели. Пробами проверить игрока и полотно двери. У источника, который должен меняться по сценарию, оставить динамический прямой свет. Проверить отсутствие следа закрытой двери в запечённых тенях, а также засветку углов и окна в открытом и закрытом состоянии. Траву и отдельное дверное полотно оставить вне статического запекания. Проверить повторный импорт и сохранность ресурса световой карты. [Запекание LightmapGI](https://docs.godotengine.org/en/4.8/tutorials/3d/global_illumination/using_lightmap_gi.html).

### 4. Интерьер, цвет и эффект тревоги

- Кухня — тёплая столешница с полуматовым бликом, плафон с читаемой формой, нейтральные банки и ткань шторы, немного следов воды у мойки. Детская — матовый пол, нормали ткани на покрывале и разный блеск у пластика и дерева игрушек. Гостиную, спальню и санузел довести теми же материалами с местными вариациями после утверждения двух главных комнат.
- Сначала утвердить экспозицию и баланс белого. Для игры проверить спокойный нейтральный профиль и собственный лёгкий 3D LUT для SDR. Держать цвет тёплых ламп и различимость ручек, ступеней и игрушек в тени. [Цветокоррекция в Environment](https://docs.godotengine.org/en/4.8/classes/class_environment.html).
- На спокойном участке достаточно света у порога, слабых звуков дома и пустого участка двора. Мерцание при необходимости сделать коротким событием, а не постоянным свойством лампы. Лёгкую виньетку, хроматическую аберрацию и размытие проверять отдельно на одном тревожном моменте. Повседневный проход оставить резким. Пользовательские эффекты должны отключаться общим переключателем или соответствующими настройками.

### 5. Сборка и проверка сцены

- В генераторе оставить исходные материалы, координаты и экспорт. Для последующих правок разделить статическую оболочку, мебель, растительность и визуальные надстройки Godot. Настройки света и декалей вынести в подключаемую сцену, устойчивую к повторной генерации. Коллизии и дверь тестировать отдельно от визуальных вариантов.
- На текущем закрытом участке сохранить автоматический Mesh LOD и сначала проверить листву, траву и дальние деревья. Отдельный HLOD дома потребуется, когда улица откроет дальние планы. Даже упрощённый фасад должен сохранить два фронтона и силуэт окон. Ручные ступени LOD и дистанции подбирать по кадру и профилю, чтобы переходы не бросались в глаза. [Оптимизация 3D в Godot](https://docs.godotengine.org/en/4.8/tutorials/performance/optimizing_3d_performance.html).
- Повторить те же кадры и маршрут. Сравнить время кадра и память с исходным прогоном. Если туман, тени от травы или SSIL выводят кадр за бюджет, уменьшать их по одному с записью результата. На среднем профиле сохранить ключевые материалы, тёплое окно и силуэт дома. На высоком профиле можно добавить локальный объём и более плотную растительность.
- Собрать Debug и Release, проверить чистый импорт, пройти [маршрут локации](../../../art/home/walk.gd), открыть дверь, выйти, вернуться и проверить состояние двери после загрузки. Финальные кадры брать из Godot. Кадр Cycles сохранять как ориентир для художника.

## Первый результат для согласования

Один игровой кадр у крыльца и короткий проход с дорожки в кухню. В кадре должны работать вертикальная обшивка, влажная дорожка, низкая живая трава, свет бра и тёплое окно. К результату приложить четыре исходных и обновлённых кадра с одинаковых точек, замеры и перечень реально использованных ассетов с лицензиями. После этого распространять согласованные материалы и схему света на остальные комнаты.


---

## lore\локации\ЛОКАЦИИ.md

# Локации

## Дом героя

Частный дом — первая игровая локация и место детского пролога. Игрок воспринимает окружение с точки зрения ребёнка. В основной истории герой общается дома с матерью.

**Открыто:** планировка, окружение, доступные комнаты и интерактивные предметы; тот же ли это дом спустя годы и что в нём изменилось.

## Двор

Собственный двор у частного дома. Здесь герой начинает осваивать управление.

**Открыто:** планировка, окружение и обучающие действия.

## Путь к другу

Маршрут, по которому герой покидает дом и идёт на встречу. По дороге продолжается простое обучение управлению.

**Открыто:** расстояние, устройство района, время суток и события по дороге.

## Место встречи с другом

Герой приходит к другу и проводит с ним время.

**Открыто:** конкретное место, обстановка и занятия.

## Полуоткрытый мир

После первой локации мир станет шире.

**Открыто:** география, границы районов, порядок их открытия и возможности исследования.


---

## lore\МАТ_В_ДИАЛОГАХ.md

# Мат и оскорбления в диалогах

## Зачем это нужно

Нецензурная лексика и грубые оскорбления — это не просто "для реализма". Это **психологический инструмент**, который:

* Мгновенно показывает уровень токсичности среды.
* Демонстрирует эмоциональное состояние персонажей.
* Создаёт контраст, который усиливает напряжение.
* Делает диалоги живыми и узнаваемыми.

В реальных токсичных семьях и отношениях мат — это часть языка. Если его убрать, игра станет "стерильной" и нереалистичной. Но если его слишком много, он теряет силу.

---

## Правило максимального эффекта

Мат и грубые слова должны использоваться только при соблюдении **трёх условий**:

### 1. Только при полном срыве защиты

Персонаж использует грубое слово не для связки слов, а только тогда, когда его психологическая маска трескается.

**Пример:**

* ❌ Плохо: Мать постоянно матерится в каждом предложении (это становится нормой, теряет силу).
* ✅ Хорошо: Мать, которая обычно говорит сдержанно, вдруг срывается на одно грубое слово в момент пикового напряжения.

### 2. Тишина после удара

Сразу после грубого слова в диалоге должна быть пауза. Звук окружения (тики часов, шум холодильника) становится громче. Это заставляет игрока прочувствовать вес сказанного.

### 3. Никакого возврата

После такого слова диалог не может продолжиться в прежнем, "весёлом" или "бытовом" ключе. Атмосфера безвозвратно меняется.

---

## Банк реальных фраз (синтезировано из психологических форумов и Reddit)

### Категория 1: Пассивная агрессия матери

**Реальные паттерны:**

* "Я для тебя всё, а ты даже..."
* "Делай что хочешь. Мне всё равно."
* "Я не злюсь. Я просто разочарована."
* "Ну ничего, я привыкла, что обо мне никто не заботится."
* "Ладно, не буду тебя отвлекать. Иди, занимайся своими делами."
* "Ты мне жизнь всю вынес, а у тебя, видите ли, дела."
* "Я тут весь день на ногах. Для кого я стараюсь?"
* "Неблагодарный."
* "Ты же знаешь, что я для тебя делаю."
* "Может, я просто лишняя в твоей жизни?"

**С матом (в момент срыва):**

* "Ты меня слышишь, блядь?!"
* "Хватит сидеть за этим ёбаным компьютером!"
* "Ты мне всю жизнь вынес, сука!"
* "Да пошёл ты нахуй со своими делами!"
* "Я тебя, блядь, вырастила, а ты..."

### Категория 2: Обесценивание друга

**Реальные паттерны:**

* "Да ты просто накручиваешь."
* "Все через это проходят, не парься."
* "Может, ты слишком чувствительный?"
* "Ну, ты же знаешь, как я. Я не хотел обидеть."
* "Да ладно, не будь таким драматичным."
* "Хватит ныть."
* "Ты сам виноват, что так получилось."
* "Может, если бы ты был нормальным, к тебе бы не цеплялись."
* "Да забей, не парься."
* "Ты опять начинаешь?"

**С матом (в момент срыва):**

* "Да отъебись уже. Хватит ныть."
* "Ты меня заебал со своими проблемами."
* "Да пошёл ты со своей нытьёй."
* "Отвали от меня, блядь."
* "Мне похуй на твои проблемы."

### Категория 3: Самообвинение героя (внутренний монолог)

**Реальные паттерны:**

* "Наверное, я правда такой."
* "Может, если бы я был лучше..."
* "Я сам виноват, что так получилось."
* "Я не заслуживаю, чтобы мне помогали."
* "Все правы, а я просто ною."
* "Почему я не могу быть нормальным?"
* "Я опять всё испортил."
* "Я даже защититься не могу."
* "Может, они правы?"

## Примеры диалогов (полные сцены)

### Сцена 1: Разговор с матерью на кухне (первое проявление давления)

**Контекст:** Герой (17–18 лет) сидит за столом. Мать моет посуду. Она обычно говорит сдержанно, использует пассивную агрессию.

**Диалог:**

> **Мать:** (не оборачиваясь) "Я тут весь день на ногах. Для тебя же. А ты даже тарелку за собой не уберешь."
>
> **Игрок видит варианты:**
> 1. "Прости, мам, я сейчас помою" → *Угодничество*
> 2. *(Молча встать и взять тарелку)* → *Избегание*
> 3. ⚪ *[Недостаточно ресурса "Право на границы"]* "Мам, я не просил тебя это делать" → *Срыв*

**Если игрок выбирает вариант 3 (Срыв):**

> **Герой:** (запинаясь) "Я... ну, я думал, мы уже решили..."
>
> **Мать:** (долгая пауза, она медленно поворачивается. Её лицо не злое, а какое-то чужое, холодное) "Какие ещё дела? Ты мне жизнь всю **вынес**, а у него, видите ли, дела."
>
> *(Тишина. Слышно только, как капает вода из крана.)*
>
> **Мать:** (уже тише, но ледяным тоном) "Иди делай что хочешь. Мне всё равно."
>
> **Оставшиеся варианты для игрока:**
> 1. *(Молча встать и уйти в комнату)*
> 2. "Прости, мам. Я правда сейчас помою"

**Запись в журнале после выбора "Прости":**

> *"Она права. Я неблагодарный. Она готовит, убирает, работает. А я даже тарелку не могу помыть. Но почему каждый раз, когда я это делаю, мне кажется, что я делаю недостаточно? Может, если я буду стараться больше, она перестанет так говорить?"*

* "Я просто пустое место."

**С матом (в момент срыва в журнале):**

* "Я ненавижу себя за эту тишину."
* "Я хотел сказать им, чтобы они отъебались. Но я не смог."
* "Я опять промолчал, как тряпка."
* "Я даже не могу связать два слова, блядь."
* "Я просто ничтожество."

### Категория 4: Эмоциональное избегание

**Реальные паттерны:**

* "Да всё нормально."
* "Не парюсь."
* "Забей."
* "Мне не хочется об этом думать."
* "Давай лучше о чём-нибудь другом."
* "Я просто устал."
* "Не хочу об этом говорить."
* "Всё ок."
* "Да ладно, не так всё плохо."
* "Я не хочу это обсуждать."

### Категория 5: Газлайтинг (искажение реальности)

**Реальные паттерны:**

* "Я такого не говорила. Ты всё придумываешь."
* "Ты слишком чувствительный."
* "Это было в шутку, ты что, не понял?"
* "Никто тебя не обижал. Ты сам всё раздуваешь."
* "Ты вечно всё неправильно понимаешь."
* "Я просто забочусь о тебе, а ты..."
* "Может, это у тебя проблемы с головой?"

### Сцена 2: Разговор с другом (обесценивание чувств)

**Контекст:** Герой пытается рассказать другу, что его сегодня унизили в школе. Друг обычно отшучивается и говорит "забей".

**Диалог:**

> **Герой:** "Слушай, меня сегодня опять эти ребята встретили у магазина. Сумку выхватили."
>
> **Друг:** (не отрываясь от телефона) "Да брось ты. Подумаешь, сумка. Старая же была."
>
> **Герой:** "Дело не в сумке. Они меня толкали. Мне просто... тяжело каждый раз так выходить."
>
> **Друг:** (наконец смотрит на героя, искренне не понимая проблемы) "Слушай, ну не будь ты таким чувствительным. Все через это проходят. Просто не обращай внимания. Они отстанут, если увидят, что тебя это не задевает. Всё же нормально, жив-здоров, чего ты накручиваешь?"
>
> **Игрок видит варианты:**
> 1. "Да... Наверное, ты прав. Я просто накручиваю" → *Самообвинение*
> 2. "Ну да, ты прав. Забей" → *Отрицание*
> 3. ⚪ *[Недостаточно ресурса "Эмоциональная устойчивость"]* "Нет, послушай меня. Мне правда нужна помощь прямо сейчас" → *Срыв*

**Если игрок выбирает вариант 3 (Срыв):**

> **Герой:** (начинает говорить, но голос срывается) "Я... я просто хотел сказать, что... нет, забудь."
>
> **Друг:** (смеётся, хлопает по плечу) "Вот видишь! Ты и сам понимаешь, что раздуваешь из мухи слона. Хватит ныть, погнали лучше в приставку."
>
> **Оставшиеся варианты для игрока:**
> 1. *(Натянуто улыбнуться и согласиться играть)*
> 2. "Да, ты прав. Я просто устал"

**Запись в журнале:**

> *"Я хотел сказать ему, что мне нужна помощь. Я репетировал эту фразу всю дорогу до его дома. Но когда он посмотрел на меня, у меня в горле всё сжалось. Я снова извинился за то, чего не делал. Может, я правда слишком чувствительный? Может, если бы я был нормальным, они бы не смеялись?"*

* "Ты опять начинаешь свои теории заговора."
* "Я никогда так не говорила. Проверь свою память."
* "Ты просто ищешь повод обидеться."

### Категория 6: Угрозы abandonment (покидания)

**Реальные паттерны:**

* "Делай что хочешь. Уйди, если тебе тут не нравится."
* "Мне всё равно, что с тобой будет."
* "Я не обязана тебя терпеть."
* "Может, тебе лучше жить отдельно?"
* "Я устала от тебя."
* "Ты мне больше не нужен."
* "Найди себе другую мать."
* "Я не хочу тебя видеть."
* "Уйди и не возвращайся."
* "Мне без тебя будет лучше."


### Сцена 3: Момент срыва матери (редкое использование мата)

**Контекст:** Мать обычно использует пассивную агрессию. Но в этот момент она срывается. Это происходит редко, поэтому бьёт сильно.

**Диалог:**

> **Мать:** (обычным тоном) "Ты опять поздно лег. Опять будешь спать на уроках."
>
> **Герой:** "Мам, я готовился к экзамену..."
>
> **Мать:** (перебивает) "К какому экзамену? Ты даже не знаешь, чего хочешь от жизни. Сидишь за этим компьютером целыми днями."
>
> **Герой:** "Я не просто сижу, я..."
>
> **Мать:** (резко, повышая голос) "Ты меня слышишь, **блядь**?! Я с тобой разговариваю! Хватит сидеть за этим **ёбаным** компьютером!"
>
> *(Тишина. Слышно только тиканье часов.)*
>
> **Мать:** (тише, но ледяным тоном) "Извини. Я не хотела кричать. Просто я устала. Иди делай что хочешь."

**Эффект:** Одно грубое слово в конце фразы в 10 раз сильнее, чем если бы она кричала матом всю сцену. Контраст создаёт напряжение.

**Запись в журнале:**

> *"Она извинилась. Сказала, что не хотела кричать. Но я видел её лицо. Она не жалеет. Она просто знает, что я всё равно промолчу. Я всегда молчу."*

### Сцена 4: Друг срывается (токсичность выходит наружу)

**Контекст:** Друг обычно отшучивается. Но в этот момент герой настаивает на серьёзном разговоре.

**Диалог:**

> **Герой:** "Мне правда нужна помощь. Я не шучу."
>
> **Друг:** (перестаёт улыбаться, вздыхает, отводит взгляд) "Слушай, ты меня **заебал** со своими проблемами. Ты думаешь, только у тебя жизнь тяжёлая? Отвали уже со своей нытьёй."
>
> *(Друг отворачивается к экрану или телефону. Диалог обрывается.)*

**Эффект:** Игрок и герой получают пощёчину. Вся "дружба" оказалась условной: она существовала только до тех пор, пока герой был удобным и молчаливым.

**Запись в журнале:**

> *"Он сказал, что я его заебал. Я сидел и смотрел на него. Он не смотрел на меня. Я хотел сказать что-то. Но я просто встал и ушёл. Я не знаю, что делать. Я не знаю, кому можно рассказать. Может, никому?"*

### Сцена 5: Внутренний срыв героя в журнале

**Контекст:** Весь журнал героя ведётся в сдержанном тоне. Но после особенно унизительной сцены игрок открывает журнал.

**Запись:**

> *"Я сидел и слушал. Я кивал. Я сказал «прости», хотя не сделал ничего плохого. Я хотел закричать. Я хотел сказать им обоим, чтобы они просто **отъебались** от меня. Но я промолчал. Я снова промолчал. Я ненавижу себя за эту тишину."*

**Эффект:** Игрок видит, что внутри "хорошего, тихого парня" копится ярость, которую он не может выплеснуть наружу. Это делает персонажа живым, сложным и вызывает дикую эмпатию.


## Настройка в меню игры

В настройках игры добавляется чекбокс:

```
☐ Заменить нецензурную лексику
```

При включении этой опции все грубые слова заменяются на `***` или более мягкие аналоги.

---

## Психологический эффект

### 1. Контраст создаёт шок

Если мать обычно говорит спокойно, а потом срывается на мат — игрок чувствует: **что-то не так**. Это усиливает тревогу.

### 2. Мат показывает деградацию

Если герой в начале игры не использует мат, а к концу начинает писать его в журнале — игрок видит: **он сломался**. Это сильнее любой анимации.

### 3. Реалистичность среды

В реальных токсичных семьях мат — это часть языка. Если его убрать, игра станет "стерильной" и нереалистичной.

### 4. Редкость создаёт ценность

Если персонажи матерятся в каждой фразе, это просто шум. Но если персонаж, который всегда был сдержанным, вдруг срывается на одно-единственное грубое слово в момент пикового напряжения — это бьёт как обухом по голове.

---

## Правила использования (чек-лист)

### ✅ Уместно:

* Моменты срыва — когда персонаж теряет контроль.
* Токсичные отношения — когда друг или другие персонажи оскорбляют героя.
* Стрессовые ситуации — когда герой напуган или зол.
* Бытовые конфликты — когда люди спорят о мелочах и раздражаются.
* Внутренний монолог героя в журнале (если он в стрессе).

### ❌ Неуместно:

* Каждое предложение — это делает диалог дешёвым и нереалистичным.
* Спокойные разговоры — если мать всегда говорит матом, это теряет силу.
* Детские сцены — ребёнок не должен слышать мат от близких (или слышит его как что-то страшное).
* Внутренний монолог героя (если он не в стрессе) — это показывает его сдержанность.

**Главное правило:** Мат должен быть **редким, но точным**. Как соль в еде — если её слишком много, блюдо испорчено. Если её мало, но в нужном месте — вкус раскрывается.

---

## Дополнительные примеры фраз для разных ситуаций

### Мать в момент срыва:

* "Ты мне всю жизнь **вынес**, а у тебя, видите ли, дела."
* "Я тебя, **блядь**, вырастила, а ты..."
* "Хватит сидеть за этим **ёбаным** компьютером!"
* "Да пошёл ты нахуй со своими делами!"

### Друг в момент срыва:

* "Ты меня **заебал** со своими проблемами."
* "Да отъебись уже. Хватит ныть."
* "Отвали от меня, **блядь**."
* "Мне **похуй** на твои проблемы."

### Герой в журнале (в момент срыва):

* "Я хотел сказать им, чтобы они **отъебались**. Но я не смог."
* "Я даже не могу связать два слова, **блядь**."
* "Я опять промолчал, как тряпка."
* "Я ненавижу себя за эту тишину."

### Газлайтинг с матом:

* "Ты всё придумываешь, **блядь**. Я такого не говорила."
* "Хватит нести **хуйню**. Никто тебя не обижал."
* "Ты просто ищешь повод обидеться, **сука**."

---

## Заключение

Эта механика делает игру живой, узнаваемой и психологически точной. Она позволяет игроку почувствовать токсичность среды не через абстрактные описания, а через реальные слова, которые он слышит в диалогах.

Главное — использовать эту силу сдержанно и точно. Одно грубое слово в нужный момент сильнее, чем десять страниц мата.


---

## lore\ОСНОВА.md

# Основа истории

## Подтверждённые идеи

- Жанр — психологический триллер от первого лица с социальным давлением и приземлённой подачей, без классических монстров и скримеров.
- История начинается в детстве героя, когда ему примерно 10–12 лет. Он ходит по дому, играет с игрушками и занимается обычными детскими делами. Масштаб и точка зрения передают его возраст.
- Ребёнок слышит обрывки непонятных, слегка тревожных разговоров. При этом близкие говорят ему, что любят его, и внешне всё выглядит благополучно.
- После некоторого промежутка времени герою уже 17–18 лет. В этот период разворачиваются основная история и её развязка; дома он разговаривает с матерью.
- Первая локация — частный дом и собственный двор. Позднее игра выходит в более широкий полуоткрытый мир.
- В разговоре с матерью звучат бытовые темы и едва заметное беспокойство, похожее на обычные повседневные проблемы.
- Во дворе игрок осваивает управление. Простое обучение продолжается по пути к другу.
- Герой играет со щенком. Щенок убегает, герой идёт за ним и что-то видит или слышит. Содержание увиденного или услышанного пока не определено.
- Герой узнаёт или замечает нечто важное. После этого сюжет ведёт его из дома к другу, где они проводят время вместе.
- Начало создаёт ощущение обычной жизни. В общении есть весёлые и смешные моменты.
- Позже происходит нечто страшное и странное, меняющее восприятие происходящего.
- Отца сейчас нет в истории. Причина и обстоятельства не определены.

## Направление атмосферы

Привычный быт и отношения дают игроку время освоиться и привязаться к героям. Тревога нарастает через поведение людей, сомнения и детали окружения. Природа угрозы и её объяснение пока открыты.

## Вопросы

- Что именно герой узнаёт дома и почему это важно?
- Какова связь между этой находкой и визитом к другу?
- Какое событие нарушает ощущение безопасности?
- Где и когда разворачивается история?
- К какому возрастному периоду относятся разговор с матерью, обучение по дороге к другу и эпизод со щенком? Происходит ли эпизод до встречи с другом или после неё?
- Сколько лет герою в каждой части и сколько времени проходит между ними?
- Что означает услышанное в детстве и связано ли оно с основной историей?
- Как показать переход между периодами?
- Чего герой хочет в начале и как его цель меняется?

## Главный герой

Возраст: 10–12 лет в прологе, 17–18 лет в основной игре. Максимально обычный, узнаваемый парень — не гений, не амбал, не карикатурный задрот. Находится под тихим постоянным психологическим давлением: буллинг, пассивная агрессия матери, обесценивание со стороны друга.

**Открыто:** имя, точный возраст в каждом периоде, характер, цели, страхи, как изменился с детства.

## Связанные материалы

- [Геймплейный дизайн](ГЕЙМПЛЕЙ.md) — психологический профиль, механика срыва, личный журнал, структура сюжета.
- [Техническая философия](../ТЕХНИЧЕСКАЯ_ФИЛОСОФИЯ.md) — разделение логики и картинки, иллюзия ОС, анимации.


---

## lore\ПЕРЕЖИВАНИЯ_ГЕРОЯ.md

# 30 переживаний героя

> **Примечание для кодера:** Все переживания ниже написаны с учётом системы фильтра нецензурной лексики (`ProfanityFilter.cs`). Слова, выделенные **жирным**, при включённом фильтре заменяются на "***" или более мягкие аналоги. Переживания разбиты по категориям для удобства интеграции в разные сцены и концовки.

---

## Категория 1: Обесценивание чувств (после разговора с другом/матерью)

### Переживание №1

> *"Сегодня друг сказал: 'Да забей, не парься'. Я кивнул. Сказал 'ага'. А потом шёл домой и думал: почему мне так сложно забить? Почему я не могу просто не париться? Может, я правда какой-то не такой. Все же как-то справляются. А я сижу и ною."*

### Переживание №2

> *"Мама сказала, что я слишком чувствительный. Я хотел ответить, что это не чувствительность, это больно. Но я промолчал. Потому что если я скажу, она ответит: 'Вот видишь, опять ты начинаешь'. И будет права. В её мире. А в моём..."*

### Переживание №3

> *"Я рассказал ему, что меня сегодня толкнули у магазина. Он засмеялся. Сказал: 'Ну ты даёшь, опять вляпался'. Я тоже засмеялся. Потому что если не смеяться, то что тогда? Плакать? При нём? Нет уж. Лучше пусть думает, что мне пофиг."*

### Переживание №4

> *"Все говорят: 'Не обращай внимания'. Как будто это кнопка. Нажал — и не обращаешь. Как будто я специально думаю об этом по ночам. Как будто мне нравится чувствовать себя дерьмом."*

### Переживание №5

> *"Мать сказала: 'Все через это проходят'. Я не знаю, через что она проходила. Но я знаю, что мне сейчас плохо. И от этих слов не легче. От них вообще всегда только хуже."*

---

## Категория 2: Самообвинение и вина

### Переживание №6

> *"Я опять извинился. Хотя не сделал ничего плохого. Просто она вздохнула, и я сказал 'прости'. Почему я это делаю? Почему я всегда виноват, даже когда не знаю в чём?"*

### Переживание №7

> *"Может, они правы? Может, я правда ною? Может, если бы я был сильнее, мне бы не было так тошно? Я не знаю. Я просто знаю, что мне хреново. И что я сам виноват, что хреново."*

### Переживание №8

> *"Я посмотрел на себя в зеркало сегодня. Долго смотрел. Пытался понять, что во мне не так. Что делает меня таким... таким, что все хотят от меня отойти подальше. Не нашёл ответа. Но чувствую, что он где-то есть."*

### Переживание №9

> *"Мама сказала: 'Я для тебя всё, а ты...'. Она не закончила. Но я понял. Я неблагодарный. Я всё делаю не так. Я даже дышу не так, как надо. И самое страшное — я с ней согласен."*

### Переживание №10

> *"Я опять всё испортил. Не знаю, как именно. Просто чувствую. По тому, как на меня посмотрели. По тому, как замолчали. Я всегда это чувствую. За секунду до того, как мне скажут."*

## Категория 3: Одиночество и изоляция

### Переживание №11

> *"Я сижу в комнате. За дверью мать смотрит телевизор. Я слышу смех. Чужой смех. Мне хочется выйти и сесть рядом. Но я не выйду. Потому что если выйду, она спросит: 'Чего тебе?'. И я не знаю, что ответить. Что мне одиноко? Что мне страшно? Что я не знаю, кто я? Она не поймёт. Никто не поймёт."*

### Переживание №12

> *"У меня нет никого, кому можно позвонить в три часа ночи. Не потому что все спят. А потому что некому. Друг не возьмёт — он устал от меня. Мать не поймёт. А больше... больше и нет никого."*

### Переживание №13

> *"Я иду по улице. Вокруг люди. Они разговаривают, смеются. Я смотрю на них как на стекло. Я вижу их, но не чувствую, что я часть этого. Как будто я за стеной. И стена толстая. И я не знаю, как её пробить."*

### Переживание №14

> *"Сегодня в школе все над кем-то смеялись. Я тоже смеялся. Чтобы не стать тем, над кем смеются. Я стал частью стаи. На пять минут. А потом пошёл домой один. И снова стал никем."*

### Переживание №15

> *"Я иногда думаю: если я исчезну, кто заметит? Мать, наверное. Через день. Когда закончится еда. Друг — может быть. Через неделю. Когда не напишу первым. А больше... больше никто."*

---

## Категория 4: Срыв и ярость (с нецензурной лексикой)

### Переживание №16

> *"Я хотел **отъебаться**. Я хотел встать и сказать ей, чтобы она **отъебалась** от меня со своими советами, со своей заботой, со своим 'я для тебя всё'. Я хотел кричать. Но я сидел. И молчал. И кивал. Как всегда. Я ненавижу себя за это."*

### Переживание №17

> *"Они смеялись. Над мной. Прямо в лицо. А я стоял и улыбался. Улыбался, **блядь**. Как идиот. Потому что если не улыбаться, то что? Драться? Я не умею. Плакать? При них? Нет. Лучше уж улыбаться. Лучше уж быть клоуном, чем жертвой. Хотя разница, **хуй** её знает, какая."*

### Переживание №18

> *"Я **заебался**. Я просто **заебался**. Устал улыбаться, когда не хочу. Устал соглашаться, когда не согласен. Устал быть удобным. Но я не могу остановиться. Потому что если остановлюсь — что останется? Пустота? Страх? Я не знаю. Но это проще, чем разбираться."*

### Переживание №19

> *"Она сказала: 'Ты меня в могилу загонишь'. И я почувствовал... облегчение. Не вину. Облегчение. Потому что если я её в могилу загоню, то всё закончится. Этот кошмар закончится. Я чудовище за эту мысль. Но я её не отменяю."*

### Переживание №20

> *"Я разбил кружку. Просто так. Она стояла на столе, и я её разбил. Мать зашла, посмотрела, сказала: 'Ну ты даёшь'. И ушла. Я собрал осколки. Порезался. Кровь капала на пол. Я смотрел на неё и думал: вот она, настоящая. Всё остальное — **хуйня**."*



---

## lore\персонажи\ПЕРСОНАЖИ.md

# Персонажи

## Главный герой

**Основа:** в прологе герою примерно 10–12 лет. Спустя некоторое время ему 17–18 лет; в основной истории он разговаривает с матерью дома и затем идёт к другу.


Максимально обычный, узнаваемый парень — не гений, не амбал, не карикатурный задрот. Находится под тихим постоянным психологическим давлением: буллинг, пассивная агрессия матери, обесценивание со стороны друга.
**Открыто:** точный возраст в каждом периоде, имя, характер, повседневная жизнь, цели, страхи, отношения с близкими и то, как он изменился с детства.

## Мать
В её поведении заметно лёгкое беспокойство, похожее на обычные повседневные проблемы.

**Основа:** общается с героем дома в основной истории. Её участие в детских сценах и разговорах предстоит определить.

**Открыто:** имя, характер, тема разговора и отношения с сыном.

## Друг
Друг постоянно (даже «по-доброму») обесценивает чувства героя.

**Основа:** герой приходит к нему, они проводят время вместе. В начале их общение может быть весёлым.

**Открыто:** имя, характер, история дружбы и роль в дальнейшем сюжете.

## Щенок

**Основа:** герой играет со щенком, затем тот убегает, и герой следует за ним. Эпизод становится первой трещиной в иллюзии нормальности.
**Открыто:** чей это щенок, где происходит игра и что с ним случается дальше.

## Отец

Сейчас не участвует в истории. Причина отсутствия и его история не определены.


---

## lore\персонажи\С.md



---

## lore\сцены\СЦЕНЫ.md

# Сцены

## Пролог. Детство дома

**Статус:** основа  
**Время:** герою примерно 10–12 лет  
**Место:** дом  
**Участники:** герой и близкие; участники разговоров уточняются

Игрок ходит по дому с точки зрения ребёнка, играет с игрушками и занимается обычными детскими делами. Среди повседневной жизни герой слышит непонятные, немного тревожные разговоры. Близкие говорят ему, что любят его, и внешне всё хорошо.

**Открыто:** конкретные действия и игрушки, содержание разговоров, кто их ведёт и как завершается сцена.

## Переход к основной истории

**Статус:** основа  
**Время:** спустя неопределённый промежуток, герою 17–18 лет

Способ показать течение времени, изменения в жизни героя и связь двух периодов предстоит придумать.

## Начальная последовательность

Возраст героя и положение этих эпизодов относительно перехода во времени пока открыты.

### Бытовой разговор с матерью

В частном доме герой и мать разговаривают о повседневных делах. В её поведении присутствует лёгкое беспокойство, которое почти ни о чём не говорит и может выглядеть как обычная бытовая забота.

**Открыто:** тема разговора, детали поведения, действия игрока и возраст героя.

### Двор и дорога к другу

Герой выходит в собственный двор и осваивает управление. Простое обучение продолжается по дороге к другу.

**Открыто:** конкретные действия обучения, маршрут, возраст героя и события на пути.

### Игра со щенком

Герой играет со щенком. Тот убегает, и герой идёт за ним. По пути он что-то видит или слышит.

**Открыто:** чей щенок, где происходит игра, куда он убегает, что замечает герой и происходит ли эпизод до встречи с другом или после неё.

## Сцена 01. Разговор дома

**Статус:** основа  
**Место:** дом героя  
**Участники:** герой, мать

Ранее разговор с матерью предполагался в период, когда герою 17–18 лет. Возраст во время уточнённой сцены бытового разговора пока открыт.

## Сцена 02. Открытие

**Статус:** основа  
**Место и участники:** уточнить

Герой узнаёт или замечает нечто важное. Детали и последствия пока открыты.

## Сцена 03. Визит к другу

**Статус:** основа  
**Место:** у друга  
**Участники:** герой, друг

Друзья проводят время вместе. Здесь можно раскрыть их характеры через непринуждённое общение и совместные занятия.

## Сцена 04. Событие, меняющее тон

**Статус:** основа  
**Место и участники:** уточнить

Происходит нечто страшное и странное. Точные обстоятельства, действия игрока и последствия предстоит придумать.

## Шаблон новой сцены

### Название

**Статус:** вариант / основа  
**Место:**  
**Участники:**  
**Что происходит:**  
**Что делает игрок:**  
**Что узнаёт игрок:**  
**Последствия:**  
**Открытые вопросы:**


---

## lore\сюжет\ЭТАПЫ.md

# Этапы сюжета

Статусы помогают отличать установленную последовательность от деталей, которые ещё предстоит придумать.

## Пролог. Детство — основа

Герою примерно 10–12 лет. Игрок видит привычный дом глазами ребёнка, играет в игрушки и занимается повседневными делами. Среди этой обычной жизни слышны обрывки непонятных и слегка тревожных разговоров. Близкие говорят герою, что любят его, и внешне всё выглядит благополучно.

**Открыто:** точный возраст, содержание и участники разговоров, их значение, детские занятия и событие, завершающее пролог.

Связанные материалы: [сцена детства](../сцены/СЦЕНЫ.md#пролог-детство-дома), [тревожные разговоры](../загадки/ПОВОРОТЫ.md#разговоры-в-детстве).

## Переход во времени — основа

Проходит некоторое время. Герою становится 17–18 лет. В этом периоде разворачиваются основная история и её развязка.

**Открыто:** продолжительность промежутка, форма перехода и изменения в жизни героя.

## Начальная последовательность — основа

Её точное место относительно перехода во времени пока уточняется:

1. Герой находится в частном доме и разговаривает с матерью о бытовых вещах. В её поведении заметно лёгкое беспокойство, которое можно принять за обычные проблемы.
2. Герой выходит в собственный двор и начинает осваивать управление.
3. Простое обучение продолжается, пока он идёт к другу.
4. Герой играет со щенком. Тот убегает, герой следует за ним и что-то видит или слышит.

**Открыто:** возраст героя в этих эпизодах, порядок эпизода со щенком и встречи с другом, детали обучения, куда убегает щенок и что замечает герой.

Связанные материалы: [сцены](../сцены/СЦЕНЫ.md#начальная-последовательность), [щенок и находка](../загадки/ПОВОРОТЫ.md#щенок-и-находка).

## 1. Дома в 17–18 лет — основа

Бытовой, но напряжённый разговор с матерью на кухне. В её поведении заметно лёгкое беспокойство, похожее на обычные повседневные проблемы.

**Открыто:** тема разговора, отношения и первая цель игрока.

Связанные материалы: [сцена дома](../сцены/СЦЕНЫ.md#сцена-01-разговор-дома), [персонажи](../персонажи/ПЕРСОНАЖИ.md).

## 2. Эпизод со щенком — основа

Щенок убегает. Герой идёт за ним и становится свидетелем чего-то странного или важного — первая трещина в иллюзии нормальности.

**Открыто:** чей это щенок, куда он убегает, что именно видит или слышит герой, как это связано с дальнейшим открытием.

## 3. Герой узнаёт нечто важное — основа

Происходит открытие, которое станет частью дальнейшей истории.

**Открыто:** содержание открытия, его источник и реакция героя.

## 4. Дорога к другу — основа

Герой выходит из дома и направляется к другу.

**Открыто:** причина встречи, маршрут и то, что игрок увидит по пути.

## 5. Встреча с другом — основа

Друзья проводят время вместе. Общение выглядит естественным, весёлым и местами смешным. Друг постоянно (даже «по-доброму») обесценивает чувства героя.

**Открыто:** занятия, диалоги и место встречи.

## 6. Страшное и странное событие — основа

После спокойного начала происходит событие, которое меняет тон истории и запускает основной триллер.

**Открыто:** само событие, его последствия и связь с более ранним открытием.

## 7. Дальнейшая история — вопрос

Как герой действует после события и какие районы полуоткрытого мира становятся доступны?

---

Связанные материалы: [геймплейный дизайн](ГЕЙМПЛЕЙ.md) — психологический профиль, механика срыва, личный журнал.


---

## lore\ЭТАПЫ.md

# Этапы сюжета

Статусы помогают отличать установленную последовательность от деталей, которые ещё предстоит придумать.

## Пролог. Детство — основа

Герою примерно 10–12 лет. Игрок видит привычный дом глазами ребёнка, играет в игрушки и занимается повседневными делами. Среди этой обычной жизни слышны обрывки непонятных и слегка тревожных разговоров. Близкие говорят герою, что любят его, и внешне всё выглядит благополучно.

**Открыто:** точный возраст, содержание и участники разговоров, их значение, детские занятия и событие, завершающее пролог.

Связанные материалы: [сцена детства](../сцены/СЦЕНЫ.md#пролог-детство-дома), [тревожные разговоры](../загадки/ПОВОРОТЫ.md#разговоры-в-детстве).

## Переход во времени — основа

Проходит некоторое время. Герою становится 17–18 лет. В этом периоде разворачиваются основная история и её развязка.

**Открыто:** продолжительность промежутка, форма перехода и изменения в жизни героя.

## Начальная последовательность — основа

Её точное место относительно перехода во времени пока уточняется:

1. Герой находится в частном доме и разговаривает с матерью о бытовых вещах. В её поведении заметно лёгкое беспокойство, которое можно принять за обычные проблемы.
2. Герой выходит в собственный двор и начинает осваивать управление.
3. Простое обучение продолжается, пока он идёт к другу.
4. Герой играет со щенком. Тот убегает, герой следует за ним и что-то видит или слышит.

**Открыто:** возраст героя в этих эпизодах, порядок эпизода со щенком и встречи с другом, детали обучения, куда убегает щенок и что замечает герой.

Связанные материалы: [сцены](../сцены/СЦЕНЫ.md#начальная-последовательность), [щенок и находка](../загадки/ПОВОРОТЫ.md#щенок-и-находка).

## 1. Дома в 17–18 лет — основа

Бытовой, но напряжённый разговор с матерью на кухне. В её поведении заметно лёгкое беспокойство, похожее на обычные повседневные проблемы.

**Открыто:** тема разговора, отношения и первая цель игрока.

Связанные материалы: [сцена дома](../сцены/СЦЕНЫ.md#сцена-01-разговор-дома), [персонажи](../персонажи/ПЕРСОНАЖИ.md).

## 2. Эпизод со щенком — основа

Щенок убегает. Герой идёт за ним и становится свидетелем чего-то странного или важного — первая трещина в иллюзии нормальности.

**Открыто:** чей это щенок, куда он убегает, что именно видит или слышит герой, как это связано с дальнейшим открытием.

## 3. Герой узнаёт нечто важное — основа

Происходит открытие, которое станет частью дальнейшей истории.

**Открыто:** содержание открытия, его источник и реакция героя.

## 4. Дорога к другу — основа

Герой выходит из дома и направляется к другу.

**Открыто:** причина встречи, маршрут и то, что игрок увидит по пути.

## 5. Встреча с другом — основа

Друзья проводят время вместе. Общение выглядит естественным, весёлым и местами смешным. Друг постоянно (даже «по-доброму») обесценивает чувства героя.

**Открыто:** занятия, диалоги и место встречи.

## 6. Страшное и странное событие — основа

После спокойного начала происходит событие, которое меняет тон истории и запускает основной триллер.

**Открыто:** само событие, его последствия и связь с более ранним открытием.

## 7. Дальнейшая история — вопрос

Как герой действует после события и какие районы полуоткрытого мира становятся доступны?

---

Связанные материалы: [геймплейный дизайн](ГЕЙМПЛЕЙ.md) — психологический профиль, механика срыва, личный журнал.

---

## MENU.md

# Меню Horror

Главное меню и вступление показывают одноэтажный дом в сумерках. Для фасада использованы вертикальная обшивка, тёмные фронтоны и невысокое крыльцо из пользовательского референса. Кадр находится в `assets/ui/family_home.png`. Кухонное окно и отражение на мокрой дорожке дают тёплый акцент. Слабый параллакс и изменение яркости лампы работают в общем шейдере. Кнопка «Осмотреть двор» скрывает главное меню и позволяет приблизить кадр. Esc возвращает к меню.

Пауза и экран завершения используют те же шрифты, цвета и элементы управления. В паузе за меню остаётся приглушённая и размытая игровая сцена. Быстрое сохранение, загрузка и повтор с контрольной точки проходят через штатную логику сеанса.

## Настройки

Один экран доступен из главного меню и паузы. Поиск проходит по всем разделам. Менять значения можно сразу. Есть сброс раздела и сброс видимых настроек и клавиш.

- **Звук** управляет общим уровнем, фоном меню, музыкой, звуками игры, окружением и громкостью в паузе. Здесь же находятся ночной режим, отключение звука и звуки интерфейса.
- **Экран** содержит режим окна, V-Sync, частоту кадров, масштаб 3D-рендера, MSAA и настройки атласа теней.
- **Управление** содержит чувствительность и инверсию вертикального обзора. После выбора клавиши новое нажатие записывается в профиль, Esc отменяет ожидание.
- **Доступность** содержит угол обзора, покачивание и тряску камеры, видимость HUD, размер текста, контраст, прозрачность, уменьшенное движение и подписи звуков меню.
- **Игра** содержит параметры нового прохождения, вступление, автопаузу и настройки оформления меню.

`MenuSettingsStore` пишет настройки меню в `user://menu_settings.cfg`. `OptionsModule` сохраняет игровые настройки в `user://options.json`, а `InputBindingStore` хранит клавиши в `user://input_bindings.cfg`.

## Проверка

В Godot проверьте вступление, возврат из просмотра двора, поиск по настройкам, смену и сброс клавиши, открытие настроек из паузы и продолжение игры. Сборки Debug и Release и сценарий `--autostart --smoke-session` проверяют оставшиеся точки входа.


---

## PROCEDURAL_LOCATION_REFERENCE.md

# Генерация локаций Horror на C#

Референс по девяти исходникам из `D:/vs/projectt` и технический проект будущего генератора для Horror. Разделы «Исходник» описывают поведение прочитанного кода. Разделы «Для Horror» задают проектные решения и критерии проверки будущей реализации.

## Поток данных

```text
LevelId + seed + версия генератора + снимок профиля
  → граф зон, маршруты и обязательные точки
  → общее поле высот и веса биомов
  → площадки, коллизии и проверка проходимости
  → декор и необязательные объекты
  → план мира и неизменяемые данные чанков
  → публикация в сцену Godot
```

Начальная цель — одна ограниченная открытая хоррор-локация с безопасным входом, главной целью и обходным маршрутом. Для помещений с этажами, туннелями или навесами используются модульные сцены с коннекторами. Карта высот описывает только одну высоту на координату XZ.

## Девять файлов-референсов

### 1. Сборка игрового мира

[WinterWorldBuilder](/D:/vs/projectt/src/game/world/winter_world_builder.gd:34)

**Исходник.** В `_ready()` получает seed и данные загрузки из `GameSession`, подготавливает модель биомов, погоду и время суток. Создаёт окружение и рельеф, запускает запекание навигации, добавляет деревню и ориентиры, создаёт игрока, NPC, сундуки, опасности и врагов, затем включает стриминг декора. `collect_save_payload()` участвует в сохранении. Координаты сундуков, опасностей и святынь заданы в коде. Порядок вызовов ставит запрос запекания навигации перед добавлением деревни и ориентиров.

**Для Horror.** Чистый `LocationPlanner` возвращает `LocationPlan` с графом маршрутов, высотами, точками входа и списком размещений. Адаптер публикует только валидный план. Навигация получает актуальную геометрию обязательных препятствий, а сигнал готовности уровня приходит после подготовки коллизий входной зоны и навигации, если она нужна на входе. Установка UI, погоды, врагов и прогресса идёт через существующие владельцы этих систем. Ошибка генерации до публикации сохраняет текущий мир.

**Расширение.** Новая локация подключается через запись каталога и профиль, новая подсистема получает типизированные данные плана или событие готовности.

### 2. Зоны и высота поверхности

[BiomeLayoutModel](/D:/vs/projectt/src/core/world/biome_layout_model.gd:24)

**Исходник.** `setup(seed)` настраивает `FastNoiseLite`. `get_zone_at(x, z)` искривляет границы шумом и выбирает зону по положению относительно центра и периметра. В набор входят деревня, лес, руины, болото, поля, ущелье и внешняя зона. `get_height_at()` выравнивает центр, углубляет ущелье и уменьшает амплитуду холмов на болоте. `get_normal_at()` оценивает наклон конечными разностями. Через ту же модель доступны температура, ключ локализации зоны и квоты декора.

**Для Horror.** `BiomeField` возвращает доминирующий тип и веса соседних биомов, `HeightField` даёт высоту и уклон по мировым координатам. Для чистого слоя нужен управляемый C#-шум. Погодные параметры и плотность декора читаются из отдельных частей профиля. Площадки входа и зданий, дороги и зоны запрета получают явные маски, применяемые по фиксированному порядку. Визуальные переходы используют веса, правила проходимости — конкретные пороги уклона, высоты и ширины.

**Расширение.** Новый биом добавляется профилем весов, поверхностей и правил заселения. Контракты рельефа и стриминга сохраняются.

### 3. Меш рельефа и коллизии

[TerrainHeightMeshBuilder](/D:/vs/projectt/src/game/world/terrain_height_mesh_builder.gd:11)

**Исходник.** Обходит сетку 72 × 72 ячейки на участке ±220 м по X и Z. Для каждой ячейки записывает шесть вершин в `SurfaceTool`, запрашивает высоту, нормаль и цвет зоны. Из меша создаёт `MeshInstance3D` и треугольную коллизию под одним статическим телом. Высота и нормаль повторно вычисляются на общих вершинах соседних ячеек.

**Для Horror.** `TerrainMeshBuilder` создаёт индексированные буферы из общей сетки высот. Краевые вершины соседей получают одинаковые значения по глобальным индексам сетки, нормали вычисляются с каймой соседних выборок. Геометрия дальних чанков может использовать более редкую сетку, для стыков LOD нужен согласованный переход. Коллизия создаётся в ближнем поясе из фиксированной сетки и не меняется вместе с визуальным LOD. Генератор числовых буферов работает в фоне, публикация ресурсов и узлов Godot идёт в главном потоке в пределах бюджета.

**Расширение.** Новая поверхность получает профиль материала. Дополнительная детализация меша вводится без изменения планировщика маршрутов.

### 4. Стартовый участок и постройки

[VillageLayoutBuilder](/D:/vs/projectt/src/game/world/village_layout_builder.gd:15)

**Исходник.** Создаёт стартовый узел с костром, четырьмя домами на заданных координатах, башней, двумя воротами и жаровнями. Seed влияет на параметры моделей и небольшие повороты домов. Фонари стоят по кругу, сегменты частокола собираются в объединённый меш. Различия между seed сохраняют базовую планировку.

**Для Horror.** `SitePlanner` размещает шаблоны участков по правилам габаритов, уклона, входов, буферов и выхода к дороге. Шаблон задаёт границы, разъёмы проходов, точки появления и резерв для взаимодействий. Обязательные участки имеют гарантированный резервный шаблон. Сначала резервируются проходы и места для игровых объектов, затем выбираются варианты оформления. Для примера Horror подходят оригинальные участки вроде въезда на карантинную станцию, сторожки и узла электроснабжения.

**Расширение.** Новые помещения добавляются ресурсом шаблона и сценой с теми же коннекторами.

### 5. Ориентиры и точки интереса

[ZoneLandmarkBuilder](/D:/vs/projectt/src/game/world/zone_landmark_builder.gd:16)

**Исходник.** Шесть спецификаций задают ID, координаты, высоту и цвет свечения ориентиров. `build_landmarks()` уточняет Y по высоте рельефа и возвращает корневой узел и массив позиций для карты и компаса. Ветки сборки геометрии создают обелиск, башню, арку, алтарь, мельницу и ворота. Каждому объекту добавляются свет и цилиндрическая коллизия, которая может заполнить просвет арки.

**Для Horror.** `LandmarkPlanner` выдаёт типизированное размещение с устойчивым ID, назначением, поворотом, точками взаимодействия и геометрией занимаемой зоны. Каталог указывает, где ориентир допустим и должен ли быть заметен с маршрута. Проходимая арка получает коллизии опор и перемычки. Логика целей и карта читают общий реестр по ID. След обнаружения и состояние двери сохраняются в данных прохождения.

**Расширение.** Добавление нового ориентира сводится к записи каталога, сцене и правилам размещения.

### 6. Стриминг декора

[ChunkStreamer](/D:/vs/projectt/src/game/world/chunk_streamer.gd:25)

**Исходник.** Переводит позицию игрока в координаты чанка через floor, держит квадратное окно загрузки и больший радиус выгрузки. Умолчания конфигурации — чанк 56 м, радиусы 2 и 3, 3 мс на обработку очереди за кадр. `_spawn_chunk()` смешивает seed с координатами, выбирает биом по центру и распределяет до 64 точек Poisson с минимальным расстоянием 4,2 м внутри чанка. Деревья, камни и руины группируются через `MultiMesh`. Рельеф и основная геометрия живут отдельно. Стартовый вызов обновляет окно до первой привязки координат игрока, поэтому может использовать исходный сторожевой чанк. Очередь после перемещения сохраняет старые заявки, а проверка времени идёт после выполнения целого чанка.

**Для Horror.** `ChunkScheduler` хранит желаемое множество, очередь с приоритетом по расстоянию и идентификатор поколения мира. Координаты окна инициализируются по позиции спавна до запуска работ. При телепорте пересчитывается спрос, устаревшие работы отменяются и их результаты отбрасываются перед публикацией. Используются лимиты одновременных задач, буферов готовых чанков и времени интеграции за кадр. Тяжёлый чанк делится на публикацию коллизии, меша и партий декора. Состояние игрового объекта переживает выгрузку чанка.

**Расширение.** Дополнительные типы декора дают группы экземпляров и лимиты через данные. Код очереди остаётся общим.

### 7. Распределение точек

[PoissonDiskSampler](/D:/vs/projectt/src/core/world/poisson_disk_sampler.gd:10)

**Исходник.** Реализует алгоритм Бридсона с сеткой шагом `r / sqrt(2)`. Выбирает активную точку, пробует до 24 кандидатов в кольце `[r, 2r]`, проверяет квадрат соседних ячеек и завершает поиск при исчерпании активных точек или достижении лимита. Перемешивает результат, чтобы при использовании части точек избежать перекоса к месту старта. Начальная точка добавляется до проверки лимита. Межчанковая дистанция в стримере этой функцией не проверяется.

**Для Horror.** `PoissonSampler` получает seed, прямоугольник, расстояние, лимит и ограничение области. Проверяет конечность входов, размер сетки и случай с нулевым лимитом. Для ограниченного мира можно один раз сделать выборку по региону и разложить её по чанкам. Для потоковой версии подойдёт выбор кандидатов в глобальных ячейках с проверкой конфликтов в соседних ячейках по стабильному приоритету. Порядок загрузки чанков тогда не влияет на результат. Плотности и запреты для проходов, целей и уклона применяются до принятия кандидата.

**Расширение.** Новая группа объектов получает свои расстояния, квоты и ограничения размещения.

### 8. Контракт нативного генератора

[terrain_erosion.hpp](/D:/vs/projectt/native_cpp/include/droj/core/terrain_erosion.hpp:13)

**Исходник.** Объявляет карту высот с шириной, высотой и seed. Разделяет создание fBM, изменение поля эрозией, интерполяцию высоты и статическую генерацию Poisson. `ErosionParams` задаёт число капель, число шагов, инерцию, вместимость осадка, осаждение, размыв, испарение и гравитацию. Умолчания используют 2500 капель и до 32 шагов на каплю.

**Для Horror.** Контракты `HeightField`, `HeightNoiseSettings` и `HydraulicErosionSettings` принадлежат чистому C#. Генератор шумов, шаг эрозии и sampler имеют отдельные точки входа. Мутируемый буфер принадлежит одному владельцу во время расчёта, опубликованная карта доступна только для чтения. Конфигурация проверяется до выделения массивов. Долгие этапы принимают `CancellationToken`.

**Расширение.** Другой метод формирования высот заменяет отдельный этап. Адаптеры Godot получают прежний формат поля.

### 9. Алгоритмы нативного генератора

[terrain_erosion.cpp](/D:/vs/projectt/native_cpp/src/core/terrain_erosion.cpp:53)

**Исходник.** Хеширует узлы решётки, сглаживает координаты и интерполирует значение шума. fBM складывает октавы с падением амплитуды вдвое и увеличением частоты в 2,04 раза. Для эрозии XorShift64 задаёт начальные точки капель. Капля смешивает старое направление с отрицательным градиентом, сравнивает высоты и меняет четыре ближайших отсчёта по билинейным весам. Скорость зависит от перепада, вода испаряется, капля завершает работу по границе, малому градиенту или лимиту шагов. В файле отдельно реализован Poisson с удалением активной точки перестановкой с последней. Нативный код вызывается через `DrojNativeWorldServer`, а основной GDScript-меш использует `BiomeLayoutModel`.

**Для Horror.** Первый вариант использует нормализованный многомасштабный шум и явные площадки. Эрозия добавляется как отключаемый этап с фиксированным порядком капель и числовой политикой. Для пробной карты прогон выполняется на общем конечном поле, затем поле нарезается на чанки. Эрозия на независимых чанках способна создать швы и меняет результат на границе. Для крупных карт потребуется отдельная стратегия регионов и проверка границ. После эрозии площадки и проходы защищаются масками или восстанавливаются детерминированным ограниченным профилированием.

**Расширение.** Профили выбирают стоимость и характер обработки рельефа без отдельных нативных сборок.

## Предлагаемое место в Horror

| Слой | Контракты и обязанности |
| --- | --- |
| `Horror.Logic/World/Generation/` | `LocationRequest`, `LocationPlan`, `LocationPlanner`, `BiomeField`, `HeightField`, `TerrainMeshData`, `ChunkCoord`, `PlacementId`, планирование и валидация без Godot |
| `src/game/level/generation/` | Ресурсы профилей, их преобразование в доменные данные, создание ресурсов и узлов Godot, привязка размещений к каталогам сцен |
| `src/game/level/` | Существующий `LevelCatalog` получает способ открыть сцену-адаптер генерации и её профиль. Уровни, собранные вручную, продолжают открываться по своим записям |
| `src/game/World.cs` | Координация перехода и публикация готовности. Один владелец текущей сцены и отмены предыдущего перехода |
| `src/game/save/` | Подключение состояния процедурного мира через существующий `ISaveChunkProvider` |
| `test/src/` | Тесты генератора, регрессии переходов и смоук с тестовой сценой |

Имена будущих типов условны. Существующие точки интеграции доступны в [LevelCatalog.cs](/D:/vs/Horror/src/game/level/LevelCatalog.cs), [World.cs](/D:/vs/Horror/src/game/World.cs:252), [RunRules.cs](/D:/vs/Horror/Horror.Logic/Session/RunRules.cs) и [ISaveChunkProvider.cs](/D:/vs/Horror/Horror.Logic/Save/ISaveChunkProvider.cs).

### Детерминизм, валидация и сохранение

- Выводить независимые потоки случайности из `seed + version + domain + key`. Разделить маршруты, рельеф, ориентиры и декор. Зафиксировать алгоритм в коде и образцах тестов. Размещение обязательных объектов не должно сдвигаться при добавлении декоративной категории.
- Использовать стабильные ID размещений из ID локации и логического ключа или глобальной ячейки. Индекс по порядку инстанцирования меняется при подгрузке и для сейва непригоден.
- Проверять план до публикации. Вход, обязательные цели и выход доступны. Ключ находится на доступной стороне замка. Точки появления опираются на поверхность, не пересекаются с коллизией и не стоят в зоне риска вне заданных правил. Для обязательного обхода проверять связность графа и физическую ширину прохода.
- Ограничить число попыток перестроения. При невалидном seed выдавать причину и использовать проверенный запасной профиль только при создании нового мира. При загрузке существующего мира избегать молчаливой подмены плана.
- Сохранять `LevelId`, seed, версию генератора, идентификатор ревизии профиля и изменения игровых объектов по ID. Кеш мешей восстанавливается из плана. Для старых версий требуется генератор с сохранённой совместимостью или сохранённый план с миграцией.
- Восстановление поместить в две стадии. Сначала подготовка и проверка плана с текущим миром на экране. Затем применение готовых данных в рамках существующей операции восстановления. Ошибка и отмена не публикуют частичный мир и не подменяют активное прохождение.

### Бюджет и проверка

| Проверка | Условие приёмки |
| --- | --- |
| Повторяемость | Один seed, версия и профиль дают один канонический план. Смена порядка задач и чанков не меняет размещение. Сравнение на Windows и Linux проводится тестами |
| Швы | Соседи совпадают по вершинам и нормалям на общей границе. Переход LOD не создаёт щель. Raycast по краю находит поверхность |
| Проходимость | Пакет сидов проверяет маршруты, замки, проходы и размещение обязательных объектов. Каждый сбой сохраняет seed и причину |
| Стриминг | Быстрый обход, отрицательные координаты и телепорт не оставляют устаревшие чанки. Долгий обход проверяет стабильность памяти и числа нод |
| Сохранение | После выгрузки чанка и возврата или после перезапуска сохраняется состояние дверей, обнаруженных ориентиров и собранных предметов |
| Скорость | Измеряются время принятия плана, время до первого управления, p95/p99 основного кадра при движении, размеры очередей и пиковая память. Начальный ориентир для публикации чанков — 2–3 мс главного потока на кадр. Величина проверяется на целевом ПК |
| Игровой смоук | Запуск, вход на процедурную локацию, прохождение маршрута, возврат через границу чанка, сохранение, загрузка и выход. В Godot дополнительно проверяются кадры, коллизии и навигация |

### Порядок реализации

1. **Вертикальный срез.** Один профиль, конечная карта, предсказуемые высоты, вход, одна цель, выход, тестовая Godot-сцена. Проверить работу при обычной смене уровня Horror.
2. **Маршруты и контент.** Граф зон, площадки, коннекторы, несколько вариантов шаблонов, точки интереса и ограничения декора.
3. **Сохранение и потоковая загрузка.** Устойчивые ID, версионирование, отмена задач, публикация чанков по бюджету, проверки телепорта и восстановления.
4. **Качество поверхности и производительность.** Измерения на эталонном маршруте, дополнительные LOD, опциональная гидравлическая эрозия и настройка атмосферы по профилям.

## Расширенный проект генератора и графики

Для Horror подходит гибридная схема. Дизайнер задаёт узнаваемые места, композицию главного маршрута, точки напряжения и места передышки. Seed меняет связки между зонами, состояние участков, отдельные перекрытия, второстепенные ориентиры и декор. Общий профиль задаёт границы этих изменений. Так можно варьировать прохождение, сохраняя кадры, ради которых собиралась локация.

### Планировать маршрут до геометрии

| Этап | Результат | Ограничения |
| --- | --- | --- |
| Граф сценария | Вход, обязательные цели, запертые проходы, развилки, короткий путь назад и выход | Симуляция прогресса проверяет маршрут с учётом ключей и состояний дверей |
| Геометрия участков | Позиции площадок, входных коннекторов, вертикальные перепады и соединяющие коридоры | Проходы проверяются по ширине, высоте, уклону и радиусу разворота. Для этажей используются явные переходы |
| Слой композиции | Контрольные точки камеры, направления взгляда, силуэты, укрытия, зоны света и места появления врагов | Попадание ориентира в поле зрения и перекрытие объектами проверяются с контрольных точек. Важные детали получают читаемый фон |
| Поверхность | Макрорельеф, веса материалов, влажность, уклон и маски участков | Площадки, проходы и линии горизонта сохраняются после эрозии и детализации |
| Декор | Совместимые группы объектов, следы разрушения и случаи локального повторения мотивов | Плотность привязана к маскам среды и выразительности кадра. Декор не сужает обязательные проходы |
| Проверка | План, отчёт с причинами отклонённых кандидатов и набор ключевых видов | При ограниченном числе попыток сохраняется seed и причина. Резервный вариант проходит те же инварианты |

Для наружных участков используем поле высот и размещаем на нём модульные сцены. Для плотных интерьеров используем каталог комнат и переходов с габаритами, типами дверей, ориентацией, правилами стыка и навигационными входами. Wave Function Collapse можно применять локально для повторяемых панелей и декоративных комбинаций после резервирования проходов. Проходимость сохраняет отдельная проверка состояния маршрута.

В графе целей нужна проверка достижимости по состояниям `(участок, доступы, состояние препятствий)`. BFS по комнатам не обнаружит ключ за собственной дверью. Для первого среза достаточно ограничить число ключей и состояний. Позже симулятор дополнительно проверяет обязательные возвраты, допустимые падения и возможность восстановиться после загрузки на середине маршрута.

**Как это упрощает добавление новой механики** — режим задаёт собственные правила графа, а новый тип комнаты добавляется сценой с коннекторами и правилами размещения.

### Графика по слоям

В текущем `project.godot` указан Forward Plus. Берём его за основной профиль ПК и проверяем настройки в установленной Godot 4.8 .NET. Генератор, сборка сцен и управление ресурсами остаются на C#. Для материалов используются ресурсы Godot. Если нужен собственный GPU-шейдер, он пишется на языке шейдеров Godot как графический ресурс, который настраивает C#.

| Слой | Предлагаемая реализация |
| --- | --- |
| Геометрия | Значимый силуэт и масштаб сначала задают архитектурные модули. Использовать набор совместимых стен, дверей, лестниц, пропсов и элементов разрушения. Переход рельефа к фундаменту закрывать геометрией или маской примыкания. Показывать разные степени износа через материал и декали |
| PBR | Материалу задать albedo, roughness, normal и при необходимости AO или metallic. Цветовые текстуры интерпретировать как цвет, карты свойств как данные. Смешивать несколько поверхностей по уклону, влаге и маскам размещения. На крупных плоскостях совмещать макровариацию с детальным normal. Использовать трипланарное отображение выборочно, где заметны растянутые UV |
| Свет | У каждого ключевого кадра есть видимый или понятный источник света. Приоритет — силуэт врага, форма прохода и видимость интерактивного объекта. Для фиксированных цельных зон рассмотреть запечённый свет. При перестановке секций на лету сравнить динамическое освещение с SDFGI на эталонной сцене. Запекание модульных сцен отдельно проверять на стыках. Отражения в мокрых зонах проверять с локальными зондами и SSR по отдельности |
| Атмосфера | Дальний туман передаёт глубину, локальные объёмы выделяют участки с паром и пылью. Проверять, что фонарь и аварийные лампы сохраняют форму в движении. Профиль определяет плотность, цвет, дистанции и ограничение теневых источников для тумана. Частицы и декали имеют дистанции отключения |
| Постобработка | Один базовый цветовой профиль на локацию с переходами между зонами. Подобрать экспозицию, тональную компрессию и умеренный glow по контрольным кадрам. Сравнить нативное разрешение с TAA и отдельный режим апскейлинга. В режиме FSR 2.2 временное сглаживание выполняет сам апскейлер. Проверять шлейфы на проводах, листве и решётках при движении камеры |
| Видимость | Декор группируется по чанку и типу меша в `MultiMesh`. Границы групп должны соответствовать реальному объёму. Для дальних фасадов и плотных скоплений декора использовать отдельную упрощённую геометрию. Окклюзия помогает в помещениях и за крупными стенами. Интерактивные объекты сохраняют собственный жизненный цикл |

Шейдер и свет должны поддерживать выбранную композицию. Для пробной локации берём три кадра от первого лица. На входе силуэт станции виден через дальний туман. У служебного прохода холодное освещение и влажный бетон выделяют дверь и следы. После цели аварийный свет меняет знакомый маршрут, сохраняя ориентир для возвращения. Для каждого кадра задать контрольную позу камеры, световой профиль и видимые ориентиры. Так изменения генератора можно сравнивать визуально между коммитами.

**Как это упрощает добавление новой механики** — протечка, отключение питания или заражённая зона меняют локальные профили поверхностей, света и атмосферы через данные зоны.

### C# 14 и .NET 10 по месту

| Возможность | Где окупается | Проверка |
| --- | --- | --- |
| `readonly record struct`, `required`, `init` | `ChunkCoord`, `PlacementId`, описание входа и короткие значения в очередях. Обязательные поля профиля задаются при создании | Крупные поля высот держать в буферах с явным владельцем. `required` дополняется валидацией диапазонов и ссылок |
| `Span<T>`, `ReadOnlySpan<T>` и новые преобразования C# 14 | Синхронно заполнять последовательные строки карты высот, индексы меша и рабочие окна эрозии, передавая срезы без копирования | Через очередь и `await` передавать владельца буфера или `ReadOnlyMemory<T>`. Доступ к `Span<T>` ограничивать этапом вычислений |
| `ArrayPool<T>` | Переиспользовать временные крупные буферы нормалей, весов, карт расстояний и фаз эрозии | Сравнить с обычным массивом через BenchmarkDotNet. Возвращать буфер после завершения всех читателей, в том числе при отмене |
| `Vector<T>` | Обработка длинных массивов высот и весов, если скалярная версия измеримо ограничивает пропускную способность | Сравнить скалярный и SIMD-результат. В местах, где числовая погрешность меняет выбор маршрута или размещения, использовать целочисленный или квантизованный результат |
| Extension-блоки C# 14 | Небольшие операции границы Godot, например преобразование доменных координат и формирование буфера движка | Зависимость направлена от адаптера к Logic. Формулы высот и маршрутов остаются в домене |
| `field` в C# 14 | Валидация присваивания в обычных C#-настройках, когда достаточно простого setter | Совместимость с `[Export]` проверять минимальным примером в проекте 4.8. Проверки между полями выполнять при создании снимка профиля |
| `FrozenDictionary` и `FrozenSet` | Снимки каталогов по ID после загрузки и валидации. Потоки генерации читают готовые данные | Для генерации сохранять явно заданный порядок обработки ключей. Изменение каталога создаёт новый снимок |
| `Channel<T>`, `CancellationToken`, `PriorityQueue<TElement,TPriority>` | Ограниченная очередь результатов, конечное число исполнителей, приоритет близких чанков и отмена при телепорте. Использовать стабильный дополнительный ключ для равных приоритетов | Проверить насыщение, отзывчивость при отмене и освобождение буферов отброшенных работ. Размер очереди зависит от лимита памяти |
| `JsonSerializerContext` и `LoggerMessage` | Сейвы процедурного состояния, отчёты генерации и диагностика по seed и стадии | Проверить совместимость версий сейва. Логировать события этапов и агрегаты, избегая сообщений по вершинам и объектам |
| `TimeProvider` | Измерение этапов, бюджеты планирования публикаций и управляемое время в тестах | Seed и план не зависят от времени. Бюджет меняет момент публикации, а результаты уточняются только данными профиля |

Для прототипа выбираем один детерминированный C#-генератор шума и фиксированный алгоритм смешивания seed. Числа для воспроизводимости меша и для принятия игрового решения имеют разные требования. Геометрия допускает малую погрешность в пределах тестового допуска. При сравнении кандидатов, присвоении биома, определении прохода и выборке важных размещений нужна стабильная дискретизация. Её проверяем на Windows и Linux.

Генератор формирует данные в пуле ограниченных фоновых задач. Публикация через `ArrayMesh.AddSurfaceFromArrays` и присоединение нод выполняются на главном потоке по бюджету. Перед передачей буфера адаптеру сверяется идентификатор перехода. После загрузки важного чанка коллизии становятся активны раньше, чем игрок получает управление. Точные свойства упаковки, копирования и lifetime буфера проверяются локальным интеграционным тестом до внедрения пула на границе Godot.

**Как это упрощает добавление новой механики** — новый этап работает со снимком данных, выдаёт результаты по общему контракту и использует существующие отмену, учёт памяти и диагностику.

### Критерии визуального качества

- Собрать эталонную сцену с фиксированным seed, контрольными кадрами и повторяемым маршрутом. Для каждого кадра хранить позу камеры, настройки рендера, профиль света и ожидаемую игровую информацию. Отдельно записать типовой проход на пользовательской скорости.
- На выбранных GPU фиксировать разрешение, драйвер, конфигурацию, холодный и прогретый запуск. Для цели 60 FPS полный кадр укладывается примерно в 16,7 мс. Это цель измерения, фактическое распределение между CPU, GPU и запуском чанков определяется профилированием.
- Сравнивать качество по конкретным дефектам. Швы в рельефе и свете, заметная подмена LOD при беге, мерцание тонкой геометрии, шлейфы, ступени в тумане, читаемость силуэтов, двери и ориентиров. CPU и GPU проверять раздельно.
- Профили **«Ультра»**, **«Высокий»** и **«Сбалансированный»** различаются дальностью декора, качеством теней, отражениями, туманом и наложением постэффектов. Состав маршрута, коллизии и видимость обязательной игровой информации сохраняются.
- Добавлять эффекты по одному на эталонном маршруте и фиксировать изменение GPU-времени и пользу для кадра. После смены материальных или графических настроек повторять запись входа, движения и возврата. Скриншот дополняет запись, поскольку временные артефакты заметны в движении.

### Первая локация с заделом на продакшен

Собираем **служебный корпус карантинной станции** как короткий маршрут от КПП через закрытый проход к электрощитовой и обратно. У игрока есть видимая цель, развилка и короткий путь назад после включения питания. В состав первого варианта входит один уличный участок и два интерьера. Seed выбирает одну из двух допустимых связок между участками и меняет декор. Для каждого варианта сохраняются точки входа, цель и гарантированный выход.

| Что заложить сразу | Как это позволит развивать локацию |
| --- | --- |
| Одна запись в LevelCatalog, один профиль локации и три отдельных шаблона участков | Локация открывается обычным переходом Horror. Склад или второй корпус добавляются отдельным шаблоном с совместимым входом и записью в профиле |
| У каждого шаблона есть устойчивая метка, границы, коннекторы, места для целей и контрольная поза камеры | Можно заменить серую геометрию на финальную сцену, затем улучшать материалы, свет, звук и декор независимо от правил маршрута. Изменение коннекторов требует повторной проверки проходимости |
| Состояние питания, дверей и собранных предметов хранится по устойчивым ID | Эвакуационный режим, новый порядок целей и повторная загрузка участка используют существующие контракты. Старые сейвы привязаны к версии плана и профиля |
| Участок можно целиком собрать по seed в тестовой сцене | Дизайнер проверяет его до подключения к основному маршруту. Семена из найденных дефектов становятся регрессиями, а контрольные кадры показывают, как меняется качество |
| У каждого участка есть измеряемый бюджет нод, памяти и времени публикации | Добавление корпуса оценивается по тем же метрикам. Стриминг, пулы и дополнительный LOD вводятся при достижении измеренного ограничения |

**Первый чекпоинт.** Пройти маршрут от входа до цели и обратно на обоих вариантах связки. Сохраниться перед включением питания и после него, перезагрузить оба сейва и проверить состояние двери. Записать три контрольных кадра и короткий проход с замером времени кадра. Затем добавить пробный четвёртый шаблон участка через каталог и профиль, чтобы проверить расширяемость на практике.


### Документация для реализации

- Microsoft описывает extension-блоки, `field` и преобразования Span в [списке изменений C# 14](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14).
- Настройки освещения, тумана и постобработки описаны в документации Godot по [окружению](https://docs.godotengine.org/en/stable/tutorials/3d/environment_and_post_processing.html), [глобальному освещению](https://docs.godotengine.org/en/stable/tutorials/3d/global_illumination/index.html) и [масштабированию 3D-разрешения в 4.8](https://docs.godotengine.org/en/4.8/tutorials/3d/resolution_scaling.html).
- Для рендера чанков и параллельной подготовки полезны справочники по [диапазонам видимости](https://docs.godotengine.org/en/stable/tutorials/3d/visibility_ranges.html), [инстансингу через MultiMesh](https://docs.godotengine.org/en/stable/tutorials/performance/using_multimesh.html) и [потокобезопасным API Godot](https://docs.godotengine.org/en/stable/tutorials/performance/thread_safe_apis.html). Сигнатуры используемых C#-методов сверяются со сборкой GodotSharp 4.8.


---

## PROJECTT_INTEGRATION.md

# Карта интеграции projectt → Horror

Источник — D:/vs/projectt. Группировка выполнена по путям и именам файлов. Назначение предварительное, совместимость и реализация требуют проверки. Исходный проект не изменён.

## Порядок переноса

1. Выбрать нужную механику и проверить её исходники и тесты.
2. Сопоставить правила с Horror.Logic, адаптеры со src/game и src/ui.
3. Перенести ресурсы с обновлением ссылок и проверить в Godot.
4. Подключать native_cpp и addons только после проверки лицензий, сборки и измерений.

## Файлы по каталогам

### .

Настройки проекта и сборки. Не переносить целиком.

- `.gdlintrc` — Конфигурация или вспомогательный файл «.gdlintrc».
- `.gitignore` — Конфигурация или вспомогательный файл «.gitignore».
- `Droj.csproj` — Настройки сборки C#.
- `Droj.sln` — Решение .NET.
- `project.godot` — Настройки проекта Godot.
- `README.md` — Документ «ДРОЖЬ (DROJ) — Модульный монолит на Godot 4.7».

### .github/workflows

Конфигурация и автоматизация проекта.

- `ci.yml` — Конфигурация CI.

### addons/droj_framework

Подключаемые расширения. Проверить необходимость и лицензии.

- `DrojFrameworkPlugin.cs` — Редакторский плагин Godot 4.7 .NET, регистрирующий кастомные C#-узлы фреймворка.
- `plugin.cfg` — Конфигурация расширения.

### addons/droj_native

Подключаемые расширения. Проверить необходимость и лицензии.

- `droj_native.gdextension` — Подключение нативной библиотеки.

### data

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `default_game_config.tres` — Ресурс Godot с параметрами «default_game_config».

### data/abilities

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `ability_frost_bolt.tres` — Ресурс Godot с параметрами «ability_frost_bolt».
- `ability_frost_nova.tres` — Ресурс Godot с параметрами «ability_frost_nova».

### data/armor

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `warden_plate.tres` — Ресурс Godot с параметрами «warden_plate».
- `winter_cloak.tres` — Ресурс Godot с параметрами «winter_cloak».

### data/dialogues

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `elder_dialogue.tres` — Ресурс Godot с параметрами «elder_dialogue».

### data/items

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `herb_warmth.tres` — Ресурс Godot с параметрами «herb_warmth».

### data/localization

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `translation.csv` — Таблица локализации.

### data/loot

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `robot_loot_table.tres` — Ресурс Godot с параметрами «robot_loot_table».

### data/quests

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `quest_clear_sector.tres` — Ресурс Godot с параметрами «quest_clear_sector».
- `quest_defeat_warden.tres` — Ресурс Godot с параметрами «quest_defeat_warden».
- `quest_survive_blizzard.tres` — Ресурс Godot с параметрами «quest_survive_blizzard».

### data/recipes

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `recipe_frost_blade.tres` — Ресурс Godot с параметрами «recipe_frost_blade».
- `recipe_warmth_tonic.tres` — Ресурс Godot с параметрами «recipe_warmth_tonic».
- `recipe_winter_cloak.tres` — Ресурс Godot с параметрами «recipe_winter_cloak».

### data/stats

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `enemy_archer_stats.tres` — Ресурс Godot с параметрами «enemy_archer_stats».
- `enemy_boss_stats.tres` — Ресурс Godot с параметрами «enemy_boss_stats».
- `enemy_bruiser_stats.tres` — Ресурс Godot с параметрами «enemy_bruiser_stats».
- `enemy_scout_stats.tres` — Ресурс Godot с параметрами «enemy_scout_stats».
- `enemy_wolf_stats.tres` — Ресурс Godot с параметрами «enemy_wolf_stats».
- `frost_blade.tres` — Ресурс Godot с параметрами «frost_blade».
- `frost_reaver.tres` — Ресурс Godot с параметрами «frost_reaver».
- `iron_blade.tres` — Ресурс Godot с параметрами «iron_blade».
- `player_stats.tres` — Ресурс Godot с параметрами «player_stats».

### docs

Документация и ограничения исходного проекта.

- `UNIMPLEMENTED_AND_LIMITATIONS.md` — Документ «Осознанно не реализовано и ограничения».

### docs/adr

Документация и ограничения исходного проекта.

- `001-modular-monolith-and-domain-separation.md` — Документ «ADR-001: Модульный монолит и изоляция домена».
- `002-data-format-tres-and-json-saves.md` — Документ «ADR-002: Форматы данных (.tres для контента, JSON v2 для сохранений)».
- `003-deterministic-singleplayer-simulation.md` — Документ «ADR-003: Детерминированная одиночная симуляция».
- `004-hybrid-gdscript-csharp-cpp20-architecture.md` — Документ «ADR-004: Гибридная архитектура GDScript 2.0 + C# (.NET 8) + C++20 (GDExtension)».

### docs/architecture

Документация и ограничения исходного проекта.

- `module_map.md` — Документ «Карта модулей и правила зависимостей (Дрожь / DROJ)».

### docs/guides

Документация и ограничения исходного проекта.

- `adding_content.md` — Документ «Добавление контента и миграция данных».
- `performance_budget.md` — Документ «Бюджеты производительности (Дрожь / DROJ)».

### native_cpp

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `CMakeLists.txt` — Конфигурация или вспомогательный файл «CMakeLists.txt».
- `SConstruct` — Конфигурация или вспомогательный файл «SConstruct».

### native_cpp/include/droj/core

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `aaa_character_rig_solver.hpp` — Определяет `RigVec3`, `RigQuat`, `SwingTwistResult`.
- `acoustic_ray_occlusion.hpp` — Определяет `AcousticObstacleBox`, `AcousticSampleResult`, `AcousticRayEstimator`.
- `audio_dsp_engine.hpp` — Определяет `BiquadFilter`, `class`, `CombFilter`.
- `audio_foley_synth.hpp` — Определяет `class`, `FoleyVoice`, `FoleyModalSynthesizer`.
- `binaural_hrtf_panner.hpp` — Определяет `BinauralParams`, `BinauralHrtfPanner`.
- `boss_phase_and_finisher_fsm.hpp` — Определяет `class`, `BossMoveSpec`, `FinisherChoreographyState`.
- `camera_shake_and_dof.hpp` — Определяет `CameraFxState`, `CameraShakeAndDofSolver`.
- `combat_frame_engine.hpp` — Определяет `class`, `BufferedInput`, `StatusInstance`.
- `combo_dag_and_buffer.hpp` — Определяет `class`, `ComboNodeDef`, `BufferedInput`.
- `ecs_registry.hpp` — Определяет `EntityId`, `ISparseStorage`, `SparseSet`.
- `flow_field_nav.hpp` — Определяет `Vec2f`, `CrowdAgent`, `FlowFieldNav`.
- `goap_utility_ai.hpp` — Определяет `WorldState`, `GoapAction`, `GoapPlanResult`.
- `job_system.hpp` — Определяет `JobCounter`, `JobTask`, `WorkStealingDeque`.
- `lighting_atmosphere.hpp` — Определяет `RgbColor`, `Vec3f`, `AtmosphereInputs`.
- `lightning_and_thunder_sim.hpp` — Определяет `PendingThunderEvent`, `ArcticStormFxScheduler`.
- `lockon_and_telegraph_ai.hpp` — Определяет `LockOnCandidate`, `class`, `LockOnAndTelegraphSystem`.
- `lod_and_culling_grid.hpp` — Определяет `FrustumPlane`, `LodThresholds`, `LightCandidate`.
- `loot_and_economy_graph.hpp` — Определяет `LootEntry`, `VoseAliasLootSampler`, `CraftRecipeNode`.
- `memory_arenas.hpp` — Определяет `FrameArena`, `ScopedArenaMarker`, `FixedBlockPool`.
- `posture_and_deflect_fsm.hpp` — Определяет `class`, `PostureConfig`, `IncomingStrike`.
- `procedural_combat_ik.hpp` — Определяет `Vec3a`, `TwoBoneIkOutput`, `ProceduralCombatIkSolver`.
- `procedural_music_sequencer.hpp` — Определяет `class`, `SequencerContext`, `NordicMusicSynthesizer`.
- `projectile_ballistics_and_parry.hpp` — Определяет `BallisticVec3`, `class`, `ProjectileConfig`.
- `quest_dag_validator.hpp` — Определяет `QuestStageNodeCpp`, `QuestDagReport`, `QuestDagValidator`.
- `quest_fsm_and_dialogue.hpp` — Определяет `class`, `QuestObjective`, `QuestTransition`.
- `ribbon_and_trail_mesh_sim.hpp` — Определяет `RibbonControlPoint`, `RibbonVertex`, `WeaponTrailSplineBuilder`.
- `spatial_bvh.hpp` — Определяет `Vec3f`, `Aabb3f`, `DynamicBvh`.
- `squad_tactical_blackboard.hpp` — Определяет `class`, `TacticalSlot`, `ThreatEntry`.
- `swept_melee_collision.hpp` — Определяет `class`, `Vec3c`, `BladeSegmentSample`.
- `telemetry_replay.hpp` — Определяет `FrameBudgetSample`, `PercentileReport`, `ReplayInputFrame`.
- `terrain_erosion.hpp` — Определяет `Point2f`, `ErosionParams`, `TerrainErosionGenerator`.
- `thermal_simulation.hpp` — Определяет `HeatSource`, `ThermalSample`, `ThermalSimulationGrid`.
- `verlet_rope_and_cloth_sim.hpp` — Определяет `ClothVec3`, `DistanceConstraint`, `SphereCollider`.
- `vfx_particle_field.hpp` — Определяет `class`, `VfxParticle`, `ParticleBurstRequest`.
- `volumetric_cloud_and_snow_sim.hpp` — Определяет `SnowAccumulationGrid`.

### native_cpp/src

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `register_types.cpp` — Исходник C++ для модуля «register_types».
- `register_types.hpp` — Исходник C++ для модуля «register_types».

### native_cpp/src/core

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `aaa_character_rig_solver.cpp` — Исходник C++ для модуля «aaa_character_rig_solver».
- `acoustic_ray_occlusion.cpp` — Исходник C++ для модуля «acoustic_ray_occlusion».
- `audio_dsp_engine.cpp` — Исходник C++ для звука.
- `audio_foley_synth.cpp` — Исходник C++ для звука.
- `binaural_hrtf_panner.cpp` — Исходник C++ для модуля «binaural_hrtf_panner».
- `boss_phase_and_finisher_fsm.cpp` — Исходник C++ для модуля «boss_phase_and_finisher_fsm».
- `camera_shake_and_dof.cpp` — Исходник C++ для камеры.
- `combat_frame_engine.cpp` — Исходник C++ для боя.
- `combo_dag_and_buffer.cpp` — Исходник C++ для модуля «combo_dag_and_buffer».
- `ecs_registry.cpp` — Исходник C++ для модуля «ecs_registry».
- `flow_field_nav.cpp` — Определяет `Node`.
- `goap_utility_ai.cpp` — Определяет `PlanNode`, `QueueEntry`, `WorldStateHash`.
- `job_system.cpp` — Исходник C++ для модуля «job_system».
- `lighting_atmosphere.cpp` — Исходник C++ для модуля «lighting_atmosphere».
- `lightning_and_thunder_sim.cpp` — Исходник C++ для модуля «lightning_and_thunder_sim».
- `lockon_and_telegraph_ai.cpp` — Исходник C++ для ИИ.
- `lod_and_culling_grid.cpp` — Определяет `ScoredLight`.
- `loot_and_economy_graph.cpp` — Исходник C++ для добычи.
- `memory_arenas.cpp` — Исходник C++ для модуля «memory_arenas».
- `posture_and_deflect_fsm.cpp` — Исходник C++ для модуля «posture_and_deflect_fsm».
- `procedural_combat_ik.cpp` — Исходник C++ для боя.
- `procedural_music_sequencer.cpp` — Исходник C++ для модуля «procedural_music_sequencer».
- `projectile_ballistics_and_parry.cpp` — Исходник C++ для модуля «projectile_ballistics_and_parry».
- `quest_dag_validator.cpp` — Исходник C++ для квестов.
- `quest_fsm_and_dialogue.cpp` — Исходник C++ для квестов.
- `ribbon_and_trail_mesh_sim.cpp` — Исходник C++ для ИИ.
- `spatial_bvh.cpp` — Исходник C++ для модуля «spatial_bvh».
- `squad_tactical_blackboard.cpp` — Исходник C++ для модуля «squad_tactical_blackboard».
- `swept_melee_collision.cpp` — Исходник C++ для модуля «swept_melee_collision».
- `telemetry_replay.cpp` — Исходник C++ для модуля «telemetry_replay».
- `terrain_erosion.cpp` — Определяет `XorShift64`.
- `thermal_simulation.cpp` — Исходник C++ для модуля «thermal_simulation».
- `verlet_rope_and_cloth_sim.cpp` — Исходник C++ для модуля «verlet_rope_and_cloth_sim».
- `vfx_particle_field.cpp` — Исходник C++ для модуля «vfx_particle_field».
- `volumetric_cloud_and_snow_sim.cpp` — Исходник C++ для модуля «volumetric_cloud_and_snow_sim».

### native_cpp/src/godot_bindings

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `droj_native_ai_director.cpp` — Исходник C++ для ИИ.
- `droj_native_ai_director.hpp` — Определяет `DrojNativeAiDirector`.
- `droj_native_av_server.cpp` — Исходник C++ для модуля «droj_native_av_server».
- `droj_native_av_server.hpp` — Определяет `DrojNativeAvServer`.
- `droj_native_combat_anim_server.cpp` — Исходник C++ для боя.
- `droj_native_combat_anim_server.hpp` — Определяет `DrojNativeCombatAnimServer`.
- `droj_native_combat_server.cpp` — Исходник C++ для боя.
- `droj_native_combat_server.hpp` — Определяет `DrojNativeCombatServer`.
- `droj_native_world_server.cpp` — Исходник C++ для мира.
- `droj_native_world_server.hpp` — Определяет `DrojNativeWorldServer`.

### native_cpp/tests

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `test_native_av_systems.cpp` — Исходник C++ для тестирования.
- `test_native_combat_anim.cpp` — Исходник C++ для боя.
- `test_native_core.cpp` — Определяет `TransformComp`, `HealthComp`.
- `test_native_extended.cpp` — Исходник C++ для тестирования.

### scenes

Сцены Godot. Сопоставить узлы, ресурсы и пути скриптов.

- `main.tscn` — Сцена Godot с узлами MainMenu, Background, CenterContainer, VBox.

### scenes/actors

Сцены Godot. Сопоставить узлы, ресурсы и пути скриптов.

- `enemy.tscn` — Сцена Godot с узлами Enemy, CollisionShape3D, NavigationAgent3D, MeshRoot.
- `player.tscn` — Сцена Godot с узлами Player, CollisionShape3D, HeroVisualRig, CameraPivot.

### scenes/debug

Сцены Godot. Сопоставить узлы, ресурсы и пути скриптов.

- `perf_overlay.tscn` — Сцена Godot с узлами PerfOverlay, Panel, MetricsLabel.

### scenes/game

Сцены Godot. Сопоставить узлы, ресурсы и пути скриптов.

- `winter_world.tscn` — Сцена Godot с узлами WinterWorld, NavigationRegion3D, Actors, ChunkStreamer.

### scenes/ui

Сцены Godot. Сопоставить узлы, ресурсы и пути скриптов.

- `hud.tscn` — Сцена Godot с узлами HUD, Margin, TopLeft, HpLabel.
- `pause_menu.tscn` — Сцена Godot с узлами PauseMenu, Dim, CenterContainer, VBox.
- `save_load_menu.tscn` — Сцена Godot с узлами SaveLoadMenu, Panel, VBox, Slot0.
- `settings_menu.tscn` — Сцена Godot с узлами SettingsMenu, Panel, VBox, PresetRow.

### shaders

Графические эффекты. Проверить рендерер и стоимость на ПК.

- `aurora_winter_sky.gdshader` — Шейдер Godot для шейдера.
- `campfire_volumetric_ember.gdshader` — Шейдер Godot для шейдера.
- `cloth_frost_cape.gdshader` — Шейдер Godot для шейдера.
- `frost_foliage.gdshader` — Шейдер Godot для шейдера.
- `frost_hit_postprocess.gdshader` — Шейдер Godot для шейдера.
- `ice_crystal.gdshader` — Шейдер Godot для шейдера.
- `ice_refraction_caustics.gdshader` — Шейдер Godot для шейдера.
- `post_process.gdshader` — Шейдер Godot для шейдера.
- `runic_weapon_aura.gdshader` — Шейдер Godot для шейдера.
- `shield_frost_ward.gdshader` — Шейдер Godot для шейдера.
- `snow_sparkle_pbr.gdshader` — Шейдер Godot для шейдера.
- `snow_terrain.gdshader` — Шейдер Godot для шейдера.
- `torch_ember_billboard.gdshader` — Шейдер Godot для шейдера.
- `volumetric_blizzard_fog.gdshader` — Шейдер Godot для шейдера.
- `water_fjord_ice_edge.gdshader` — Шейдер Godot для шейдера.

### shaders/compute

Графические эффекты. Проверить рендерер и стоимость на ПК.

- `blizzard_particles.glsl` — Определяет `ParticleData`.
- `snow_footprint_sim.glsl` — Конфигурация или вспомогательный файл «snow_footprint_sim.glsl».

### src/core/ai

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `boss_phase_model.gd` — Определяет `Phase`, `reset`, `tick`.
- `enemy_perception_model.gd` — Определяет `_init`, `update_perception`, `force_alert`.
- `enemy_tactics_model.gd` — Определяет `setup`, `begin_windup`, `tick_windup`.
- `enemy_telegraph_model.gd` — Определяет `Phase`, `_init`, `start_attack`.
- `squad_coordinator_model.gd` — Определяет `_init`, `tick`, `request_attack_token`.

### src/core/animation

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `combat_ik_math_core.gd` — Определяет `solve_two_bone_analytic`, `solve_fabrik_chain`, `add_recoil_impulse`.
- `ik_math_core.gd` — Определяет `solve_two_bone`, `solve_fabrik`, `solve_clamped_look_at`.
- `procedural_gait_model.gd` — Определяет `GaitMode`, `_init`, `tick`.
- `spring_dynamics_model.gd` — Определяет `_init`, `configure`, `reset`.
- `weapon_trail_math.gd` — Определяет `_init`, `push_sample`, `tick`.

### src/core/audio

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `audio_mix_core.gd` — Определяет `MusicState`, `compute_stem_weights`, `compute_acoustic_filter`.

### src/core/combat

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `ability_system.gd` — Определяет `equip_ability`, `get_ability_in_slot`, `get_slot_count`.
- `combat_telemetry_model.gd` — Определяет `tick`, `record_outgoing_hit`, `record_incoming_damage`.
- `combo_chain_model.gd` — Определяет `_init`, `tick`, `get_current_stamina_cost`.
- `combo_dag_core.gd` — Определяет `InputKind`, `AnimPhase`, `_init`.
- `damage_calculator.gd` — Определяет `allocate_attack_id`, `reset`, `compute_hit`.
- `hitbox_math.gd` — Определяет `is_in_melee_cone`, `is_in_aoe_circle`, `compute_knockback_dir`.
- `input_command_buffer.gd` — Определяет `Command`, `_init`, `push`.
- `parry_and_stagger_model.gd` — Определяет `GuardState`, `ParryOutcome`, `_init`.
- `posture_deflect_core.gd` — Определяет `DefenseOutcome`, `_init`, `get_active_deflect_window_sec`.
- `projectile_ballistics_model.gd` — Определяет `_init`, `step`, `is_expired`.
- `status_effect_system.gd` — Определяет `EffectType`, `apply_effect`, `tick`.

### src/core/crafting

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `crafting_system.gd` — Определяет `register_recipe`, `get_recipe`, `get_all_recipes`.

### src/core/data

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `ability_def.gd` — Определяет `AbilityType`, `validate`.
- `actor_stats_def.gd` — Определяет `validate`.
- `armor_def.gd` — Определяет `validate`.
- `biome_zone_def.gd` — Определяет `validate`.
- `content_registry.gd` — Определяет `register_actor`, `register_weapon`, `register_armor`.
- `dialogue_def.gd` — Определяет `validate`.
- `game_config_def.gd` — Определяет `validate`.
- `item_def.gd` — Определяет `Category`, `validate`.
- `loot_table_def.gd` — Определяет `validate`, `to_roll_entries`.
- `quest_def.gd` — Определяет `ObjectiveType`, `validate`.
- `recipe_def.gd` — Определяет `Category`, `OutputType`, `validate`.
- `save_schema.gd` — Определяет `build_payload`, `validate_and_migrate`, `_migrate_v1_to_v2`.
- `weapon_def.gd` — Определяет `validate`.

### src/core/dialogue

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `dialogue_model.gd` — Определяет `start_dialogue`, `end_dialogue`, `get_current_view`.

### src/core/inventory

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `equipment_loadout.gd` — Определяет `equip_weapon`, `equip_armor`, `get_damage_reduction`.
- `inventory_model.gd` — Определяет `_init`, `add_item`, `remove_item`.
- `inventory_sort_and_filter.gd` — Определяет `SortMode`, `filter_and_sort_slots`.
- `loot_roller.gd` — Определяет `roll_drops`.
- `quick_slot_model.gd` — Определяет `bind_slot`, `get_bound_item`, `tick`.
- `stash_and_loadout_serializer.gd` — Определяет `serialize_extended`, `validate_extended`, `restore_quick_slots`.
- `stat_comparison_model.gd` — Определяет `compare_weapon`, `compare_armor`, `format_delta`.

### src/core/quests

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `dialogue_tree_core.gd` — Определяет `DialogueChoice`, `_init`, `DialogueNode`.
- `quest_chain_model.gd` — Определяет `ChainStatus`, `register_stage`, `get_stage_status`.
- `quest_graph_core.gd` — Определяет `QuestStatus`, `QuestCategory`, `QuestObjectiveDef`.
- `quest_objective_evaluator.gd` — Определяет `evaluate_condition_tree`, `map_gameplay_event_to_objective`.
- `quest_tracker_model.gd` — Определяет `add_quest`, `advance_objective`, `get_quest_status`.
- `radiant_contract_generator.gd` — Определяет `generate_contract`.

### src/core/rigging

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `aaa_rig_math_core.gd` — Определяет `decompose_swing_twist`, `clamp_swing_cone`, `compute_pole_vector`.

### src/core/state

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `enemy_domain_state.gd` — Определяет `_init`, `tick`, `apply_damage`.
- `player_domain_state.gd` — Определяет `_init`, `tick`, `try_start_dash`.
- `world_session_state.gd` — Определяет `Outcome`, `_init`, `advance_time`.

### src/core/survival

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `campfire_fuel_model.gd` — Определяет `FireStage`, `_init`, `tick`.
- `temperature_model.gd` — Определяет `tick`, `add_warmth`, `get_frost_ratio`.

### src/core/visual

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `atmosphere_math_core.gd` — Определяет `QualityTier`, `evaluate_atmosphere_state`, `kelvin_to_color`.

### src/core/world

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `atmosphere_lighting_model.gd` — Определяет `evaluate_atmosphere`, `_resolve_zone_fog_tint`.
- `biome_hazard_model.gd` — Определяет `HazardPhase`, `HazardKind`, `_init`.
- `biome_layout_model.gd` — Определяет `Zone`, `setup`, `get_zone_at`.
- `day_night_model.gd` — Определяет `_init`, `tick`, `get_sun_pitch_rad`.
- `deterministic_rng.gd` — Определяет `mix_seed`, `create_rng`, `shuffle_vec2`.
- `exploration_codex_model.gd` — Определяет `record_zone_visit`, `record_enemy_defeat`, `record_craft`.
- `poisson_disk_sampler.gd` — Определяет `sample`, `_is_valid_point`.
- `pool_metrics_model.gd` — Определяет `_init`, `record_acquire`, `record_release`.
- `shrine_blessing_model.gd` — Определяет `BlessingType`, `tick`, `try_activate`.
- `spatial_hash_grid.gd` — Определяет `_init`, `clear`, `upsert`.
- `weather_front_model.gd` — Определяет `WeatherState`, `setup`, `tick`.

### src/data/quests

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `droj_dialogue_scripts.gd` — Определяет `register_all`, `_build_scout_torin`, `_build_master_halvar`.
- `droj_guild_bounty_arcs.gd` — Определяет `register_guild_bounties`, `_build_g01_blood_miller`, `_build_g02_ash_colossus`.
- `droj_quest_catalog.gd` — Определяет `register_main_story`, `_build_q01_awakening_of_ash`, `_build_q02_blade_of_dusk`.
- `droj_side_and_faction_quests.gd` — Определяет `register_side_and_faction`, `_build_s01_smiths_debt`, `_build_s02_shadow_of_the_warden`.
- `droj_world_lore_quests.gd` — Определяет `register_world_lore_quests`, `_build_w01_forge_pact`, `_build_w02_echo_of_the_well`.

### src/data/rigging

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `aaa_rig_calibration_data.gd` — Скрипт «aaa_rig_calibration_data».

### src/game

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `game_session_controller.gd` — Определяет `AppState`, `_ready`, `_process`.

### src/game/animation

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `biped_procedural_animator.gd` — Определяет `bind_rig`, `update_state`, `play_attack`.
- `boss_warden_animator.gd` — Определяет `bind_boss_parts`, `trigger_overhead_slam`, `trigger_stagger`.
- `camera_cinematic_rig.gd` — Определяет `CameraMode`, `_ready`, `bind_camera`.
- `combat_animation_tree_bridge.gd` — Определяет `_ready`, `_process`, `travel_to_state`.
- `combat_hitstop_and_recoil.gd` — Определяет `bind_pivots`, `trigger_attack_impact`, `trigger_shield_block`.
- `facial_and_visor_animator.gd` — Определяет `VisorMood`, `bind_targets`, `set_mood`.
- `procedural_animation_library.gd` — Определяет `build_biped_library`, `_make_idle`, `_make_locomotion`.
- `procedural_ik_foot_placement.gd` — Определяет `bind_rig`, `update_foot_placement`, `get_pelvis_offset_y`.
- `quadruped_procedural_animator.gd` — Определяет `bind_quadruped`, `update_quadruped`.
- `skeleton_ik_combat_modifier.gd` — Определяет `_process`, `add_hit_recoil`, `get_recoil_offset`.
- `skeleton_ik_rig_builder.gd` — Определяет `build_humanoid_skeleton`, `_try_create_modifier`.
- `weapon_trail_ribbon.gd` — Определяет `_ready`, `bind_markers`, `set_emitting`.

### src/game/audio

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `acoustic_occlusion_probe.gd` — Определяет `_ready`, `_physics_process`, `probe_at_position`.
- `adaptive_music_director.gd` — Определяет `_ready`, `_process`, `set_music_context`.
- `ambient_wind_and_hearth_synth.gd` — Определяет `_ready`, `_process`, `set_environment_levels`.
- `audio_snapshot_interpolator.gd` — Определяет `SnapshotId`, `_process`, `transition_to_snapshot`.
- `binaural_spatial_panner.gd` — Определяет `evaluate_binaural_cue`.
- `combat_impact_audio_router.gd` — Определяет `_ready`, `bind_targets`, `on_parry_success`.
- `procedural_foley_player.gd` — Определяет `FoleyType`, `_ready`, `_process`.
- `spatial_audio_bus_manager.gd` — Определяет `_ready`, `_process`, `set_acoustic_state`.
- `voice_and_howl_formant_synth.gd` — Определяет `_ready`, `_process`, `trigger_wolf_howl`.

### src/game/combat

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `boss_choreography_controller.gd` — Определяет `BossPhase`, `setup`, `step_boss_ai`.
- `combat_and_quest_integration_router.gd` — Определяет `_ready`, `notify_perfect_deflect`, `notify_enemy_defeated`.
- `combat_audio_foley_bridge.gd` — Определяет `_ready`, `_exit_tree`, `register_stream`.
- `combat_camera_and_finisher_director.gd` — Определяет `_ready`, `add_mouse_look`, `set_lockon_target`.
- `combat_stamina_and_status_hud.gd` — Определяет `_ready`, `_process`, `update_stamina`.
- `dash_trail_vfx.gd` — Определяет `_ready`, `reset`, `deactivate`.
- `directional_hurtbox_3d.gd` — Определяет `HitZone`, `_ready`, `apply_incoming_hit`.
- `elemental_weapon_status_system.gd` — Определяет `apply_buildup`, `get_anim_speed_multiplier`, `get_posture_taken_multiplier`.
- `floating_damage_number.gd` — Определяет `_ready`, `reset`, `deactivate`.
- `frost_projectile.gd` — Определяет `_ready`, `reset`, `deactivate`.
- `hitbox_3d.gd` — Определяет `_ready`, `activate_swing`, `deactivate_swing`.
- `hitstop_and_feint_director.gd` — Определяет `TelegraphPhase`, `_process`, `trigger_hitstop`.
- `hurtbox_3d.gd` — Определяет `_ready`, `reset`, `_on_area_entered`.
- `mikiri_and_jump_counter_system.gd` — Определяет `PerilousKind`, `open_perilous_window`, `_process`.
- `parry_timing_telemetry_overlay.gd` — Определяет `_ready`, `toggle_overlay`, `set_telemetry`.
- `projectile_deflect_controller.gd` — Определяет `_physics_process`, `spawn_projectile`, `_compute_accel`.
- `swept_blade_hitbox.gd` — Определяет `_ready`, `begin_swing`, `end_swing`.
- `target_lock_on_system.gd` — Определяет `register_target`, `unregister_target`, `clear_lock`.
- `vfx_pool_manager.gd` — Определяет `_ready`, `spawn_damage_number`, `spawn_dash_trail`.
- `weapon_clash_and_spark_director.gd` — Определяет `_ready`, `_exit_tree`, `set_trail_active`.

### src/game/common

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `csharp_interop_bridge.gd` — Определяет `_ready`, `is_dotnet_bridge_active`, `upsert_entity`.
- `material_kit.gd` — Определяет `flat`, `create_snow_terrain_material`, `create_foliage_material`.
- `node_pool.gd` — Определяет `setup`, `acquire`, `release`.
- `parametric_mesh_builder.gd` — Определяет `build_lathe_mesh`, `build_lofted_tube`, `build_blade_geometry`.
- `scene_transition_loader.gd` — Определяет `_ready`, `start_threaded_transition`, `_process`.

### src/game/enemy

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `enemy_controller.gd` — Определяет `_ready`, `setup`, `_physics_process`.
- `enemy_spawner.gd` — Определяет `spawn_wave`, `resolve_stats`.
- `enemy_state_machine.gd` — Определяет `State`, `transition_to`.
- `enemy_telegraph_visual.gd` — Определяет `_ready`, `show_telegraph`, `hide_telegraph`.
- `enemy_visual_builder.gd` — Определяет `build_enemy_rig`, `_build_archer_rig`, `_build_quadruped_wolf_rig`.
- `squad_director_node.gd` — Определяет `_ready`, `_physics_process`, `request_attack_slot`.

### src/game/loot

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `loot_pickup.gd` — Определяет `_ready`, `_process`, `get_display_name`.

### src/game/npc

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `npc_controller.gd` — Определяет `_ready`, `setup`, `_process`.

### src/game/player

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `cloak_cloth_mesh.gd` — Определяет `_ready`, `step_cloth`, `_init_cloth_grid`.
- `hero_visual_rig.gd` — Определяет `_ready`, `update_locomotion`, `play_attack_animation`.
- `parry_shield_controller.gd` — Определяет `_ready`, `_process`, `set_guarding`.
- `player_controller.gd` — Определяет `_ready`, `setup`, `_unhandled_input`.
- `player_state_machine.gd` — Определяет `State`, `transition_to`.
- `tps_camera_controller.gd` — Определяет `_ready`, `_process`, `get_camera`.

### src/game/quests

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `quest_codex_and_lore_entries.gd` — Определяет `CodexEntry`, `_init`, `_register_defaults`.
- `quest_compass_and_waypoint_hud.gd` — Определяет `_ready`, `register_stage_waypoint`, `_process`.
- `quest_reward_and_bounty_board_ui.gd` — Определяет `_ready`, `open_board`, `refresh_contracts`.
- `quest_save_migration_tester.gd` — Определяет `audit_all_registered_quests`.
- `quest_world_trigger_bridge.gd` — Определяет `TriggerAction`, `_ready`, `activate_interaction`.

### src/game/rigging

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `aaa_ik_constraint_baker.gd` — Определяет `validate_skeleton_hierarchy`, `compute_limb_pole_markers`.
- `aaa_skeleton_rig_modifier.gd` — Определяет `_process_modification_with_delta`, `decompose_swing_twist`, `_apply_twist_chain`.
- `cloth_and_scabbard_physics_rig.gd` — Определяет `register_bone_chain`, `add_capsule_collider`, `_process_modification_with_delta`.
- `facial_and_eyetrack_rig.gd` — Определяет `_ready`, `trigger_flinch_expression`, `_process_modification_with_delta`.
- `ik_footstep_audio_and_decal_rig.gd` — Определяет `_ready`, `_physics_process`, `_check_foot`.
- `ik_weapon_clash_recoil_bridge.gd` — Определяет `_ready`, `_on_clash_triggered`.
- `procedural_breathing_and_recoil_rig.gd` — Определяет `trigger_combat_recoil`, `_process_modification_with_delta`, `_apply_shoulder_heave`.
- `ragdoll_and_hit_reaction_rig.gd` — Определяет `_ready`, `apply_partial_hit_impulse`, `activate_full_ragdoll`.
- `rig_constraint_and_lod_manager.gd` — Определяет `_ready`, `set_two_handed_grip`, `set_combat_stance`.
- `weapon_sheath_and_hand_ik_rig.gd` — Определяет `_ready`, `set_weapon_drawn`, `_process`.

### src/game/visual

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `aurora_horizon_sky_rig.gd` — Определяет `_ready`, `_process`, `set_aurora_visibility`.
- `cinematic_camera_fx_director.gd` — Определяет `_ready`, `_process`, `step_fx`.
- `cinematic_lighting_rig.gd` — Определяет `register_hearth_light`, `apply_quality_budget`, `update_lighting_budget`.
- `combat_vfx_and_decals.gd` — Определяет `_ready`, `_process`, `spawn_parry_burst`.
- `foliage_wind_sway_rig.gd` — Определяет `_process`, `register_foliage_mesh`, `set_wind_state`.
- `gpu_compute_snow_driver.gd` — Определяет `_ready`, `_exit_tree`, `set_wind_velocity`.
- `lod_prop_controller.gd` — Определяет `_ready`, `set_lod_bias`, `update_from_camera`.
- `post_process_director.gd` — Определяет `_ready`, `_process`, `set_hypothermia_ratio`.
- `procedural_pbr_material_kit.gd` — Определяет `get_material`, `set_runic_weapon_charge`, `set_fjord_freeze_edge`.
- `snow_accumulation_surface_updater.gd` — Определяет `_ready`, `bind_snow_material`, `deposit_snow`.
- `snow_footprint_decal_pool.gd` — Определяет `_ready`, `_process`, `place_footprint`.
- `weather_lightning_and_aurora_fx.gd` — Определяет `_ready`, `_process`, `trigger_lightning_strike`.
- `weather_vfx_orchestrator.gd` — Определяет `_ready`, `_process`, `set_weather_targets`.

### src/game/world

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `biome_hazard_emitter.gd` — Определяет `_ready`, `_physics_process`, `_update_visual_phase`.
- `campfire_station.gd` — Определяет `_ready`, `_process`, `interact_from_player`.
- `chunk_streamer.gd` — Определяет `setup`, `_process`, `_refresh_chunk_window`.
- `interactable_chest.gd` — Определяет `_ready`, `interact_from_player`, `_animate_open`.
- `runic_shrine.gd` — Определяет `_ready`, `_process`, `interact_from_player`.
- `terrain_height_mesh_builder.gd` — Определяет `build_terrain_node`, `_emit_vertex`, `_zone_ground_color`.
- `village_layout_builder.gd` — Определяет `build_village`, `_create_lantern`, `_build_palisade_segments`.
- `winter_world_builder.gd` — Определяет `_ready`, `_process`, `collect_save_payload`.
- `zone_landmark_builder.gd` — Определяет `build_landmarks`, `_build_landmark_by_id`, `_build_obelisk_mesh`.

### src/game/world/env

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `ambient_audio_controller.gd` — Определяет `_ready`, `set_environment_state`, `_process`.
- `atmosphere_director.gd` — Определяет `setup`, `update_atmosphere`, `_build_aurora_ribbon`.
- `hitstop_manager.gd` — Определяет `_ready`, `_exit_tree`, `trigger`.
- `post_process_controller.gd` — Определяет `_ready`, `_process`, `_on_warmth_changed`.
- `snowfall_controller.gd` — Определяет `setup`, `_process`, `_build_snowflake_crystal_mesh`.

### src/game/world/props

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `biome_prop_generators.gd` — Определяет `build_snow_pine_tree`, `build_granite_rock_cluster`, `build_ruin_pillar_assembly`.
- `ice_cavern_prop_builder.gd` — Определяет `create_ice_material`, `create_crystal_cluster_node`, `build_crystal_cluster_mesh`.
- `mesh_merger_utils.gd` — Определяет `merge_primitives`, `merge_material_groups`, `build_tapered_prism`.
- `nordic_architecture_builder.gd` — Определяет `build_nordic_gate_arch`, `build_iron_brazier`.
- `nordic_longhouse_builder.gd` — Определяет `create_longhouse_node`, `build_longhouse_mesh`, `create_watchtower_node`.
- `prop_mesh_factory.gd` — Определяет `create_tree_mesh`, `create_rock_mesh`, `create_ruin_mesh`.

### src/services

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `audio_service.gd` — Определяет `_ready`, `play_3d`, `play_synth`.
- `dialogue_service.gd` — Определяет `_ready`, `set_flag`, `start_dialogue`.
- `event_bus.gd` — Определяет `_ready`.
- `log_service.gd` — Определяет `Level`, `_ready`, `debug`.
- `mod_sandbox_loader.gd` — Определяет `is_safe_relative_path`, `parse_and_validate_manifest`, `load_manifest_from_disk`.
- `native_cpp_bridge.gd` — Определяет `_ready`, `initialize_native_servers`, `is_native_active`.
- `quest_service.gd` — Определяет `_ready`, `_physics_process`, `start_quest`.
- `save_service.gd` — Определяет `set_base_dir_for_tests`, `save_slot`, `load_slot`.
- `settings_service.gd` — Определяет `QualityPreset`, `_ready`, `apply_quality_preset`.

### src/ui/debug

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `combat_telemetry_overlay.gd` — Определяет `_ready`, `_process`, `toggle_overlay`.
- `perf_overlay.gd` — Определяет `_ready`, `_unhandled_input`, `_process`.

### src/ui/hud

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `ability_bar_control.gd` — Определяет `_ready`, `_on_slots_updated`, `_draw`.
- `audio_visual_telemetry_hud.gd` — Определяет `_ready`, `set_overlay_visible`, `update_metrics`.
- `codex_bestiary_panel.gd` — Определяет `_ready`, `refresh_from_codex`, `_build_ui`.
- `crafting_panel_controller.gd` — Определяет `_ready`, `toggle_panel`, `_on_crafting_requested`.
- `dialogue_choice_hud.gd` — Определяет `_ready`, `_process`, `_on_dialogue_updated`.
- `dialogue_panel_controller.gd` — Определяет `_ready`, `_unhandled_input`, `_on_dialogue_started`.
- `equipment_panel_controller.gd` — Определяет `_ready`, `toggle_panel`, `_build_ui`.
- `hud_controller.gd` — Определяет `_ready`, `_process`, `_unhandled_input`.
- `minimap_radar_control.gd` — Определяет `_ready`, `_process`, `_draw`.
- `posture_and_lockon_hud.gd` — Определяет `_ready`, `update_player_posture`, `update_locked_target`.
- `quest_journal_panel.gd` — Определяет `_ready`, `toggle_journal`, `rebuild_list`.
- `quest_tracker_hud.gd` — Определяет `_ready`, `_process`, `refresh`.
- `quick_slot_bar_control.gd` — Определяет `_ready`, `update_snapshots`, `_draw`.
- `toast_notification_controller.gd` — Определяет `_ready`, `_process`, `enqueue`.
- `world_map_panel.gd` — Определяет `_ready`, `toggle_map`, `_build_ui`.

### src/ui/menus

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `main_menu_controller.gd` — Определяет `_ready`, `_on_play_pressed`, `_on_continue_pressed`.
- `pause_menu_controller.gd` — Определяет `_ready`, `_unhandled_input`, `_set_open`.
- `save_load_menu_controller.gd` — Определяет `_ready`, `open_menu`, `_refresh_slots`.
- `settings_menu_controller.gd` — Определяет `_ready`, `open_menu`, `_sync_from_service`.
- `visual_audio_settings_panel.gd` — Определяет `_ready`, `get_selected_quality_tier`, `apply_preset_index`.

### src_cs/Core/Quests

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `DialogueAndWorldStateCSharp.cs` — Pure C# Dialogue & World-Flag State Machine coupled directly to QuestDagEngineCSharp.
- `QuestDagEngineCSharp.cs` — Pure C# DAG Quest Engine with Kahn topological cycle validation, event-driven objective advancement, and branch choice locking.
- `RadiantBountyAndFactionCSharp.cs` — C# Faction Standing Matrix (with rival reputation ripple effects) and deterministic seeded radiant contract generator.

### src_cs/Framework

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `NativeCppInterop.cs` — Мост межъязыкового взаимодействия C# (.NET 8) -> C++20 GDExtension (DrojNative*). Позволяет C#-системам вызывать нативные C++20 серверы мира, ИИ и телеметрии.

### src_cs/Framework/AI

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `BehaviorTreeRunner.cs` — Godot-узел запуска дерева поведения (BehaviorTreeRunner) с настраиваемой частотой тика и пресетами ИИ.
- `Blackboard.cs` — Типизированная доска контекста (Blackboard) для обмена данными между узлами дерева поведения с поддержкой унаследованных областей видимости (parent scope).
- `BtNode.cs` — Базовый узел дерева поведения (Behavior Tree) с жизненным циклом Enter / Tick / Exit / Abort.
- `BtStatus.cs` — Состояние выполнения узла дерева поведения (Behavior Tree).

### src_cs/Framework/Animation

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `AnimationBlendGraphCSharp.cs` — Граф смешивания скелетных поз (Pose Blending Graph) на структурах без аллокаций: линейное смешивание Blend1D, масочное наложение верхней части тела и аддитивные слои отдачи.
- `CcdIkSolver.cs` — Решатель обратной кинематики CCD (Cyclic Coordinate Descent) с угловыми ограничениями суставов для механических манипуляторов, позвоночника и щупалец.
- `FabrikChainSolver.cs` — Многосуставный решатель обратной кинематики FABRIK (Forward And Backward Reaching IK) для хвостов, плащей, цепей и шарнирных конечностей без аллокаций в куче (Span).
- `MotionWarpingController.cs` — Система Motion Warping: плавно корректирует траекторию выпада/рывка персонажа во время окна анимации, чтобы атака точно достигала цели без телепортации.
- `ProceduralPoseNoiseCSharp.cs` — Детерминированный 1D/3D генератор гладкого шума (Cubic Hermite / Gradient Noise) для микро-движений дыхания, дрожи от мороза, естественного покачивания в стойке и органического дрейфа ручной камеры без цикличной синусоидальной искусственности.
- `RagdollImpulseSystem.cs` — Контроллер активного рэгдолла и процедурной реакции на попадания (Physical Hit-Reaction): затухающие угловые импульсы костей с пружинным возвратом в исходную позу.
- `SecondaryMotionJiggleChain.cs` — Цепочка вторичной динамики (Secondary Motion / Jiggle Chain) для хвостов, кистей оружия, плащевых лент и цепей босса с аэродинамическим сопротивлением и угловым ограничением.
- `SplinePathEvaluator.cs` — Высокоточный оценщик 3D-сплайнов (Catmull-Rom и Cubic Hermite) с таблицей дуговых длин (LUT) для равномерного движения кинематографических камер, траекторий полёта босса и снарядов.
- `SpringDamperSolver.cs` — Решатель пружинно-демпферной динамики 2-го порядка (Second-Order Dynamics) для плавной инерции головы, оружия, плеч и камеры без линейного затухания.
- `TwoBoneIkSolver.cs` — Аналитический решатель двухкостной обратной кинематики (Two-Bone IK) по теореме косинусов с выравниванием плоскости сгиба через Pole-вектор и мягким ограничением выпрямления (soft-extension).
- `VerletClothSimulator.cs` — Физический симулятор ткани (плащи, знамёна, шарфы) на базе интегрирования Верле (Verlet) с ограничениями растяжения, сферическими коллайдерами тела и порывами ветра.

### src_cs/Framework/Core

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `DeterministicXorShift64.cs` — Детерминированный высокоскоростной генератор псевдослучайных чисел (Xorshift64*) для воспроизводимой симуляции боя, генерации подземелий и AI.
- `ServiceContainer.cs` — Потокобезопасный IoC-контейнер (Dependency Injection) с поддержкой Singleton и Scoped-времени жизни без рефлексии на горячем пути.
- `TypedEventBus.cs` — Строго типизированная шина событий с поддержкой struct-сообщений без аллокаций на упаковку (boxing).

### src_cs/Framework/StateCharts

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `StateChart.cs` — Иерархическая машина состояний (StateChart) с поддержкой составных, параллельных состояний и условных переходов (guarded transitions) по событиям StringName.

### src_cs/Game/CombatAnim

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `BossChoreographyAndFinisherCSharp.cs` — C# Boss multi-phase AI director with input-reading punish windows, stamina budgeting, and synchronized attacker-victim execution/riposte choreography.
- `CombatAnimationTreeDriverCSharp.cs` — Drives Godot 4 AnimationTree for combat: StateMachine travel, BlendSpace2D directional lock-on strafe, OneShot parry/hit-reaction layers, and root-motion velocity extraction.
- `CombatCameraAndHitstopRigCSharp.cs` — C# Combat Camera Trauma, Hitstop Time-Dilation, Wall-Clip SpringArm, and Finisher Orbit Rig for AAA tactile combat impact.
- `ComboGraphAndInputBufferCSharp.cs` — Directed Acyclic Graph (DAG) combo tree with 180ms input buffering and explicit animation cancel windows for dodge/deflect/combo chaining.
- `ElementalStatusAndPoiseCSharp.cs` — C# Elemental Status & Poise Threshold system for combat entities: - Frostbite: slows animation playback & increases posture damage taken - CinderBurn: continuous thermal DoT & armor weakening - StormShock: triggers immediate micro-stagger & posture burst.
- `HitstopAndTimeDilationCSharp.cs` — Asymmetric Hitstop / Hitlag controller: freezes animation speed on impact and applies brief parry time-dilation ramp for tactile combat weight.
- `PostureDeflectAndPoiseCSharp.cs` — Sekiro/Souls-inspired Posture, Poise, Hyper-Armor, and Deflect engine. Repeated guard-mashing narrows the deflect window; perfect deflects never break posture.
- `ProceduralCombatIkRigCSharp.cs` — Procedural combat IK & spring-damper flinch rig: Analytic Two-Bone IK with pole target, weapon recoil spring, and SkeletonModifier3D integration.
- `ProjectileBallisticsAndDeflectCSharp.cs` — C# RK4 aerodynamic projectile manager with swept PhysicsDirectSpaceState3D raycasts, blade-deflection reflection along camera aim, grazing ricochet, and bone-pinning.
- `RootMotionDodgeAndStaminaCSharp.cs` — C# Root-Motion Dodge & Roll controller with i-frame curve, ledge-fall protection, stamina exhaustion recovery delay, and timed elemental weapon resin buffs.
- `SweptWeaponHitboxCSharp.cs` — Anti-tunneling swept melee hitbox using sub-stepped physics raycasts between previous and current frame blade base/tip sockets, with per-swing hit deduplication.
- `TargetLockOnControllerCSharp.cs` — 3D Souls-like target lock-on controller: cone + distance + LOS scoring, lateral left/right target switching, and smooth camera/character yaw alignment.

### src_cs/Game/Interop

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `DrojBridgeNode.cs` — Мост межъязыкового взаимодействия (Cross-Language Scripting) между GDScript и C# (.NET 8). Позволяет GDScript-сценам вызывать высокопроизводительные C#-движки (SpatialGrid, CombatDamageEngine, DungeonGenerator).

### src_cs/Game/Modeling

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `CreatureSkeletonMeshGenerator.cs` — Процедурный генератор скелетных мешей существ и панцирной брони босса на C# с заполнением массивов BoneIndex / BoneWeight (4 кости на вершину) для Godot ArrayMesh.
- `FoliageAndSnowDriftsCSharp.cs` — C#-генератор заснеженной растительности и скульптурных снежных сугробов с запеканием весов ветровой раскачки в UV.y для вершинных шейдеров.
- `IcosphereSculptor.cs` — Скульптор органических валунов, айсбергов и ледяных глыб на базе подразделённой икосферы с детерминированным 3D-шумом и запеканием Ambient Occlusion в цвета вершин.
- `NordicArmorForgeCSharp.cs` — Параметрическая кузница доспехов и шлемов северян на C#: чешуйчатые кирасы, рогатые шлемы ярлов, наплечники с рёбрами жёсткости и рунические поножи.
- `NordicPropForgeCSharp.cs` — Параметрическая кузница скандинавских архитектурных и боевых пропов на C#: выпуклые щиты с умбоном, рунические обелиски, подвесные фонари и резные коньки крыш.
- `ProceduralSurfaceBuilder.cs` — Параметрический 3D-генератор высокодетализированных мешей на SurfaceTool: токарные тела вращения (Lathe), протяжённые сплайн-трубки (Loft), скульптурные икосферы и клинки.
- `WeaponForgeBuilderCSharp.cs` — Параметрическая кузница 3D-оружия на C#: двуручные секиры, боевые молоты и рекурсивные луки.

### src_cs/Game/Rigging

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `AaaHumanoidRigProfileCSharp.cs` — AAA Humanoid Rig Profile defining canonical bone chains, 3-joint twist dispersion specs, anatomical ROM clamps, pole vector offsets, and distance-based Rig LOD tiers.
- `AaaRigAnimationSyncCSharp.cs` — C# AnimationTree & AAA SkeletonModifier3D synchronization bridge: - Tracks stance-phase gait weights (left/right foot plant) from locomotion velocity - Drives two-hand offhand grip IK influence smoothly during weapon combos - Feeds hit-impact recoil impulses into chest/spine modifiers.
- `FingerCurlAndWeaponSocketRigCSharp.cs` — C# SkeletonModifier3D for procedural finger curl presets (proximal/intermediate/distal) and shield-arm defensive brace IK offset.
- `HumanoidRetargetAndPoseSnapshotCSharp.cs` — Runtime pose snapshot & ragdoll-to-animation recovery blender for AAA hit reactions and seamless death/knockdown transitions.
- `SecondaryMotionSpringRigCSharp.cs` — Secondary motion Verlet spring-bone simulator for AAA cloaks, hair, armor tassets, and weapon scabbards with capsule body collision pushout.
- `SwingTwistAndFootLockRigCSharp.cs` — Real-time AAA SkeletonModifier3D rig solver in C#: - Gimbal-lock-free Swing-Twist decomposition & 3-joint forearm/shin twist dispersion - Stance-phase foot locking + pelvis drop + clamped ankle surface-normal tilt - 5-bone Spine/Neck/Head LookAt aim-offset distribution with slew rate limiting.

### src_cs/Game/Systems

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `CombatDamageEngine.cs` — Детерминированный боевой конвейер расчёта урона на readonly-структурах без аллокаций в куче.
- `DungeonGeneratorCSharp.cs` — Процедурный C#-генератор секторов/подземелий: разбиение комнат, минимальное остовное дерево (Prim MST) и прокладка L-образных коридоров на плоской сетке байтов.
- `NativeObjectPool.cs` — Высокопроизводительный zero-GC пул объектов на базе стека O(1) с предзаполнением и телеметрией.
- `NativeSpatialGrid.cs` — Кэш-дружественная пространственная хеш-сетка 2D XZ на структурах и ArrayPool для запросов ближайших врагов/объектов без GC-аллокаций.
- `SaveSystemCSharp.cs` — Атомарная система сохранений на System.Text.Json с проверкой целостности SHA-256.

### src_cs/Game/VisualAudio

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `AcousticOcclusionBridgeCSharp.cs` — Performs 3D physics raycast probing around the listener to estimate indoor enclosure, Sabine RT60 reverberation, and direct source-to-listener wall occlusion.
- `AdaptiveMusicSynthCSharp.cs` — Real-time procedural Nordic modal music synthesizer backed by AudioStreamGenerator. Generates a D-Dorian / A-Aeolian drone, bowed tagelharpa motif, war drums, and ice chimes.
- `AtmosphereAndSkyDirectorCSharp.cs` — Drives WorldEnvironment, DirectionalLight3D, Aurora Sky Shader, and FogVolume density from physical Nordic time-of-day, blizzard intensity, and ambient temperature.
- `BinauralSpatialAudioCSharp.cs` — Computes Woodworth spherical-head ITD (Interaural Time Difference), ILD, and head-shadow lowpass parameters for 3D spatialized sound sources.
- `CinematicCameraFxCSharp.cs` — Controls Camera3D 6-DOF trauma shake, underdamped spring FOV punch on parry/dash, and smooth Depth-of-Field focal tracking.
- `ComputeShaderBridgeCSharp.cs` — Manages local RenderingDevice compute pipelines for blizzard particles and snow footprint heightmaps. Falls back cleanly to CPU buffers when running under Compatibility/OpenGL or headless mode.
- `DynamicAudioBusDirectorCSharp.cs` — Builds and modulates the Godot AudioServer bus hierarchy (Master, SFX, Ambience, Music, CavernReverb) with real-time cavern reverb, blizzard low-pass occlusion, and combat ducking.
- `LightingRigAndShadowBudgetCSharp.cs` — Enforces a strict GPU light & shadow budget (<= 12 active OmniLight3D, <= 4 shadow-casting) with smooth distance fade and zero per-frame allocations.
- `ProceduralFoleyBankCSharp.cs` — Real-time procedural PCM audio synthesizer backed by AudioStreamGenerator. Generates snow footsteps, metallic parry clangs, Karplus-Strong bow twangs, and UI chimes with pre-allocated voice pools and zero per-frame heap allocations.
- `ProceduralMaterialLibraryCSharp.cs` — Central factory and cache for Nordic PBR and ShaderMaterial presets (sparkle snow, glacial refractive ice, freezing fjord water, hearth fire, and runic steel).
- `ScreenSpaceFrostOverlayCSharp.cs` — Full-screen CanvasLayer controller for frost_hit_postprocess.gdshader, driving hypothermia border crystals, damage chromatic aberration, and parry shockwave pulses.
- `SpatialAmbienceEmitterCSharp.cs` — Manages spatialized 3D ambient emitters (hearths, waterfalls, howling ridge vents) with distance-based voice culling so distant emitters stay silent and zero-cost.
- `VfxDecalAndShockwavePoolCSharp.cs` — Pre-allocated object pool for 3D shockwave rings and frostburst impact crystals. Uses custom procedural ArrayMesh geometry (zero primitive meshes).
- `WeaponTrailRibbonMeshCSharp.cs` — Builds a smooth Catmull-Rom spline weapon slash ribbon mesh in real time with zero primitive meshes and pre-allocated control point ring buffers.
- `WeatherLightningAudioBridgeCSharp.cs` — Schedules arctic storm lightning flashes and computes realistic cold-air thunder delays (324 m/s at -12C), triggering rumble callbacks on arrival.

### tests/integration

Проверки исходного проекта. Использовать как основу регрессионных тестов.

- `test_world_smoke.gd` — Определяет `test_winter_world_loads_and_frees_cleanly`.

### tests/smoke

Проверки исходного проекта. Использовать как основу регрессионных тестов.

- `test_performance_regression.gd` — Определяет `test_deterministic_combat_and_thermal_step_within_cpu_budget`, `test_mod_sandbox_blocks_path_traversal_and_tres_execution`.

### tests/unit

Проверки исходного проекта. Использовать как основу регрессионных тестов.

- `test_aaa_character_rig.gd` — Определяет `run_all`.
- `test_advanced_combat_and_anim.gd` — Определяет `test_posture_deflect_core_mash_penalty_and_guard_break`, `test_combo_dag_core_buffering_and_cancel_window`, `test_combat_ik_math_core_two_bone_and_fabrik`.
- `test_animation_library_builder.gd` — Определяет `test_procedural_animation_library_has_all_combat_clips`, `test_skeleton_ik_rig_builder_creates_humanoid_bones`.
- `test_av_binaural_and_weather_fx.gd` — Определяет `test_binaural_spatial_panner_itd_ild_and_shadow`, `test_weather_lightning_and_aurora_fx`, `test_voice_and_howl_formant_synth`.
- `test_av_polish_and_materials.gd` — Определяет `test_procedural_pbr_material_kit_caches_all_surfaces`, `test_cinematic_lighting_rig_enforces_light_and_shadow_budget`, `test_ambient_wind_and_hearth_synth_offline_pcm`.
- `test_boss_phase_and_codex.gd` — Определяет `test_boss_phase_transitions_and_volley_fan`, `test_exploration_codex_tracking_and_serialization`.
- `test_camera_and_snow_accumulation.gd` — Определяет `test_cinematic_camera_fx_director_trauma_and_fov`, `test_snow_accumulation_surface_updater_carving_and_deposit`, `test_combat_impact_audio_router_dispatches_all_events`.
- `test_camera_cinematic_and_visor.gd` — Определяет `test_visor_animator_transitions_moods_and_hit_flash`, `test_camera_cinematic_rig_switches_modes_and_zooms`, `test_enemy_visual_builder_builds_wolf_archer_and_boss_rigs`.
- `test_combat_and_statuses.gd` — Определяет `test_damage_calculator_combo_and_crit`, `test_status_effects_tick_and_expire`.
- `test_content_registry_and_day_night.gd` — Определяет `test_registry_rejects_duplicate_ids_and_broken_loot_refs`, `test_day_night_wraps_and_computes_night_cold`.
- `test_crafting_and_abilities.gd` — Определяет `test_crafting_checks_campfire_and_consumes_ingredients`, `test_ability_cooldown_stamina_and_frost_shield`.
- `test_dialogue_and_combat_status.gd` — Определяет `run_all`.
- `test_dialogue_model.gd` — Определяет `test_dialogue_branching_and_requirement_gating`.
- `test_enemy_ai_models.gd` — Определяет `test_perception_detects_moving_target_and_decays`, `test_tactics_windup_fires_once`.
- `test_enemy_spawner_and_archetypes.gd` — Определяет `test_enemy_spawner_resolves_all_five_archetypes`.
- `test_fuel_and_biome_hazard_models.gd` — Определяет `test_campfire_fuel_burn_and_stoke`, `test_biome_hazard_phases_and_exposure`, `test_stash_and_loadout_serializer_roundtrip`.
- `test_full_synergy_review.gd` — Определяет `run_all`.
- `test_hitbox_and_combo.gd` — Определяет `test_melee_cone_and_aoe_geometry`, `test_combo_chain_rhythm_and_reset`, `test_equipment_loadout_modifiers`.
- `test_ice_cavern_and_longhouse.gd` — Определяет `test_longhouse_mesh_has_dual_surfaces_and_valid_aabb`, `test_watchtower_node_contains_beacon_and_collision`, `test_ice_cavern_crystal_cluster_and_arch_geometry`.
- `test_ik_and_spring_dynamics.gd` — Определяет `test_two_bone_ik_reaches_target_and_respects_lengths`, `test_fabrik_chain_converges_and_preserves_bone_lengths`, `test_spring_dynamics_converges_to_target`.
- `test_mesh_merger_and_props.gd` — Определяет `test_biome_prop_generators_produce_valid_array_meshes`.
- `test_motion_warping_and_pose_blend.gd` — Определяет `test_two_bone_ik_keeps_bone_lengths_accurate`, `test_fabrik_chain_reaches_within_tolerance`, `test_clamped_look_at_respects_max_yaw_and_pitch`.
- `test_native_cpp_bridge.gd` — Определяет `test_bridge_initializes_and_provides_thermal_fallback`, `test_bridge_evaluates_tactics_and_flow_direction`.
- `test_parametric_mesh_and_cloth.gd` — Определяет `test_parametric_mesh_builder_produces_valid_surfaces`, `test_nordic_architecture_and_cloth_nodes`.
- `test_parry_stagger_and_squad.gd` — Определяет `test_perfect_parry_block_and_guard_break`, `test_squad_coordinator_tokens_and_flank_slots`.
- `test_pool_metrics_and_combat_components.gd` — Определяет `test_pool_metrics_hit_rate_and_peak`, `test_hurtbox_attack_id_deduplication`.
- `test_procedural_gait_and_trails.gd` — Определяет `test_biped_and_quadruped_gait_cycles`, `test_weapon_trail_catmull_rom_and_expiration`.
- `test_quest_chain_and_stat_comparison.gd` — Определяет `test_quest_chain_unlocking_and_rewards`, `test_stat_comparison_weapon_and_armor`.
- `test_quest_system.gd` — Определяет `run_all`.
- `test_quick_slots_and_landmarks.gd` — Определяет `test_quick_slot_consumes_item_and_restores_hp_and_warmth`, `test_zone_landmarks_build_all_six_composite_structures`.
- `test_save_and_mod_security.gd` — Определяет `test_save_service_zlib_roundtrip_and_plain_compat`.
- `test_save_migration_v2.gd` — Определяет `test_v1_migrates_to_v2_and_rejects_v3`.
- `test_secondary_motion_and_hitstop.gd` — Определяет `test_combat_hitstop_and_recoil_triggers_slowdown_and_recovers`, `test_combat_parry_deflect_applies_shield_and_weapon_impulse`.
- `test_shrine_ballistics_and_atmosphere.gd` — Определяет `test_shrine_blessing_activation_and_cooldown`, `test_projectile_ballistics_and_enemy_telegraph`, `test_atmosphere_lighting_and_inventory_sort`.
- `test_spatial_grid_and_telemetry.gd` — Определяет `test_spatial_hash_grid_upsert_query_and_remove`, `test_combat_telemetry_rolling_dps_and_crit_rate`.
- `test_survival_inventory_quests.gd` — Определяет `test_temperature_cools_in_winter_and_warms_near_fire`, `test_inventory_stacking_and_consumable_usage`, `test_quest_tracker_completes_objective`.
- `test_visual_audio_systems.gd` — Определяет `test_atmosphere_math_core_day_night_aurora_and_kelvin`, `test_audio_mix_core_stems_and_occlusion`, `test_lod_prop_controller_hysteresis`.
- `test_weather_front_model.gd` — Определяет `test_weather_front_determinism_and_ranges`.
- `test_world_and_poisson.gd` — Определяет `test_poisson_respects_min_distance_and_determinism`.

### tools

Инструменты разработки и проверки ресурсов.

- `audit_resources.gd` — Определяет `_init`, `_scan_dir`.


---

## С___.md

# С   — полная документация Horror

> Собранный документ со всеми разделами лора, геймдизайна, персонажей, сцен, локаций и технической философии проекта.

---

## aaa\ADR.md

# Целевые границы

~~~text
Horror.Logic/
  <Feature>/                 правила, события, контракты
  Save/                      документы и миграции
src/
  framework/modules/         точка сборки приложения
  game/<feature>/            адаптеры, ресурсы, сцены
  ui/                        представления, ввод
test/src/                    контракты, регрессии, движок
~~~

## 01 · Сборки и вертикальные срезы
Контекст — Godot загружает скрипты по существующим путям. Решение — две сборки, разделение Bootstrap и Presentation по пространствам имён внутри Horror. Альтернатива — три сборки с переносом всех скриптов. Последствия — нет миграции сцен ради нового имени, направление зависимостей внутри Horror проверяем отдельно.
Как это упрощает добавление новой механики — правило и его тест независимы от Godot, адаптер располагается рядом с ресурсом.

## 02 · Композиция
Контекст — Services различает приложение и сцену. Решение — оставить два времени жизни, разрешать зависимости на границе дерева и передавать их чистым объектам в конструктор. Порядок отказа от Bootstrap.Instance — мосты меню, взаимодействия, фабрики противников, аудио. Альтернатива — новый DI-контейнер и вторая модель времени жизни. Последствия — существующие обращения нужно убирать по одному модулю. IEventBus для уведомлений, явные команды IGameRepo для запроса действия.
Как это упрощает добавление новой механики — новый обработчик подписывается на тип события, издатель остаётся прежним.

## 03 · Контент
Контекст — редактор уже понимает Resource. Решение — оставить каталоги .tres и проверять id при построении индекса. Указатели на сцены по возможности PackedScene, для ленивой загрузки — идентификатор каталога. Альтернатива — перенос всех ресурсов в JSON. Последствия — строковые значения на границах старых файлов требуют проверки до преобразования в доменные типы.
Как это упрощает добавление новой механики — новый тип оружия или двери задаётся данными.

## 04 · Сохранения
Контекст — существуют плоские v1 и чанки. Цель — общий кодек System.Text.Json с генерацией метаданных, проверкой целостности и миграциями до применения данных. Альтернатива — два файла с раздельной записью суммы и документа. Последствия — одна атомарная замена, старые версии требуют отдельных тестов. Контрольная сумма обнаруживает случайную порчу.
Как это упрощает добавление новой механики — ISaveChunkProvider отвечает только за свой фрагмент.

## 05 · Пакеты, тесты и анализ
Контекст — [локальные версии NuGet](BASELINE.txt). Решение — сохранить LogicBlocks 5.16.0 и Introspection 2.2.0 с их генераторами, GoDotTest 1.6.1 и Shouldly 4.3.0. Один тестовый раннер проверяет и сборку Logic, и Godot. Альтернатива — xUnit v3 и дублирование фикстур для движка. Ограничение — тесты требуют запуска Godot. Для быстродействия нужен отдельный процесс без движка. Использовать NetAnalyzers из SDK 10.0.405. Сторонние наборы правил оценивать отдельно по полезным находкам для Godot, особенно по владению узлами.
Как это упрощает добавление новой механики — одна команда выполняет проверки правил, контрактов и интеграции.

## 06 · Язык
Контекст — latest меняет поведение между SDK. Решение — C# 14 и net10.0 централизованно, проверка типов при сборке, обязательные partial для Godot. Альтернатива — копировать настройки в каждый проект. Последствия — обновление языка отдельно от обновления SDK.
Как это упрощает добавление новой механики — новый проект наследует правила сборки.

## Владение файлами сохранений

Меню и консоль читали данные через игровой адаптер. Чтение перенесено в Framework, контракты и кодек остаются в Logic. Отдельная сборка для одного адаптера увеличила бы число проектов. Фоновая работа использует только System.IO и кодек. Отмена удаления перемещает файлы в том же каталоге, после аварийного выхода могут остаться файлы .undo.

Как это упрощает добавление новой механики — новый провайдер сохраняет собственный блок данных без изменений в меню и коде отмены удаления.


---

## aaa\AUDIT.md

# Паспорт и аудит, 19.12.2026
[Исходные команды и пакеты](BASELINE.txt) · [Карта сцен](SCENES.md)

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


---

## aaa\JOURNAL.md

# Журнал (добавлять записи в конец)

## 2026-12-19 · База d199028

Цель — воспроизводимый старт. Гипотеза — инкрементальная сборка скрывает диагностику, а часть тестов меню отсутствует в отчёте. Эксперимент — Rebuild и подключение шести классов к TestClass. Измерение — 88 предупреждений, 183 → 213 обнаруженных тестов, 1 сбой ConfirmCancelBacks. Вывод — переход отмены зависел от обработчика UI. Перенос в контроллер дал 213/213. Следующий шаг — сверить изолированный импорт и сборку с локальной копией.

## 2026-12-19 · Завершение Godot

Цель — устранить 0xC0000005 при выходе. Гипотеза — финализатор массива вызывает godotsharp_array_destroy после отключения interop. Эксперимент — отдельно освободить результаты запросов и временные массивы, затем очистить реестр и ссылку на Bootstrap, убрать статические материалы, дождаться финализаторов только при выходе из приложения. Локальная GodotSharp 4.8.0 содержит IDisposable на нетипизированном Array, оператор Array<T> → Array возвращает поле обёртки. Использовать приведение только для собственных временных результатов.

Измерение — освобождения временных объектов оказалось недостаточно. После очистки остались две пары AudioStreamWAV / AudioStreamPlaybackWAV. Перенос голосов в меню и остановка при скрытии дали 5/5 чистых завершений с --verbose (420, 600, 300, 480, 900 кадров). Отдельный импорт без плагинов и запуск с системным хранилищем сертификатов прошли, 214/214, обе сборки и проверка формата успешны. Вывод — сбой в этой серии не воспроизводится. Конкретный экземпляр массива не установлен. Осталось предупреждение weapon_switch. Дальше — сравнить с графическим запуском, проверить команды паузы и сохранения.

## 2026-12-19 · Автозапуск и звук

Цель — сразу показать игру. Гипотеза — CanvasLayer заставки переживает скрытие Control. Эксперимент — две записи --write-movie по 150 кадров, 30 fps, 1080p на RTX 3070. В 1.67 с до правки видна заставка, после правки с 1.0 с видны уровень и HUD. В первом кадре остаётся вспышка меню. Исходная PCM дорожка имела сигнал лишь в кадрах 0–1. После добавления синтезированного weapon_switch сигнал в кадрах 11–21 (0.37–0.73 с), пик 4135/32768, без цифрового клиппинга. MP4 проверены через Video Understanding. Измерение времени кодирования не позволяет судить о frame pacing. Оба прогона без действий игрока, атаки и микс боя ещё не измерены. Следующий шаг — команда запуска без промежуточного кадра меню.

## 2026-12-19 · Сессия, звук и взаимодействие

Цель — не терять прогресс при паузе и загрузке. Гипотеза — повторное событие Starting очищает инвентарь после восстановления. Эксперимент — в Debug через --autostart --smoke-session проверить замок и карту, сохранить из паузы, очистить инвентарь, загрузить, проверять предмет ещё 60 кадров. Первая версия дала SMOKE FAIL Restored inventory lost the keycard. После удаления повторного события получен SMOKE PASS. Ресурсы звука экипировки оставались у голосов, пока Dispose не начал явно останавливать их и сбрасывать Stream.

Итог — 221/221, чистые Debug и Release, формат и изолированный импорт. 2 000 seed относятся к модели замка, не к полным прохождениям. 100 циклов паузы проверены в GameLogic. В сценарии движка нет сообщений о ресурсах при выходе. Тесты боевых сцен сообщают о недостающих enemy_death, enemy_head_hit, enemy_hurt. Следующий шаг — защитить целостность сохранений.

## Проверка сессии и границ модулей

Цель — проверить переходы и сохранность прогресса. Гипотеза — прямой вызов GameOver пропускает ошибки обработки смерти. Эксперимент — обнулить здоровье через Damage после загрузки, проверить паузу и возрождение. Измеряем результат по SMOKE PASS и отсутствию ошибок движка. Отдельно проверяем отмену чтения слотов, байты неизвестной версии и превью. Следующий шаг — сверить запуск из чистого индекса с локальной копией.
Итог — 253/253, Debug и Release без предупреждений, формат чистый. Оба смоука прошли после добавления hurt.wav. Чистый импорт прошёл с локальным кэшем NuGet. При локальном импорте HotReloadAssemblyWatcher дважды сообщил об ошибке таймера.


---

## aaa\MIGRATION.md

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
3. Открыть ресурсы в редакторе, сверить связи сцен и autoload. Обновлять настройки проекта через редактор. Сверить пути по [карте](SCENES.md).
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


---

## aaa\SCENES.md

# Прямые зависимости сцен на d199028 с локальными изменениями

Сцена | Скрипты и дочерние сцены
---|---
src/app/App.tscn | src/app/App.cs, src/game/Game.tscn
src/framework/Bootstrap.tscn | src/framework/Bootstrap.cs, src/framework/components/GameComponentManager.cs
src/game/enemy/Enemy.tscn | src/game/enemy/Enemy.cs, src/game/combat/Hitbox.cs
src/game/Game.tscn | src/game/Game.cs, src/game/World.tscn, src/ui/MainMenu.cs, src/ui/Hud.cs, src/ui/PauseMenu.cs, src/ui/GameOverMenu.cs
src/game/interaction/PickupItem.tscn | src/game/interaction/PickupItem.cs
src/game/interaction/SimpleInteractable.tscn | src/game/interaction/SimpleInteractable.cs
src/game/player/Player.tscn | src/game/Player.cs
src/game/World.tscn | src/game/World.cs, src/game/enemy/Enemy.tscn
src/Main.tscn | src/Main.cs
src/ui/MainMenu.tscn | src/ui/MainMenu.cs


---

## ADD_A_SYSTEM.md

# Adding a system

Recipes for extending the project. Each one is intentionally short, and none of
them requires editing the code of an existing system.

Read [`ARCHITECTURE.md`](ARCHITECTURE.md) first for the layer map.

---

## 1. A pure game rule (no engine types)

Put it in `Horror.Logic`. It is unit-testable without a scene.

1. Add a repository interface + implementation next to its peers:

```csharp
// Horror.Logic/Stamina/StaminaRepo.cs
public interface IStaminaRepo : IDisposable
{
  IReadOnlyValue<float> Value { get; }
  void Drain(float amount);
}
```

2. If it has behaviour with states, add a logic block, splitting each state into
   its own file (see `Horror.Logic/Enemies/EnemyLogic*`):

```csharp
[Meta]
[LogicBlock(typeof(State), Diagram = true)]
public partial class StaminaLogic : LogicBlock<StaminaLogic.State>, IStaminaLogic
{
  public override Transition GetInitialState() => To<State.Fresh>();
  public class Data { /* tunables */ }
}
```

3. Declare inputs/outputs as nested `record struct`s
   (`StaminaLogic.Input.cs`, `StaminaLogic.Output.cs`).
4. Write the states in `StaminaLogic.State*.cs`.
5. Add a test in `test/src/StaminaLogicTest.cs` (copy the shape of
   `test/src/EnemyLogicTest.cs`).

## 2. An engine-side feature

Put nodes and components in `src/game`, and drive them from a logic block.

```csharp
public sealed class StaminaComponent : Component           // centralized pattern
{
  public StaminaComponent(Player player) : base(player) { }

  // Ready() runs from the base constructor, so read the owner through Owner.
  protected override void Ready()
  {
    var player = GetOwner<Player>();
    _repo = Bootstrap.Instance.Services.Get<IStaminaRepo>();
    SetPhysicsProcess(true);
  }

  protected override void PhysicsProcess(double delta) { /* … */ }
}
```

Register it from the node that owns it (`Player._Ready`) next to the other
components. Components are pumped by the single `ComponentManager`, so thousands
of them cost one set of engine callbacks.

## 3. Make it saveable

One file, one registration:

```csharp
// src/game/save/StaminaChunkProvider.cs
public sealed class StaminaChunkProvider : ISaveChunkProvider
{
  public string ChunkId => "stamina";
  public int Order => 70;                                  // pick a free slot
  public void Capture(SaveDocument document) => document.SetChunk(ChunkId, new StaminaSaveChunk { … });
  public void Restore(SaveDocument document) { … }
  public void ResetForNewGame() { … }
}
```

Add the chunk POCO to `Horror.Logic/Save/SaveDocument.cs`, then publish the provider
from the node that owns the state — no existing file changes:

```csharp
// in the node that owns the stamina, e.g. its _Ready
Bootstrap.Instance.Services.Contribute<ISaveChunkProvider>(new StaminaChunkProvider(_staminaRepo));
```

`Game` collects everything published (`Services.GetAll<ISaveChunkProvider>()`) and
orders it by `Order`, so publication order does not matter and `Game.cs` stays
untouched. `SaveDocument.CurrentVersion` and existing chunk ids stay untouched, so
old saves keep loading. The registered chunks are logged once per level load
(`Чанки сохранения: …`) — check that line if a new chunk does not seem to be saved.

## 4. Content (a level, an item, an objective)

Content is a `.tres` entry, not code.

* **Level** — add a `Level_XX.tscn` under `src/game/level/` and add a
  `LevelDefinition` entry to `LevelCatalog.tres` (a missing entry is fine: the
  `<id>.tscn` convention is the fallback).
* **Item** — add an `ItemDefinition` to `ItemCatalog.tres`, then place a
  `PickupItem.tscn` and set `ItemId`.
* **Objective** — add an `ObjectiveDefinition` to `ObjectiveCatalog.tres` with one
  rule: `RequiredItemId`, `RequiredEnemyKind` or `RequiredFlag`. Set
  `AutoActivate` to have it active from the start of a run. It completes itself
  from gameplay events.
* **Enemy kind** — register a `PackedScene` in `IEnemyFactory` (the default kind
  comes from `World.EnemyScene`) and set `enemy_type` metadata on a spawn marker.
* **Weapon** — add a `WeaponDefinition.tres` next to the others, then add it to the
  weapons array in `WeaponCatalog.tres`. Its `Melee` field is the profile used
  while it is equipped (a pistol whip, a bayonet), so a new firearm is one file.
* **Melee style** — a `MeleeDefinition.tres`: damage, reach, swing arc, windup and
  recovery, combo length and finisher, stamina cost, guard numbers. Reference it
  from a weapon's `Melee` or from `WeaponCatalog.Unarmed` (bare hands).
* **Hitbox** — a `Hitbox` area on the damageable body, on physics layer 6, with the
  zone it represents. See section 7.

## 5. A console command

Register it from the module that owns the feature; commands are grouped by module
in `helpme`:

```csharp
public override void RegisterCommands(GameConsole console, ModuleContext context)
  => console.RegisterCommand("stamina", args =>
  {
    if (context.Services.TryGet<IStaminaRepo>(out var stamina))
      context.Logger.Log($"Стало: {stamina!.Value.Value:0}");
  }, "stamina — показать выносливость");
```

Framework-wide commands live in `src/framework/modules/*`; gameplay commands in
`GameplayCommandModule`.

## 6. A framework module

Only when you add a new *global* subsystem (a new engine manager):

```csharp
public sealed class AnalyticsModule : GameModule
{
  public override string Name => "Аналитика";
  public override int Order => 45;                     // between Options and Save

  public override void RegisterServices(ModuleContext context)
  {
    var analytics = new AnalyticsManager(context.Logger);
    context.Services.RegisterApp(analytics);
  }

  public override void Dispose() { /* release manager */ }
}
```

Then add one line to `src/framework/modules/ModuleCatalog.cs`. That file is the
only boot-path list in the project.

## 7. A damageable body with hit zones

Anything implementing `IDamageable` can be hit; hits land on zones when the body
carries hitboxes:

1. Add `Hitbox` (`Area3D`, script `src/game/combat/Hitbox.cs`) nodes as children of
   the body and set `Zone` (`Body`, `Head` or `Limbs`).
2. Set each hitbox's **collision layer to 6** (bit value 32). Bullets and melee
   sweeps trace layers 1 and 6 only — the body capsule stays out of the way, so
   the zone is exact instead of guessed from how high the ray hit.
3. Put one `CollisionShape3D` inside each hitbox, placed on that part of the body.
4. Optional: `KnockbackMultiplier` and `StaggerMultiplier` tune how that zone
   reacts (head hits push less and ring the bell longer, by default).

A body without hitboxes is still hurtable — `Enemy.EnsureHitboxes` adds a body
hitbox mirroring the collision shape at spawn. Reacting to a hit (knockback,
flinch, stagger, death) is up to the body: see `Enemy.ApplyDamage`.

## 8. Sounds

`AudioManager.LoadStream` looks for `res://assets/audio/sfx/<name>.wav`, then
`.ogg`, then `.mp3`, and warns once per missing name — so an empty project simply
stays silent. Combat asks for `gunshot`, `shotgun`, `dry_fire`, `reload`,
`reload_end`, `weapon_switch`, `melee_swing`, `melee_heavy_swing`, `melee_hit`,
`hurt`, `parry`, `block`, `block_hit`, `no_stamina`, `enemy_hurt`,
`enemy_head_hit`, `enemy_death`. Drop files with those names in and they play;
nothing needs wiring.

---

## Checklist before calling it done

1. `dotnet build` — no errors.
2. `dotnet build -c Release` — the shipping configuration still compiles.
3. `godot --headless --run-tests --quit-on-finish` — no new failures.
4. Run the game and confirm the feature in the editor (`--autostart` jumps
   straight into a level). Use `trace on` in the console (F12) if you need
   per-frame detail — never leave unconditional per-frame `GD.Print`/`Trace`
   calls on a hot path.


---

## ARCHITECTURE.md

# Horror — architecture

A first-person horror game on Godot 4.8 + C# (.NET 10), built so that **adding a
system never means editing the systems that already exist**. This document
describes the layers, the boot path, the extension points, and the commands used
to verify a change.

## Layers

```mermaid
flowchart TB
  subgraph L["Horror.Logic — pure C#, no Godot"]
    LB["LogicBlocks<br/>App / Game / World / Player / Enemy / Weapon"]
    RP["Repositories<br/>Game / Player / World / Enemy / Inventory<br/>Interaction / Objective / Weapon"]
    BUS["IEventBus<br/>damage, pickups, kills, flags, level loads"]
    SAV["ISaveChunkProvider<br/>+ SaveSystem"]
    SES["ISessionFlags"]
  end

  subgraph F["src/framework — engine + global lifetime"]
    BOOT["Bootstrap (autoload)<br/>ModuleHost + ModuleCatalog"]
    SVC["Services<br/>app scope + scene scope + validation"]
    MOD["Modules: Logging, Scene, Input, Events, Audio,<br/>Content, Options, Save, Blackout, Console,<br/>Debug, GameplayCommands"]
    FW["Managers: SceneManager, SaveManager, OptionsStore,<br/>AudioManager, GameConsole, InputBindingStore,<br/>DebugPanel, BlackoutOverlay, ComponentManager"]
  end

  subgraph G["src/game — shells and content"]
    CTRL["Controllers: Game, World, Player, Enemy,<br/>PlayerProvider, SpawnDirector"]
    CMP["Components (central ComponentManager):<br/>movement, mouse look, camera FX, interaction, weapon"]
    INT["Interactables: PickupItem, SimpleInteractable"]
    CAT["Catalogs (.tres): LevelCatalog, ItemCatalog,<br/>ObjectiveCatalog, WeaponDefinition"]
    SAVE["Chunk providers: player, session, world,<br/>inventory, objectives, weapon"]
  end

  UI["src/ui — Hud, MainMenu, PauseMenu, SettingsPanel, GameOverMenu"]

  BOOT --> SVC
  MOD --> FW
  BOOT --> MOD
  CTRL --> CMP
  CTRL --> LB
  CTRL --> CAT
  CMP --> RP
  LB --> RP
  RP --> BUS
  SAVE --> SAV
  RP --> SAV
  LB --> SES
  UI --> RP
  UI --> BUS
```

* **`Horror.Logic`** (separate assembly) holds every decision: state machines,
  repositories, events, save orchestration. It has no Godot reference, so it is
  unit-testable without a scene.
* **`src/framework`** owns engine lifetime: the `Bootstrap` autoload, the service
  registry, the modules, and the managers that touch the engine.
* **`src/game`** holds the thin node shells that feed input into logic blocks and
  turn their outputs into engine side effects, plus all content.
* **`src/ui`** renders state that comes from repositories; it never reaches into
  gameplay nodes.

## Boot sequence

`Bootstrap` (autoload, `res://src/framework/Bootstrap.tscn`) is a composition root
and nothing more:

1. `_EnterTree`
   * build `ModuleHost` from `ModuleCatalog.CreateDefaults()`
   * `RegisterServices` for every module (create + register app-scoped services)
   * `Initialize` for every module (subscriptions, files, child nodes)
2. `_Ready`
   * `RegisterCommands` for every module (console surface)
   * `AutoAcceptQuit = false`, optional `--autostart` smoke path
3. `_Process` pumps `IGameModule.Process` (used by the debounced options save)
4. `_ExitTree` flushes and disposes modules in reverse order

Module order lives in one file: `src/framework/modules/ModuleCatalog.cs`.

### Module lifecycle

```csharp
public interface IGameModule : IDisposable
{
  string Name { get; }
  int Order { get; }                                   // smaller boots first
  void RegisterServices(ModuleContext context);        // create + register
  void Initialize(ModuleContext context);              // wire side effects
  void RegisterCommands(GameConsole console, ModuleContext context);
  void Process(double delta);
  void Dispose();                                       // reverse order
}
```

## Service scopes

`Services` implements `IServiceRegistry` with two scopes:

| Scope | Registered by | Cleared | Use for |
| --- | --- | --- | --- |
| **app** | `RegisterApp<T>` from a module | never | logging, audio, options, saves, event bus, catalogs |
| **scene** | `RegisterScene<T>` (alias `Register<T>`) from nodes | on `SceneManager.SceneChangeAccepted` | session repositories owned by `App`/`Game`/`World` |

`Get<T>`/`TryGet<T>` resolve **scene first, then app**. Dependencies can be
declared up front and checked once:

```csharp
services.Require<IGameRepo>();
services.Require<IPlayerRepo>();
services.Require<IWorldRepo>();
// later, once the scene is ready:
Bootstrap.Instance.ValidateServices();   // logs every missing name in one line
```

`App._EnterTree` declares the session requirements and `App._Ready` validates
them, so a forgotten registration shows up as a clear log line at startup instead
of an exception in the middle of a level.

## Event bus

`IEventBus` (app-scoped, `Bootstrap.Instance.Events`) is the decoupling point for
cross-system reactions. Events are plain structs with no engine types:
`LevelLoaded`, `PlayerDamaged`, `PlayerDied`, `EnemyDied`, `ItemPickedUp`,
`ItemRemoved`, `InteractionFocusChanged`, `ObjectiveChanged`, `FlagSet`.

```csharp
using var subscription = events.Subscribe<GameEvents.ItemPickedUp>(
  e => GD.Print($"picked up {e.ItemId}"));
events.Publish(new GameEvents.ItemPickedUp("battery", 1));
```

Two properties of the bus are load-bearing:

* **Publishing allocates nothing.** Handlers live in an immutable snapshot array
  that is replaced on subscribe/unsubscribe, so `Publish` never copies the list
  (`test/src/EventBusTest.cs:PublishingDoesNotAllocate` measures this directly).
  A subscriber may therefore subscribe or unsubscribe *while* an event is being
  delivered.
* **One bad subscriber cannot take down the rest.** Each handler call is isolated;
  the exception goes to `EventBus.OnHandlerError`, which `EventsModule` points at
  the game log at boot (the logic layer has no logger of its own, by rule 1). With
  no sink set it goes to `Console.Error`, so a failure is never silent.

## Saving

`SaveSystem` holds `ISaveChunkProvider`s and nothing else:

```csharp
public interface ISaveChunkProvider
{
  string ChunkId { get; }        // stable id inside the document ("player", …)
  int Order { get; }             // capture/restore order
  void Capture(SaveDocument document);
  void Restore(SaveDocument document);
  void ResetForNewGame();
}
```

A system that owns saveable state **publishes its own provider to the container**
and does not edit `Game`:

```csharp
// in the node that owns the state
Bootstrap.Instance.Services.Contribute<ISaveChunkProvider>(new WorldChunkProvider(this));
```

`Game` then fills the save system from everything published —
`services.GetAll<ISaveChunkProvider>()` — and orders it by each provider's `Order`,
so publication order does not matter. The six chunks in play are logged once per
level load (`Чанки сохранения: player, session, world, inventory, objectives,
weapon`), which is how a system silently dropping out of a save becomes visible.
`Services.Contribute`/`GetAll` exist for this: unlike `Register`, several
contributions of one type coexist and they are dropped with the scene.

Chunk ids and the document version are unchanged, so saves written before this
refactor still load (v1 legacy files are upgraded).

**Writes are atomic.** `SaveManager.Write` assembles the file at `<slot>.json.tmp`
and then moves it over the real name, so a crash, a full disk or a killed process
cannot leave a half-written slot where a good save used to be; `Delete` clears a
stray staging file too.

The `weapon` chunk stores the whole loadout: the current slot plus ammo per slot
(`WeaponSlotSaveChunk`). The old single-weapon fields are still written and read,
so a save from before the combat system loads with its weapon and ammo intact.

## Content catalogs

Content is data. `ContentModule` loads these and registers them app-scoped:

| Resource | Path | Read by |
| --- | --- | --- |
| `LevelCatalog` | `src/game/level/LevelCatalog.tres` | `World.ResolveLevelPath` |
| `ItemCatalog` | `src/game/items/ItemCatalog.tres` | `PickupItem`, `Hud` |
| `ObjectiveCatalog` | `src/game/objectives/ObjectiveCatalog.tres` | `Game.InstallObjectives` |
| `WeaponCatalog` | `src/game/weapons/WeaponCatalog.tres` | `ContentModule`, `WeaponComponent` |

`WeaponCatalog` is the player's loadout: an ordered list of `WeaponDefinition`s
(a firearm profile plus its melee profile) and the bare-hands `MeleeDefinition`
used as a fallback. Adding a weapon is a `.tres` and one array entry.

`World` also accepts a `LevelCatalog` export and falls back to the
`res://src/game/level/<id>.tscn` convention, so old level ids keep working.

Enemies are spawned by `SpawnDirector` from `enemy_spawn` markers; a marker may
carry `enemy_type` metadata to select a kind from `IEnemyFactory`, which defaults
to the scene exported on `World`.

### Enemy perception budget

An enemy does **not** trace a ray every physics frame. `PerceptionCadence`
(`Horror.Logic/Enemies`) decides when a sight sample is due (default 0.15 s, set by
`Enemy.SightSampleInterval`) and the view keeps using the last answer in between, so
the cost stops scaling with the frame rate. Two further guards:

* distance is recomputed every frame (nearly free, and the AI needs it for its
  ranges) but the ray is traced only for a player within `Enemy.SightRange` —
  default twice the detect range, so an enemy that has already noticed the player
  does not lose it exactly on the detect radius;
* every enemy starts its cadence at a different phase (from its instance id), so a
  room full of them does not trace all the rays on the same frame.

`PerceptionCadence` lives in the logic layer and is unit tested
(`test/src/PerceptionCadenceTest.cs`); `Enemy` only feeds it the frame delta and the
ray result.

## Combat

One system covers firearms and hand-to-hand, split along the usual line:

| Piece | Where | What it does |
| --- | --- | --- |
| `WeaponStats`, `MeleeStats` | `Horror.Logic/Combat/CombatTypes.cs` | All tuning: fire mode, spread, falloff, damage, combo, guard. |
| `Ballistics` | `Horror.Logic/Combat/Ballistics.cs` | The maths: spread and bloom, damage falloff, hit-zone multipliers, combo damage, knockback impulse. |
| `CombatRules` | `Horror.Logic/Combat/CombatRules.cs` | What an incoming hit does through a guard (block, parry, stamina). |
| `CombatLogic` | `Horror.Logic/Combat/CombatLogic*.cs` | States: `Idle`, `Firing`, `Reloading`, `Blocking`, `Staggered`, `Dead`, `Meleeing.Windup`/`Recovery`. |
| `CombatRepo` | `Horror.Logic/Combat/CombatRepo.cs` | Slots and per-slot ammo, bloom, stance. Registered by `Game`. |
| `WeaponComponent` | `src/game/weapons/WeaponComponent.cs` | The driver: reads input, feeds `CombatLogic`, fires `HitscanResolver`, drives viewmodel and events. |
| `HitscanResolver` | `src/game/combat/HitscanResolver.cs` | Traces pellets, sweeps melee arcs, applies the numbers `Ballistics` produced. |
| `Hitbox` | `src/game/combat/Hitbox.cs` | One hit zone (`Body`/`Head`/`Limbs`) on a damageable body. |
| `ImpactEffects`, `WeaponView` | `src/game/combat/` | Pooled flashes, marks, tracers and blood; the procedural viewmodel. |

Rules that matter when extending it:

* **Bullets resolve against hitboxes, not the body capsule.** `HitMask` is
  `1 (World) | 32 (layer 6, hitbox)`. Give a damageable scene `Hitbox` areas on
  layer 6; a scene without any gets a body hitbox added by `Enemy.EnsureHitboxes`,
  so custom enemies are hurtable out of the box.
* **One input stream drives the fight**: `CombatLogic.Input.Tick(delta,
  triggerHeld, stamina)` plus discrete inputs (`LightAttack`, `HeavyAttack`,
  `Reload`, `Aim`, `Block`, `EquipSlot`, `Stagger`, `Die`). Nothing reads input
  more than once, so combat is deterministic and testable without the engine.
* **One button, two meanings**: `secondary` aims with a firearm and raises the
  guard with a melee slot (a parry when it is raised in time). `melee`/`heavy`
  swing the current slot's melee profile; mashing light attacks chains the combo.
* **Every weapon carries a melee profile**, so a rifle butt or a pistol whip is
  the same system with different numbers.
* Combat talks through `IEventBus`: `ShotFired`, `HitLanded`, `EnemyDied`,
  `PlayerDamaged`, `WeaponChanged`, `ReloadStarted`, `ReloadFinished`. The HUD
  listens to those and never polls the weapon.

## Gameplay systems and where they live

| System | Logic | Repository / service | Shell |
| --- | --- | --- | --- |
| Player locomotion | `PlayerLogic` | `IPlayerRepo` | `Player` + components |
| Enemy AI | `EnemyLogic` (Idle → Alert → Chase → Search → Attack → Dead) | `IEnemyRepo` | `Enemy` |
| Damage | — | `IDamageable`, `DamageInfo` | `Player`, `Enemy`, `Hitbox` |
| Combat | `CombatLogic`, `Ballistics`, `CombatRules` | `ICombatRepo`, `IWeaponRepo` | `WeaponComponent`, `HitscanResolver`, `WeaponView` |
| Interaction | — | `IInteractionRepo` | `InteractionComponent`, `IInteractable` |
| Inventory | — | `IInventoryRepo` | `PickupItem`, `Hud` |
| Objectives / flags | — | `IObjectiveRepo`, `ISessionFlags` | `Hud`, `SimpleInteractable` |
| Level streaming | `WorldLogic` | `IWorldRepo` | `World`, `PlayerProvider` |
| App / game flow | `AppLogic`, `GameLogic` | `IAppRepo`, `IGameRepo` | `App`, `Game` |

## Verification

```bash
# compile everything (Debug includes the test suite)
dotnet build

# compile the shipping configuration (test/ is excluded)
dotnet build -c Release

# run the C# test suite headless
godot --headless --run-tests --quit-on-finish
```

Inside the editor: **F12** opens the developer console (`helpme` lists commands,
`debug_output on` enables logging, `trace on` enables per-frame tracing), **F1**
toggles the state/FPS overlay.

Diagnostics that helped find real bugs:

* `dotnet build` on a clean checkout — a `ProjectReference` into the git-ignored
  `_references/` folder used to break every fresh clone and CI run.
* `OptionsMenu` translated action names with `labels[action]`; adding a
  rebindable action without a label threw `KeyNotFoundException` at startup. It
  now falls back to the raw action name.


---

## CHANGELOG.md

# Changelog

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
- See [audit](aaa/AUDIT.md), [decisions](aaa/ADR.md) and [migration](aaa/MIGRATION.md).

## 2026-12-19 · Session and interaction

- Routed menu operations through session and application contracts. Loading a world no longer clears restored inventory.
- Released pooled audio streams on teardown and handled interrupted music fade-outs.
- Added persistent pickup and lock conditions and an in-engine regression scenario to CI.

## Исправления по аудиту игровой сессии

- Восстановление с откатом, контрольная точка текущего прохождения, проверка слотов и отмена удаления вместе с превью.
- Правила прохождения, инвентарь, бой, настройки и время жизни сервисов получили регрессионные проверки.
- Обычные переходы загружают PackedScene в фоне. Загрузка из сейва остаётся синхронной для отката.


---

## INTRO.md

# Вступление Horror

Вступление показывает тот же двор, что и главное меню. `BootIntro` проявляет фон и титры поверх сцены меню. После первого запуска карточка «PIPINSTALL0009» пропускается. Титр и янтарная линия затем плавно уступают место кнопкам, а движение фона продолжается. В режиме уменьшенного движения титр и линия проявляются на месте.

## Авторы и сторонние компоненты

- Фон `assets/ui/family_home.png` создан для меню по пользовательскому референсу частного дома.
- Шрифты Inter и Oswald поставляются по SIL Open Font License 1.1. Полные тексты находятся в assets/ui/fonts/Inter-license.txt и assets/ui/fonts/OFL.txt.
- Движок Godot распространяется по MIT. Сведения об атрибуции опубликованы на [официальной странице лицензии Godot](https://godotengine.org/license/).
- Эти сведения относятся к указанным компонентам. Лицензию самого проекта Horror определяет правообладатель.


---

## lore\README.md

# Лор и сюжет Horror

Рабочая папка для истории хоррор-триллера от первого лица. Файлы можно свободно дополнять. Подтверждённые идеи записаны отдельно от вопросов и вариантов, чтобы не потерять авторский замысел.

## С чего начать

- [Весь лор в одном файле](ВЕСЬ_ЛОР.md) — собранная версия всех разделов.

- [Основа истории](ОСНОВА.md) — жанр, герой, мир и тон.
- [Геймплейный дизайн](ГЕЙМПЛЕЙ.md) — психологический профиль, механика срыва, личный журнал, структура сюжета.
- [Мат и оскорбления в диалогах](МАТ_В_ДИАЛОГАХ.md) — использование нецензурной лексики как психологического инструмента, банк фраз, примеры сцен, правила применения.
- [Этапы сюжета](сюжет/ЭТАПЫ.md) — последовательность от дома до страшного события.
- [Сцены](сцены/СЦЕНЫ.md) — заготовки отдельных игровых эпизодов.
- [Персонажи](персонажи/ПЕРСОНАЖИ.md) — герой, мать и друг.
- [Локации](локации/ЛОКАЦИИ.md) — дом, путь к другу и будущий полуоткрытый мир.
- [Повороты и загадки](загадки/ПОВОРОТЫ.md) — открытые вопросы и место для будущих откровений.

## Как дополнять

Добавляй идею в ближайший раздел и помечай её как **основа**, **вариант** или **вопрос**. Когда сцена или персонаж разрастётся, можно создать отдельный файл в соответствующей папке и добавить ссылку в указатель. Изменения в истории удобно отражать также в этапах сюжета.


---

## lore\ВСЁ_В_ОДНОМ.md

# ВСЁ В ОДНОМ — полная документация Horror

> Собранный документ со всеми разделами лора, геймдизайна, персонажей, сцен, локаций и технической философии проекта.

---

## 1. Указатель лора (README)

# Лор и сюжет Horror

Рабочая папка для истории хоррор-триллера от первого лица. Файлы можно свободно дополнять. Подтверждённые идеи записаны отдельно от вопросов и вариантов, чтобы не потерять авторский замысел.

## С чего начать

- [Весь лор в одном файле](ВЕСЬ_ЛОР.md) — собранная версия всех разделов.
- [Основа истории](ОСНОВА.md) — жанр, герой, мир и тон.
- [Геймплейный дизайн](ГЕЙМПЛЕЙ.md) — психологический профиль, механика срыва, личный журнал, структура сюжета.
- [Мат и оскорбления в диалогах](МАТ_В_ДИАЛОГАХ.md) — использование нецензурной лексики как психологического инструмента, банк фраз, примеры сцен, правила применения.
- [Этапы сюжета](сюжет/ЭТАПЫ.md) — последовательность от дома до страшного события.
- [Сцены](сцены/СЦЕНЫ.md) — заготовки отдельных игровых эпизодов.
- [Персонажи](персонажи/ПЕРСОНАЖИ.md) — герой, мать и друг.
- [Локации](локации/ЛОКАЦИИ.md) — дом, путь к другу и будущий полуоткрытый мир.
- [Повороты и загадки](загадки/ПОВОРОТЫ.md) — открытые вопросы и место для будущих откровений.

## Как дополнять

Добавляй идею в ближайший раздел и помечай её как **основа**, **вариант** или **вопрос**. Когда сцена или персонаж разрастётся, можно создать отдельный файл в соответствующей папке и добавить ссылку в указатель. Изменения в истории удобно отражать также в этапах сюжета.


---

## lore\ГЕЙМПЛЕЙ.md

# Геймплейный дизайн

Этот документ собирает подтверждённые игровые механики и системы взаимодействия. Статусы (основа / вариант / вопрос) помогают отличать утверждённое от того, что ещё предстоит проработать.

## 1. Жанр и тон

**Подтверждено:**
* Жанр — психологический триллер от первого лица с социальным давлением, без классических монстров и скримеров.
* Главный страх — тотальное одиночество, обесценивание, выученная беспомощность и ощущение «я не хочу так жить».
* Цель — вызвать эмпатию к обычному парню через текст, звук, паузы и механики выбора, а не через дорогую графику.

**Открыто:**
* Природа угрозы (реальный человек, расстройство, семейная тайна, криминал).

---

## 2. Главный герой

**Подтверждено:**
* Возраст: 10–12 лет в прологе, 17–18 лет в основной игре.
* Максимально обычный, узнаваемый парень — не гений, не амбал, не карикатурный задрот.
* Находится под тихим постоянным психологическим давлением: буллинг, пассивная агрессия матери, обесценивание со стороны друга.

**Открыто:**
* Имя, точный возраст в каждом периоде, характер, цели, страхи, как изменился с детства.

---

## 3. Система психологического профиля (защитные механизмы)

**Статус:** основа

В начале игры (или органично в первых диалогах) определяется, как герой привык справляться со стрессом. Игрок выбирает не силу или ум, а реакцию:

| Вариант | Защитный механизм |
|---|---|
| «Я молчу» | Избегание |
| «Я отшучиваюсь» | Защитная ирония |
| «Я стараюсь угодить» | Угодничество |
| «Я виню себя» | Самообвинение |
| «Я злюсь» | Защитная агрессия |
| «Всё нормально» | Отрицание |
| «Я анализирую» | Интеллектуализация |

**Влияние профиля:**
* Доступные реплики в диалогах.
* Тон записей в личном журнале.

**Открыто:**
* Точный момент выбора профиля (начало игры или первые диалоги).
* Как именно профиль блокирует или открывает реплики.

---

## 4. Механика «Срыва» (ограничение агентства)

**Статус:** основа

Самая сильная механика игры. Игрок видит в диалоге «здоровый», правильный вариант ответа (например: «Мама, хватит меня контролировать»), но при нажатии:

1. Герой начинает запинаться. Текст на экране печатается с ошибками или зачеркивается.
2. Звучит учащённое сердцебиение, камера слегка дрожит.
3. NPC замечает слабость и бьёт ещё больнее: «Что ты бормочешь? Говори нормально или молчи».
4. «Здоровый» вариант исчезает. Игроку приходится выбирать из оставшихся унизительных вариантов (например: «Прости, я сейчас уберу»).

**Эффект:** мощнейшее чувство бессилия и эмпатии к герою.

**Открыто:**
* Первый конкретный диалог со срывом (мать или друг).
* Условия появления срыва и частота использования.

---

## 5. Личный журнал (в стиле The Last of Us)

**Статус:** основа

После ключевых сцен или выборов игра показывает страницу из тетради героя.

* Это не пересказ сюжета, а внутренний монолог, боль и попытки понять себя.
* Визуал: почерк меняется в зависимости от стресса (дрожащий, перечёркнутый, размазанный).
* Компенсирует простую графику — игрок «дорисовывает» эмоции в голове.

**Открыто:**
* Какие именно сцены сопровождаются записью.
* Как визуально связывать почерк с уровнем стресса.

---

## 6. Структура сюжета

**Статус:** основа

1. **Пролог (детство).** Мир глазами ребёнка. Всё выглядит благополучно, но сквозь детские игры просачиваются обрывки тревожных взрослых разговоров. Близкие говорят «мы любим тебя», но интонации и детали говорят об обратном.
2. **Переход.** Скачок во времени к 17–18 годам.
3. **Начало основной игры.** Бытовый, но напряжённый разговор с матерью на кухне. Выход во двор, обучение управлению.
4. **Эпизод со щенком.** Щенок убегает, герой идёт за ним и становится свидетелем чего-то странного или важного — первая трещина в иллюзии нормальности.
5. **Встреча с другом.** Казалось бы весёлое времяпрепровождение, но друг постоянно (даже «по-доброму») обесценивает чувства героя.
6. **Переломный момент.** Страшное или странное событие, меняющее восприятие всей «обычной жизни» и запускающее основной триллер.

**Открыто:**
* О чём именно были тревожные разговоры в детстве.
* Что именно видит или слышит герой, идя за щенком.
* Что именно является главным монстром / угрозой.
* Диалог с первым срывом.

---

## 7. Связанные материалы

* [Основа истории](ОСНОВА.md)
* [Этапы сюжета](сюжет/ЭТАПЫ.md)
* [Персонажи](персонажи/ПЕРСОНАЖИ.md)
* [Повороты и загадки](загадки/ПОВОРОТЫ.md)


---

## lore\загадки\ПОВОРОТЫ.md

# Повороты и загадки

## Разговоры в детстве

**Основа:** ребёнок слышит обрывки непонятных и немного тревожных разговоров, хотя внешне всё хорошо и близкие говорят, что любят его.

**Открыто:** кто и о чём говорит, что ребёнок понимает, имеют ли разговоры отношение к дальнейшим событиям и узнает ли игрок их смысл позднее.

## Щенок и находка

**Основа:** во время игры щенок убегает. Герой идёт за ним и что-то видит или слышит.

**Открыто:** куда убегает щенок, что именно замечает герой, связано ли это с другими загадками и когда происходит эта сцена относительно перехода во времени и встречи с другом.

## Первое открытие

**Основа:** герой узнаёт нечто важное до визита к другу.

**Открыто:** что именно, от кого или из чего он об этом узнаёт и к каким последствиям это приведёт.

## Страшное событие

**Основа:** после весёлого и обыденного начала происходит что-то страшное и странное.

**Открыто:** что случится, кто это увидит, что игрок будет знать в этот момент и как событие повлияет на героя.


## Первый «срыв»

**Статус:** вопрос

Игрок видит «здоровый» вариант ответа, но при нажатии герой запинается, текст зачеркивается, звучит сердцебиение, камера дрожит, а NPC замечает слабость и бьёт ещё больнее. Здоровый вариант исчезает, и игроку приходится выбирать унизительную реплику.

**Открыто:** конкретный диалог с первым срывом (мать или друг), условия появления и частота использования.
## Природа угрозы

**Направление:** приземлённый психологический триллер.

**Открыто:** источник угрозы, мотивы участников и степень неопределённости для игрока.

## Шаблон поворота

### Название

**Статус:** вариант / основа  
**Что узнаёт игрок:**  
**Когда и как:**  
**Что подводит к этому заранее:**  
**Как меняется цель героя:**  
**Открытые вопросы:**


---

## lore\локации\ДОМ_60М2_ПЛАН_BLENDER.md

# Дом героя · план 3D-локации на 60 м²

Одноэтажный частный дом семьи среднего достатка. Интерьер ухоженный и современный по бытовым меркам. Простые фасады, мебель из разных покупок, техника без показного дизайна и следы ежедневной жизни. Днём дом должен выглядеть привычным и безопасным. В сумерках знакомые предметы читаются по свету из кухни, звукам двора и силуэтам за стеклом.

Это рабочий план игровой локации. Размеры нужны для моделирования и проверки маршрутов.

## 1. Что берём из референсов

| Референс | Что использовать | Как адаптировать для дома |
| --- | --- | --- |
| Кухня с чайником и столом | Окно у обеденной зоны, чайник, хлеб, кружки, тёплая подвесная лампа | Матовые фасады цвета шалфея или тёплого серого, компактная плита, современный холодильник с несколькими магнитами, клетчатые шторы по краям окна |
| Комната с компьютером | Кровать рядом с учебным столом, игрушка на виду, полка с книгами | Один монитор, обычное настольное освещение, коробка с игрушками, школьные вещи. Компьютер и декор можно заменить вариантами для другого возраста |
| Спальня, гостиная и прихожая | Своя композиция у каждой комнаты, семейные фото, обувь и куртки у входа | Тканевый диван, плоский телевизор, недорогой модульный шкаф, зеркало и обувница. Одна старая вещь может пережить ремонт |
| Санузел и жилые комнаты | Компактная сантехника, естественное размещение мебели, стол для двоих или троих | Светлая плитка, стекло душевой, стиральная машина и текстиль. Потёртости локальные, например у дверной ручки или возле обувницы |
| Фасад из меню | Вертикальная обшивка, тёмные фронтоны, тёплое окно кухни и низкое крыльцо | Один этаж. Два фронтона над смежными стенами, между ними угловой вход под коротким свесом. Над жилыми окнами глухая обшивка. Кухня и вход узнаваемы со двора |

Во всём доме повторяются светлые стены, тёплое дерево среднего тона и тёмный металл в мелких деталях. Кухня получает мягкий зелёный акцент, гостиная — серо-бежевый текстиль, комната героя — один приглушённый цвет в постельном белье или коробках. Семейный характер лучше показывать вещами в использовании: ключи на блюдце, кружка рядом с чайником, резинка для волос у зеркала, игрушка у кровати.

## 2. Планировка по кадру меню

![Дом со стороны дорожки](../../../assets/ui/family_home.png)

**Главная привязка — крыльцо.** Стоя на дорожке лицом к двери, игрок видит слева два узких окна на уходящей в глубину стене, справа одно большое окно кухни. Входная дверь обращена к зрителю. Слева от неё спускается водосток, справа горит бра. Верхушки обоих фронтонов глухие. На втором уровне жилых помещений нет.

**Что принято для модели.** Угол между оконными стенами считаем прямым, дверь ставим на срезе под 45°. Ближнее узкое окно отдаём гостиной, дальнее — комнате героя. Это даёт ребёнку вид на яблоню, а из гостиной можно заметить движение у крыльца. За кухней размещаем санузел и спальню матери. Форма скрытых стен, назначение двух левых окон и точные размеры остаются проектными решениями. По одному перспективному кадру их нельзя установить однозначно.

### Вид сверху

План повёрнут относительно изображения. Стена с двумя окнами идёт слева сверху вниз, кухонная — по верхнему краю вправо. Камера меню смотрит с верхнего левого угла по диагонали в сторону дома. Разрывы с цифрами обозначают внутренние проходы.

```text
  камера ↘       фасад с кухонным окном
       крыльцо   ┌───────────┬──────[ К ]──────────┐
               ╱             │   стол и подвес     │
         вход ╱  прихожая    │       кухня         │
             │               │     рабочий ряд     │
             │               └── 1 ──┬─────────────┤
        [ Б ]│   гостиная       холл  2   санузел   │
             │               3       │             │
             ├───────────────┤       ├─────────────┤
             │               4       │             │
        [ Д ]│ комната героя │       5   спальня   │
             │               │       │    матери   │
             └───────────────┴───────┴────[ М ]────┘
                       задняя стена
```

Из входной двери игрок попадает в открытую прихожую на краю гостиной. Если пройти по диагонали мимо дивана, справа на плане откроется короткий холл. Из него можно повернуть к кухне или уйти в спальни. Так из двора через открытую дверь видны край ковра и тёплая стена, а кровати скрыты за поворотом.

### Размеры для черновой модели

**60 м² по внешнему контуру.** Взять прямоугольник 8,00 × 7,625 м площадью 61 м². От его верхнего левого угла отложить по обеим сторонам по √2 м (примерно 1,414 м) и соединить отметки. Срез убирает ровно 1 м², длина входной стены получается 2,00 м. Крыльцо вынесено наружу. При толщине наружных стен 0,25 м и перегородок 0,12 м сумма чистых площадей без порогов составляет **около 49,96 м²**. Прихожая учтена в гостиной.

Координаты ниже даны в метрах от воображаемого пересечения **внутренних** плоскостей двух оконных стен до среза. X растёт вправо, Y вниз по схеме. Внутренний прямоугольник 7,50 × 7,125 м. Внутренняя грань входной стены проходит между (0; 1,268) и (1,268; 0). Высоты измерять от чистого пола.

| Помещение | X от–до | Y от–до | Площадь, м² |
| --- | --- | --- | ---: |
| Гостиная с прихожей | 0–3,05 | 0–3,60 со срезом угла | 10,18 |
| Комната героя | 0–3,05 | 3,72–7,125 | 10,39 |
| Кухня | 3,17–7,50 | 0–2,25 | 9,74 |
| Санузел | 4,45–7,50 | 2,37–3,97 | 4,88 |
| Спальня матери | 4,45–7,50 | 4,09–7,125 | 9,26 |
| Холл | 3,17–4,33 | 2,37–7,125 | 5,52 |

### Окна и двери

| Метка | Расположение центра | Ширина × высота, м | Подоконник, м | Что видно снаружи |
| --- | --- | --- | ---: | --- |
| Б | Левая стена, Y = 2,43 | 1,20 × 1,35 | 0,90 | Две створки, светлая штора, растение, слабый свет настольной лампы |
| Д | Левая стена, Y = 5,48 | 1,20 × 1,35 | 0,90 | Такой же переплёт, растение, более тёмная комната |
| К | Верхняя стена, X = 5,20 | 2,75 × 1,55 | 0,75 | Широкое стекло, узкая правая створка, шторы в клетку, подвес, стул, полки и чайник |
| М | Задняя стена, X = 6,10 | 1,40 × 1,35 | 0,90 | Предложенное окно спальни вне ракурса меню |

Входная дверь 0,95 × 2,10 м по центру среза. Для первой проверки открывать внутрь к участку стены между входом и кухней. При высоте потолка 2,60 м над окнами остаётся 0,30–0,35 м. Не добавлять на две видимые стены окна холла, санузла или мансарды.

| № | Проход | Грань помещения и координата центра | Ширина в свету, м |
| --- | --- | --- | ---: |
| 1 | Холл → кухня | Нижняя стена кухни, X = 3,75 | 0,90 |
| 2 | Холл → санузел | Левая стена санузла, Y = 3,17 | 0,80 |
| 3 | Гостиная → холл | Правая стена гостиной, Y = 2,98 | 1,00 |
| 4 | Холл → комната героя | Правая стена комнаты, Y = 4,50 | 0,85 |
| 5 | Холл → спальня матери | Левая стена спальни, Y = 5,10 | 0,85 |

Проходы 1 и 3 оставить открытыми для света и голоса из кухни. Двери спален открывать внутрь комнат. В санузле проверить открывание к свободной стене. Высота внутренних проёмов 2,05 м. Холл шириной 1,16 м оставить без мебели. На пути от входа до кухни сохранить минимум 0,90 м между коллизиями.

Крыльцо шириной около 2,00 м и глубиной 1,20 м развернуть параллельно двери. Две широкие ступени, миска и потёртый мяч слева от них при взгляде с дорожки. Отражение бра попадает на мокрые плиты. Под левыми окнами низкие кусты, дальше яблоня и забор. Оставить у стены свободный проход для щенка.

### Расстановка и характер комнат

**Кухня.** Ориентир для всей расстановки — вид с дорожки. Сразу за стеклом поставить стол 1,05 × 0,60 м длинной стороной вдоль окна, ближе к его левой половине. Над столом подвес с тёплым непрозрачным плафоном, нижний край на высоте около 1,55 м. Два стула у торцов, спинку одного развернуть к стеклу. Между столом и рабочей поверхностью оставить 1,05 м. На противоположной стене за проёмом 1 собрать ряд глубиной 0,60 м от X = 4,35 до 7,45. По порядку разместить мойку, рабочую поверхность, плиту, узкую тумбу и холодильник. Открытые полки с банками и чайник должны попадать в просвет между шторами. При взгляде под углом правый простенок может не скрыть холодильник. Проверить луч от камеры через центр стекла до столешницы. При ракурсе 45° луч дойдёт до X ≈ 6,85 м на передней кромке столешницы. Если холодильник попадает за чайник, переставить его в начало ряда у прохода и проверить открывание дверцы. Место матери у столешницы проверить с порога и со двора.

**Гостиная и вход.** Переход от плитки к ламинату отделяет прихожую. Участок пола от двери до прохода 3 оставить свободным. Под ближним окном поставить низкий двухместный диван 1,70 × 0,80 м со спинкой ниже подоконника. Напротив на перегородке кухни закрепить телевизор. Лампу поставить у дальнего подлокотника. Крючки и ключницу разместить на глухом участке кухонной стены со стороны входа вне хода полотна. Проверить из игры, что куртки не закрывают ручку и выключатель.

**Комната героя.** Стол 1,15 × 0,58 м поставить под дальним узким окном, кровать 0,90 × 2,00 м вдоль задней стены, шкаф у перегородки гостиной ближе к окну. В центре сохранить квадрат 1,20 × 1,20 м для игры. Ребёнок видит с пола ветки яблони, у стола — забор и двор. Крупный монитор старшей версии сместить к краю стола, чтобы сохранить узнаваемый силуэт окна. Если герой вернётся сюда спустя годы, коробка с отломанной защёлкой переедет с пола на шкаф.

**Спальня матери.** Изголовье у стены санузла, кровать 1,40 × 2,00 м смещена вправо. До задней стены остаётся около 1,04 м. Под окном низкая корзина с бельём. Шкаф с раздвижными дверями у стены холла за зоной открывания двери. На тумбе книга с закладкой и зарядный кабель. Через дверь из холла видны край кровати и свет от заднего окна.

**Санузел.** Душ 0,90 × 0,90 м у правого торца, вдоль стены кухни — компактная раковина, узкая стиральная машина и унитаз. При выступе чаши 0,65 м остаётся 0,95 м до противоположной стены. Проверить открывание двери и люка машины по отдельности и вместе. Матовая плитка, белая сантехника, однотонные полотенца. Освещение от потолочного плафона и зеркала.

### Как проверить сходство до детализации

1. На черновой модели поставить камеру у дорожки вблизи биссектрисы угла. Подобрать расстояние и поворот до совпадения вертикалей углов, линии цоколя и двух коньков с фоном меню. Сначала сравнивать общий силуэт, затем размеры проёмов.
2. Наложить исходный кадр меню с половинной прозрачностью. В кадре слева направо должны читаться дальнее окно, ближнее окно, водосток, дверь, бра и кухонное окно. Если перспектива расходится, сначала проверить камеру. Ширину мебели и дверей сохранять в реальном масштабе.
3. Включить только подвес, подсветку столешницы, лампу гостиной и бра. Кухня самая яркая, ближнее окно мягче, дальнее темнее. Проверить, что видимые полки, растения и спинка стула принадлежат реальным предметам внутри дома.
4. Пройти обратный маршрут. От кухонного стола видны дорожка и двор, из комнаты героя — яблоня, с порога при выходе — ступени и миска справа. Ни одна перегородка не упирается в стекло. С обеих высот взгляда игрок узнаёт место, которое видел в меню.

## 3. Игровой маршрут и постановка

Маршрут ниже нужен для проверки пространства. Возраст героя в эпизоде с матерью и возвращение в тот же дом остаются открытыми по [описанию сцен](../сцены/СЦЕНЫ.md).

1. **Комната героя.** С точки старта видны игрушка или мяч, дверь и полоса света из холла. Простое взаимодействие с предметом учит осматриваться и подбирать вещи.
2. **Холл.** Кухню можно опознать по звуку посуды и свету в дверном проёме. Из детской виден свет на полу холла. Чтобы увидеть мать и стол, нужно выйти из комнаты и повернуть к кухне.
3. **Кухня.** Оставить игроку место у стола, где можно слушать мать и смотреть в окно на двор. Её лёгкое беспокойство можно передать короткой паузой в бытовом разговоре или взглядом в сторону калитки.
4. **Крыльцо и двор.** От двери читаются ступени, дорожка и калитка. Мяч у крыльца и свободный участок травы дают повод попробовать бег и простое взаимодействие. Если эпизод со щенком будет во дворе, угол дома даёт естественную точку, где щенок на мгновение скрывается из виду.
5. **Выход на улицу.** За калиткой достаточно обозначить край дороги и силуэты соседних домов. Так ясно, куда позднее продолжится путь к другу.

Для оценки масштаба поставить в Blender две камеры на высоте глаз примерно **1,32 м** и **1,65 м**. Это рабочие значения для прогона детской и старшей перспективы. Сравнить вид на столешницу, дверные ручки, щенка у ног и калитку. Перспективу проверить с тем же углом обзора, что в игре.

## 4. Сборка в Blender

| Этап | Что сделать | Критерий готовности |
| --- | --- | --- |
| 1. Черновая геометрия | Поставить единицы в метрах. Собрать пол, стены, перегородки, проёмы, крыльцо, дверные полотна и двор из простых форм. Поставить обе камеры | Из комнаты можно дойти до кухни и калитки. Мебель задана габаритами, двери открываются, углы и ширина прихожей проходят проверку |
| 2. Архитектура | Заменить черновые формы стенами с толщиной. Сделать оконные откосы, рамы, плинтусы, стыки фасада, кровлю, водосток и ступени | Фасад узнаётся по двум фронтонам, входу и кухонному окну. Нет видимых щелей между модулями и освещения сквозь непрозрачные стены |
| 3. Мебель | Сначала собрать кухонный стол, кухонные модули, кровати, диван и шкафы. Затем поставить мелкие бытовые предметы по комнатам | Габариты мебели правдоподобны, у стола можно отодвинуть стул, спальни выглядят по-разному |
| 4. Материалы | Подготовить переиспользуемую штукатурку, фасадную доску, ламинат, плитку, пластик и ткань. Контактные следы добавить у пола, ручек и дверей | Масштаб рисунка согласован между комнатами. Дерево, ткань и металл различаются по бликам даже при мягком свете |
| 5. Свет и звуковые позиции | Собрать обычный дневной свет и вариант сумерек с кухонной лампой. Разместить точки источников посуды, разговора, шагов у крыльца и звуков улицы | Днём дом уютный. В сумерках сохраняется читаемый путь. Голос из кухни можно локализовать по направлению |
| 6. Интерактив и экспорт | Разделить статические объекты, двери и предметы. Задать точки вращения на петлях. Экспортировать в Godot и назначить упрощённые коллизии | Масштаб совпадает. Игрок проходит маршрут с обеими высотами камеры. Двери, предметы и свет можно менять по отдельности |
| 7. Проверка качества | Сделать контрольные кадры и запись прохода. Перепроверить материалы, силуэты, свет, коллизии и стабильность кадра в игре | Можно пройти от комнаты до калитки без застревания. Игровые ориентиры читаются при дневном свете и вечером |

### Как организовать сцену

- Коллекции по назначению: оболочка, двери и окна, мебель по комнатам, двор, освещение и камеры. Детскую и старшую версии декора хранить отдельно, если сюжет вернётся к дому спустя годы.
- Повторять одинаковые окна, ручки, планки и плиты через связанные экземпляры. Доски обшивки показать геометрией у углов и проёмов, дальние участки собрать материалом.
- Камеры и свет для презентационных кадров хранить отдельно от геометрии для игры. Для игры подходят отдельные части `HouseShell.glb`, `HouseProps.glb` и `Yard.glb` в общем масштабе и с общей точкой привязки.
- Для дверей оставить локальную точку вращения на петле, для переносимых предметов — удобную точку привязки. Статическую геометрию и коллизии именовать так, чтобы видно было комнату и назначение объекта.
- Плоским стенам и полу достаточно простых коллизий. Для мебели важнее проверить реальные проходы, чем повторять геометрией ручки, дверцы и отдельные ножки.
- В Blender сделать по одному контрольному кадру с крыльца, из комнаты героя и с порога кухни. К обратной связи прикладывать скриншот черновой сцены сверху, чтобы изменения интерьера можно было соотнести с маршрутом.

## 5. В каком порядке тратить время

**Сначала** собрать дом, крыльцо и двор в правильном масштабе, серые габариты мебели, проходы и простую постановку света. **Затем** довести комнату героя, кухню и выход во двор. Именно их игрок увидит с близкого расстояния в первой последовательности. **После** заполнить гостиную, спальню матери и санузел, собрать вторую версию света и довести фасад со стороны калитки.

Первый результат для оценки — игровой проход от игрушки в комнате до кухонного стола и калитки. Для него важны высота взгляда, понятные двери, естественное освещение и повседневные предметы, которыми, кажется, только что пользовались.


---

## lore\локации\ДОМ_60М2_ПЛАН_ГРАФИКИ.md

# Родной дом. План улучшения графики и каталог бесплатных ассетов

Цель — приблизить игровой дом к [кадру главного меню](../../../assets/ui/family_home.png) при взгляде с дорожки и сохранить качество на высоте глаз ребёнка внутри. Исходный дом занимает 60 м² по внешнему контуру. Для следующей версии целимся примерно в 82 м², сохраняя пять помещений, два фронтона, угловой вход, два узких окна слева и широкое кухонное окно справа. Семья живёт здесь сейчас: дерево местами выцвело, на пороге есть следы обуви, кухня и санузел в рабочем состоянии. Тревога появляется через свет, звук и поведение знакомого пространства.

План относится к визуальному обновлению локации. Сценарий с матерью и щенком сюда не входит.

## Исходное состояние

Проверены [генератор Blender](../../../art/home/build.py), [сцена Godot](../../../src/game/level/home/FamilyHome.tscn), [параметры импорта](../../../src/game/level/home/FamilyHouse.glb.import) и игровые кадры у крыльца, кухни и детской из предыдущего прогона. Кадры фиксируют исходное качество, замеры производительности предстоит провести перед первым изменением.

| Зона | Что есть | Что менять первым |
| --- | --- | --- |
| Двор | Трава из треугольников на плоском основании, кроны и кусты набраны процедурной геометрией | Сохранить поверхность и коллизию. Заменить травинки группами из нескольких прототипов, совместить цвет почвы и травы. Доработать силуэт яблони в ракурсе меню |
| Фасад, крыша и дорожка | Основные формы читаются. Генератор создаёт текстуры цвета 512² и задаёт грубость числом. UV выбираются отдельно для каждой грани по её основной оси | Начать с пробного участка у двери и водостока. Проверить направление волокон на откосах и срезе фасада. Добавить PBR-карты и вариацию влажности |
| Кухня и детская | Расстановка работает из первого лица. На кадре кухни пересвечен плафон. Блики и фактура крупных поверхностей однородны | Снизить яркость плафона, настроить отдельный источник под ним. Добавить карты грубости и нормалей на столешницу, стену, пол и текстиль |
| Освещение | Процедурное небо, направленный свет, локальные лампы, SSAO, SSIL, свечение и обычный туман. Узла LightmapGI в сцене нет | Проверить мягкое заполнение от неба, контактные тени и локальный туман отдельными сравнениями |
| Экспорт | Дом и двор в одном GLB, дверь в отдельном. Импорт уже генерирует Mesh LOD. Генератор сцены перезаписывает TSCN | Отделить обновляемые модели и данные от настроек декалей, света и эффектов. Сохранить UID, коллизию, выход во двор и флаг двери |

## P0. Расширить дом и исправить фасад

### Черновой контур и планировка

Текущая версия тесная по оценке игрока. Сначала расширить геометрию и проверить её в игре, затем фиксировать размеры под новую развёртку, декали и световые карты. [План на 60 м²](ДОМ_60М2_ПЛАН_BLENDER.md) остаётся описанием исходной версии.

| Зона | Новый ориентир для черновой модели | Как проверить |
| --- | --- | --- |
| Контур | **9,40 × 8,80 м** до среза. Отложить **1,55 м** по каждой стороне угла и соединить отметки. Итоговая площадь **≈ 81,5 м²** без крыльца. Это рабочее предложение для проверки в игре | Сохранить один этаж, позицию входа относительно трёх окон и два фронтона. Сравнить силуэт при прежней высоте камеры и FOV |
| Прихожая и холл | Холл 1,35 м в свету. У двери площадка около 1,80 × 1,80 м, свободная от шкафа и дуги полотна. После расстановки мебели на основном маршруте сохранить минимум 1,10 м | Пройти от двери до кухни и детской. У входа развернуться, при открытом полотне вернуться с крыльца |
| Кухня | Увеличить глубину примерно с 2,25 до 3,15 м. Сохранить стол у правого широкого окна. Между рабочим рядом и стульями оставить 1,10–1,20 м в наиболее тесном месте | Обойти стол и пройти к мойке при отодвинутом стуле. С дорожки видны подвес, стол и полки |
| Гостиная и детская | Увеличить ширину левого крыла с 3,05 до примерно 3,60 м. Оставить свободный пол у игрушек, отодвинуть точку старта от кровати и шкафа | Из детской с высоты глаз 1,32 м легко увидеть выход. В гостиной можно пройти между диваном и столиком |
| Санузел и спальня матери | Увеличить глубину санузла примерно с 1,60 до 1,90 м. В спальне проверить проход вдоль кровати, у двери и открытого шкафа | Пройти к душу мимо раковины. В спальне разворот у кровати не упирается в мебель |

Размеры уточнить после выставления перегородок, мебели и коллизий. Ширину набрать смещением стен и переразметкой проходов. Размеры мебели, рост персонажа и высоту потолка сохранить для первого сравнения. Обновить проёмы, рамы, крышу, ступени, коллизии и точки маршрута вместе с новым контуром.

### Правки по приложенным кадрам

| Что видно в текущей модели | Что изменить по референсу меню |
| --- | --- |
| На обоих скатах вдоль наклонных кромок видны светлые зубцы. Над дверью тяжёлый выступ из планок и несколько пересекающихся линий в стыке крыши | Проверить пересечения геометрии кровли, фронтонных досок и подшивки. Закрыть торцы планкой, сделать непрерывный край свеса и аккуратную ендову. После устранения артефактов добавить читаемый рельеф рядов черепицы |
| Перед дверью две широкие плиты с резкими выступами по краям | Собрать компактное крыльцо с площадкой и двумя читаемыми ступенями. Верхняя площадка даёт место открыть дверь и отойти. Согласовать свесы досок, высоту ступеней и наклон коллизии |
| Кусты тянутся вдоль стен плотной полосой, трава темнеет отдельными треугольниками | Сгруппировать посадки пятнами. Оставить просветы у стен, открытый цоколь у ступеней и чистый край дорожки. Добавить отдельные низкие растения и почву между кустами |
| Окна выглядят тёмными проёмами с толстыми рамами. В кухонном окне главной деталью становится высокий светлый предмет | Уточнить ширину рам и глубину откосов. С контрольного ракурса расположить за стеклом подвес, край стола, чайник и полки. Холодильник сместить из центральной части окна. Добавить шторы по бокам и слабый блик стекла |
| Фасад в модели читается ровным серо-коричневым пятном, у бра и на дорожке мало световых акцентов | Добавить вариацию оттенка досок, тёплое пятно под бра и локальный мокрый блик на плитах. Оставить фасад темнее кухни, как в меню |

Первый кадр показывает модель сверху и в другом освещении. Для приёмки повторить ракурс меню на уровне глаз со стороны дорожки. Отдельно пройти новый дом в Godot с закрытой и открытой входной дверью. Этап завершён, когда тесные места устранены по результатам прохода, а крыша и фасад читаются без светлых зубцов, щелей и пересечений.

## Бесплатные ассеты с прямыми ссылками

Основной набор берём из CC0. Правила опубликованы в [лицензии Poly Haven](https://polyhaven.com/en/license) и [лицензии ambientCG](https://docs.ambientcg.com/license/). В таблице ссылки ведут на карточки с выбором формата и разрешения.

| Приоритет | Где скачать | Что взять для дома |
| --- | --- | --- |
| P0 | [Poly Haven · Grass Medium 01](https://polyhaven.com/a/grass_medium_01) | Получить несколько пучков для края дорожки. Есть сухая вариация цвета и карта прозрачности. Исходная сборка тяжёлая. В игру готовить отдельные лёгкие прототипы |
| P0 | [Poly Haven · Grass Medium 02](https://polyhaven.com/a/grass_medium_02), [Grass Bermuda 01](https://polyhaven.com/a/grass_bermuda_01) | Сравнить силуэты на высоте глаз. Выбрать низкую основу газона и второй тип для некошеных зон. Сухой вариант сделать из одной из карт базового набора |
| P0 | [Poly Haven · Wood Planks Grey](https://polyhaven.com/a/wood_planks_grey) | PBR-основа для вертикального фасада и забора. Сделать два варианта цвета из одного набора. Проверить, чтобы швы скана не пересекали геометрические стыки досок |
| P0 | [ambientCG · Paving Stones 036](https://ambientcg.com/view?id=PavingStones036) | Донор фактуры камня и мха для существующих плит. Сохранить крупный размер и раскладку плит из меню. Проверить повторяющиеся швы исходного скана перед переносом |
| P0 | [Poly Haven · Kloppenheim 04](https://polyhaven.com/a/kloppenheim_04), [Pine Picnic](https://polyhaven.com/a/pine_picnic) | Первый HDRI для холодного пасмурного вечера и тумана, второй для проверки при нейтральном дневном освещении. Начать с 2K EXR |
| P1 | [Poly Haven · Moss 01](https://polyhaven.com/a/moss_01) | Исходник для небольшой декали или карты маски у цоколя, стыков плит и водостока. Подготовить прозрачный край и карту грубости |
| P1 | [ambientCG · Plaster 001](https://ambientcg.com/view?id=Plaster001), [Planks 037 A](https://ambientcg.com/view?id=Planks037A) | Мелкая фактура крашеной стены и тёплый деревянный пол. Проверить размер рисунка в метрах |
| P1 | [ambientCG · Roofing Tiles 001](https://ambientcg.com/view?id=RoofingTiles001) | Сравнить рисунок с кровлей меню. Сохранить геометрию коньков и свесов. Использовать скан на скатах при совпадении масштаба |
| P2 | [Poly Haven · Wooden Table 02](https://polyhaven.com/a/wooden_table_02), [Side Table 01](https://polyhaven.com/a/side_table_01) | Возможная замена кухонному столу и тумбе. Перед импортом проверить высоту, силуэт в окне и ширину прохода |

На Fab использовать карточки из [каталога Quixel](https://www.fab.com/sellers/Quixel%20Megascans) с пометкой Free, скачиваемыми исходниками и подходящей лицензией. Для названий Wet Grass Clump, Peeling Paint и Moss Edge конкретные бесплатные карточки не подтверждены. Пакеты для Unreal не требуются для выполнения плана. По [Fab Standard License](https://www.fab.com/eula?lang=en) допустимо встраивать приобретённые ресурсы в распространяемую игру. Свободное распространение исходного ассета отдельно ограничено. Перед публикацией исходников проверять конкретную карточку, формат и лицензию.

Для каждого принятого ассета записать название, автора, карточку, лицензию на дату скачивания, исходное разрешение, локальное имя и внесённые изменения. Хранить исходники отдельно от игровых текстур. Для первой проверки брать 1K для растительности и 2K для фасада и дорожки. Повышать разрешение по сравнению кадров, если при приближении виден недостаток.

## План работ

### 0. Зафиксировать исходную картинку и утвердить расширение

- Сделать в игре кадры при одинаковых FOV и экспозиции. Точки съёмки — дорожка по ракурсу меню, ступени, кухня у окна и детская на высоте 1,32 м.
- Замерить на одном маршруте в Release среднее и 95-й процентиль времени кадра, время GPU, количество отрисовок и примитивов, память текстур и время первого входа. Записать платформу, GPU, разрешение и настройки масштабирования. Сначала использовать текущий ПК и 1080p. Ориентир для 60 FPS — 16,7 мс на кадр, окончательный бюджет зависит от выбранного целевого ПК.
- Разметить в Blender зону первого прохода. В кадр должны попасть крыльцо, две стены, дорожка, яблоня, окно кухни и участок газона.

Перед этапом 1 собрать расширенный дом из простой геометрии, проверить маршруты и сравнить фасад с меню. После утверждения перенести коллизии и точку старта, затем повторить кадры и замеры. Это отделит влияние новой планировки от изменений материалов и освещения.

### 1. Двор и подход к крыльцу

- Сохранить землю, наклонную коллизию ступеней и форму дорожки. Сделать три прототипа низких пучков и один сухой. Плотность задавать масками в Geometry Nodes: вдоль плит низко и разреженно, у забора плотнее, на ступенях и под домом ноль. Случайность зафиксировать seed. Использовать разный поворот и небольшой разброс масштаба, сажать пучки на поверхность без воздушных зазоров.
- Экспортировать отдельные прототипы и трансформы пакетов по участкам. В Godot сравнить MultiMesh по типу травы и участку с простыми пакетными мешами. Избежать единого MultiMesh на весь двор. Проверить alpha scissor или alpha hash на мерцание кромок, а тени оставить там, где они заметны в движении. [LOD и MultiMesh в Godot](https://docs.godotengine.org/en/4.8/tutorials/3d/mesh_lod.html).
- На главной яблоне сохранить крупные ветви. Крону собрать из небольших ориентированных групп листьев. Дальние деревья доводить после сравнения с фасадом. Мокрота читается локально в швах и колеях дорожки. Сделать основную поверхность шероховатой, а пятна после дождя более гладкими. Проверить отражение бра с уровня дорожки и с крыльца.

**Приёмка** — силуэты пучков различимы у ступеней, трава не пересекает проход, при движении не мерцает, плитка отражает тёплое пятно бра.

### 2. Материалы, декали и перенос карт

- В Blender сделать один пробный пролёт фасада вместе со скошенным входом, откосом и водостоком. На длинных досках направить UV вдоль волокон. На цоколе, штукатурке и переходных деталях сравнить проекцию по трём осям с обычной развёрткой. Проверить, чтобы смешивание проекций не разворачивало рисунок дерева вокруг углов и не удваивало стыки.
- Базовый пайплайн — CC0 PBR, маски и Blender. Если Substance Painter уже есть, использовать его на двери и пролёте фасада для масок грязи, полировки ручек и стёртых краёв. Designer нужен, только если требуется повторяемая параметризация семейства материалов. Скан с картами и Smart Material Painter — разные форматы. В Godot передавать итоговые карты. [Экспорт Substance Painter](https://experienceleague.adobe.com/en/docs/substance-3d-painter/using/export/export).
- В офлайн-сцене использовать мелкий displacement только на крупных планах. Для игры запечь трещины и волокна в tangent-space Normal, контактные детали в отдельную AO, цвет в Base Color без освещения. Крупный рельеф, который меняет силуэт, оставить геометрией. Height Mapping в Godot имитирует глубину и не тесселирует сетку. Оценить его на одном материале и убрать при артефактах в скользящем ракурсе. [Запекание в Cycles](https://docs.blender.org/manual/en/5.0/render/cycles/baking.html) · [Высота и PBR в Godot](https://docs.godotengine.org/en/4.8/tutorials/3d/standard_material_3d.html).
- Цвет и эмиссия в sRGB, Normal в формате OpenGL, AO/Roughness/Metallic в линейном пространстве. Упаковка ORM — R для AO, G для Roughness, B для Metallic. Проверить направление нормалей переносным источником и работу карт при смене света. Combined оставить для офлайн-сравнения и не использовать как Base Color.
- Добавить несколько проектируемых узлов Decal у цоколя, под водостоком и на нижней части забора. Ограничить размеры проектора и слои принимающих мешей, проверить обратную сторону стен и затухание вдали. У отслоившейся краски маска уместна, если отделка действительно крашеная. Если декаль постоянно нужна на одном месте, сравнить с запечённой маской на самом материале. [Decal в Godot 4.8](https://docs.godotengine.org/en/4.8/tutorials/3d/using_decals.html).

**Приёмка** — во время подхода к двери фактура сохраняет масштаб и ориентацию. Видимы разные степени влажности, вокруг порога и водостока заметны следы эксплуатации.

### 3. Свет от двора до детской

- Сделать контрольный кадр в Blender Cycles. Сравнить холодное рассеянное небо, слабый контровой Area Light и тёплый кухонный подвес. Держать экспозицию постоянной между вариантами. Объём для офлайн-кадра ограничить боксом во дворе. В игре начать с холодного неба, мягкого направленного заполнения и локальных ламп. Добиться читаемости тёплой кухни через стекло до добавления тумана.
- В Forward+ проверить тонкий локальный FogVolume вдоль забора и в дальнем углу двора. Оставить воздух в доме чистым на спокойном этапе. Обычный туман может служить облегчённым вариантом. Лучи настраивать прямыми источниками: LightmapGI и SSIL не дают непрямой подсветки объёмному туману. [Объёмный туман](https://docs.godotengine.org/en/4.8/tutorials/3d/volumetric_fog.html) · [Environment](https://docs.godotengine.org/en/4.8/classes/class_environment.html).
- Провести A/B LightmapGI против текущей сцены. Сделать неперекрывающийся UV2 у стен, пола и стационарной мебели. Пробами проверить игрока и полотно двери. У источника, который должен меняться по сценарию, оставить динамический прямой свет. Проверить отсутствие следа закрытой двери в запечённых тенях, а также засветку углов и окна в открытом и закрытом состоянии. Траву и отдельное дверное полотно оставить вне статического запекания. Проверить повторный импорт и сохранность ресурса световой карты. [Запекание LightmapGI](https://docs.godotengine.org/en/4.8/tutorials/3d/global_illumination/using_lightmap_gi.html).

### 4. Интерьер, цвет и эффект тревоги

- Кухня — тёплая столешница с полуматовым бликом, плафон с читаемой формой, нейтральные банки и ткань шторы, немного следов воды у мойки. Детская — матовый пол, нормали ткани на покрывале и разный блеск у пластика и дерева игрушек. Гостиную, спальню и санузел довести теми же материалами с местными вариациями после утверждения двух главных комнат.
- Сначала утвердить экспозицию и баланс белого. Для игры проверить спокойный нейтральный профиль и собственный лёгкий 3D LUT для SDR. Держать цвет тёплых ламп и различимость ручек, ступеней и игрушек в тени. [Цветокоррекция в Environment](https://docs.godotengine.org/en/4.8/classes/class_environment.html).
- На спокойном участке достаточно света у порога, слабых звуков дома и пустого участка двора. Мерцание при необходимости сделать коротким событием, а не постоянным свойством лампы. Лёгкую виньетку, хроматическую аберрацию и размытие проверять отдельно на одном тревожном моменте. Повседневный проход оставить резким. Пользовательские эффекты должны отключаться общим переключателем или соответствующими настройками.

### 5. Сборка и проверка сцены

- В генераторе оставить исходные материалы, координаты и экспорт. Для последующих правок разделить статическую оболочку, мебель, растительность и визуальные надстройки Godot. Настройки света и декалей вынести в подключаемую сцену, устойчивую к повторной генерации. Коллизии и дверь тестировать отдельно от визуальных вариантов.
- На текущем закрытом участке сохранить автоматический Mesh LOD и сначала проверить листву, траву и дальние деревья. Отдельный HLOD дома потребуется, когда улица откроет дальние планы. Даже упрощённый фасад должен сохранить два фронтона и силуэт окон. Ручные ступени LOD и дистанции подбирать по кадру и профилю, чтобы переходы не бросались в глаза. [Оптимизация 3D в Godot](https://docs.godotengine.org/en/4.8/tutorials/performance/optimizing_3d_performance.html).
- Повторить те же кадры и маршрут. Сравнить время кадра и память с исходным прогоном. Если туман, тени от травы или SSIL выводят кадр за бюджет, уменьшать их по одному с записью результата. На среднем профиле сохранить ключевые материалы, тёплое окно и силуэт дома. На высоком профиле можно добавить локальный объём и более плотную растительность.
- Собрать Debug и Release, проверить чистый импорт, пройти [маршрут локации](../../../art/home/walk.gd), открыть дверь, выйти, вернуться и проверить состояние двери после загрузки. Финальные кадры брать из Godot. Кадр Cycles сохранять как ориентир для художника.

## Первый результат для согласования

Один игровой кадр у крыльца и короткий проход с дорожки в кухню. В кадре должны работать вертикальная обшивка, влажная дорожка, низкая живая трава, свет бра и тёплое окно. К результату приложить четыре исходных и обновлённых кадра с одинаковых точек, замеры и перечень реально использованных ассетов с лицензиями. После этого распространять согласованные материалы и схему света на остальные комнаты.


---

## lore\локации\ЛОКАЦИИ.md

# Локации

## Дом героя

Частный дом — первая игровая локация и место детского пролога. Игрок воспринимает окружение с точки зрения ребёнка. В основной истории герой общается дома с матерью.

**Открыто:** планировка, окружение, доступные комнаты и интерактивные предметы; тот же ли это дом спустя годы и что в нём изменилось.

## Двор

Собственный двор у частного дома. Здесь герой начинает осваивать управление.

**Открыто:** планировка, окружение и обучающие действия.

## Путь к другу

Маршрут, по которому герой покидает дом и идёт на встречу. По дороге продолжается простое обучение управлению.

**Открыто:** расстояние, устройство района, время суток и события по дороге.

## Место встречи с другом

Герой приходит к другу и проводит с ним время.

**Открыто:** конкретное место, обстановка и занятия.

## Полуоткрытый мир

После первой локации мир станет шире.

**Открыто:** география, границы районов, порядок их открытия и возможности исследования.


---

## lore\МАТ_В_ДИАЛОГАХ.md

# Мат и оскорбления в диалогах

## Зачем это нужно

Нецензурная лексика и грубые оскорбления — это не просто "для реализма". Это **психологический инструмент**, который:

* Мгновенно показывает уровень токсичности среды.
* Демонстрирует эмоциональное состояние персонажей.
* Создаёт контраст, который усиливает напряжение.
* Делает диалоги живыми и узнаваемыми.

В реальных токсичных семьях и отношениях мат — это часть языка. Если его убрать, игра станет "стерильной" и нереалистичной. Но если его слишком много, он теряет силу.

---

## Правило максимального эффекта

Мат и грубые слова должны использоваться только при соблюдении **трёх условий**:

### 1. Только при полном срыве защиты

Персонаж использует грубое слово не для связки слов, а только тогда, когда его психологическая маска трескается.

**Пример:**

* ❌ Плохо: Мать постоянно матерится в каждом предложении (это становится нормой, теряет силу).
* ✅ Хорошо: Мать, которая обычно говорит сдержанно, вдруг срывается на одно грубое слово в момент пикового напряжения.

### 2. Тишина после удара

Сразу после грубого слова в диалоге должна быть пауза. Звук окружения (тики часов, шум холодильника) становится громче. Это заставляет игрока прочувствовать вес сказанного.

### 3. Никакого возврата

После такого слова диалог не может продолжиться в прежнем, "весёлом" или "бытовом" ключе. Атмосфера безвозвратно меняется.

---

## Банк реальных фраз (синтезировано из психологических форумов и Reddit)

### Категория 1: Пассивная агрессия матери

**Реальные паттерны:**

* "Я для тебя всё, а ты даже..."
* "Делай что хочешь. Мне всё равно."
* "Я не злюсь. Я просто разочарована."
* "Ну ничего, я привыкла, что обо мне никто не заботится."
* "Ладно, не буду тебя отвлекать. Иди, занимайся своими делами."
* "Ты мне жизнь всю вынес, а у тебя, видите ли, дела."
* "Я тут весь день на ногах. Для кого я стараюсь?"
* "Неблагодарный."
* "Ты же знаешь, что я для тебя делаю."
* "Может, я просто лишняя в твоей жизни?"

**С матом (в момент срыва):**

* "Ты меня слышишь, блядь?!"
* "Хватит сидеть за этим ёбаным компьютером!"
* "Ты мне всю жизнь вынес, сука!"
* "Да пошёл ты нахуй со своими делами!"
* "Я тебя, блядь, вырастила, а ты..."

### Категория 2: Обесценивание друга

**Реальные паттерны:**

* "Да ты просто накручиваешь."
* "Все через это проходят, не парься."
* "Может, ты слишком чувствительный?"
* "Ну, ты же знаешь, как я. Я не хотел обидеть."
* "Да ладно, не будь таким драматичным."
* "Хватит ныть."
* "Ты сам виноват, что так получилось."
* "Может, если бы ты был нормальным, к тебе бы не цеплялись."
* "Да забей, не парься."
* "Ты опять начинаешь?"

**С матом (в момент срыва):**

* "Да отъебись уже. Хватит ныть."
* "Ты меня заебал со своими проблемами."
* "Да пошёл ты со своей нытьёй."
* "Отвали от меня, блядь."
* "Мне похуй на твои проблемы."

### Категория 3: Самообвинение героя (внутренний монолог)

**Реальные паттерны:**

* "Наверное, я правда такой."
* "Может, если бы я был лучше..."
* "Я сам виноват, что так получилось."
* "Я не заслуживаю, чтобы мне помогали."
* "Все правы, а я просто ною."
* "Почему я не могу быть нормальным?"
* "Я опять всё испортил."
* "Я даже защититься не могу."
* "Может, они правы?"

## Примеры диалогов (полные сцены)

### Сцена 1: Разговор с матерью на кухне (первое проявление давления)

**Контекст:** Герой (17–18 лет) сидит за столом. Мать моет посуду. Она обычно говорит сдержанно, использует пассивную агрессию.

**Диалог:**

> **Мать:** (не оборачиваясь) "Я тут весь день на ногах. Для тебя же. А ты даже тарелку за собой не уберешь."
>
> **Игрок видит варианты:**
> 1. "Прости, мам, я сейчас помою" → *Угодничество*
> 2. *(Молча встать и взять тарелку)* → *Избегание*
> 3. ⚪ *[Недостаточно ресурса "Право на границы"]* "Мам, я не просил тебя это делать" → *Срыв*

**Если игрок выбирает вариант 3 (Срыв):**

> **Герой:** (запинаясь) "Я... ну, я думал, мы уже решили..."
>
> **Мать:** (долгая пауза, она медленно поворачивается. Её лицо не злое, а какое-то чужое, холодное) "Какие ещё дела? Ты мне жизнь всю **вынес**, а у него, видите ли, дела."
>
> *(Тишина. Слышно только, как капает вода из крана.)*
>
> **Мать:** (уже тише, но ледяным тоном) "Иди делай что хочешь. Мне всё равно."
>
> **Оставшиеся варианты для игрока:**
> 1. *(Молча встать и уйти в комнату)*
> 2. "Прости, мам. Я правда сейчас помою"

**Запись в журнале после выбора "Прости":**

> *"Она права. Я неблагодарный. Она готовит, убирает, работает. А я даже тарелку не могу помыть. Но почему каждый раз, когда я это делаю, мне кажется, что я делаю недостаточно? Может, если я буду стараться больше, она перестанет так говорить?"*

* "Я просто пустое место."

**С матом (в момент срыва в журнале):**

* "Я ненавижу себя за эту тишину."
* "Я хотел сказать им, чтобы они отъебались. Но я не смог."
* "Я опять промолчал, как тряпка."
* "Я даже не могу связать два слова, блядь."
* "Я просто ничтожество."

### Категория 4: Эмоциональное избегание

**Реальные паттерны:**

* "Да всё нормально."
* "Не парюсь."
* "Забей."
* "Мне не хочется об этом думать."
* "Давай лучше о чём-нибудь другом."
* "Я просто устал."
* "Не хочу об этом говорить."
* "Всё ок."
* "Да ладно, не так всё плохо."
* "Я не хочу это обсуждать."

### Категория 5: Газлайтинг (искажение реальности)

**Реальные паттерны:**

* "Я такого не говорила. Ты всё придумываешь."
* "Ты слишком чувствительный."
* "Это было в шутку, ты что, не понял?"
* "Никто тебя не обижал. Ты сам всё раздуваешь."
* "Ты вечно всё неправильно понимаешь."
* "Я просто забочусь о тебе, а ты..."
* "Может, это у тебя проблемы с головой?"

### Сцена 2: Разговор с другом (обесценивание чувств)

**Контекст:** Герой пытается рассказать другу, что его сегодня унизили в школе. Друг обычно отшучивается и говорит "забей".

**Диалог:**

> **Герой:** "Слушай, меня сегодня опять эти ребята встретили у магазина. Сумку выхватили."
>
> **Друг:** (не отрываясь от телефона) "Да брось ты. Подумаешь, сумка. Старая же была."
>
> **Герой:** "Дело не в сумке. Они меня толкали. Мне просто... тяжело каждый раз так выходить."
>
> **Друг:** (наконец смотрит на героя, искренне не понимая проблемы) "Слушай, ну не будь ты таким чувствительным. Все через это проходят. Просто не обращай внимания. Они отстанут, если увидят, что тебя это не задевает. Всё же нормально, жив-здоров, чего ты накручиваешь?"
>
> **Игрок видит варианты:**
> 1. "Да... Наверное, ты прав. Я просто накручиваю" → *Самообвинение*
> 2. "Ну да, ты прав. Забей" → *Отрицание*
> 3. ⚪ *[Недостаточно ресурса "Эмоциональная устойчивость"]* "Нет, послушай меня. Мне правда нужна помощь прямо сейчас" → *Срыв*

**Если игрок выбирает вариант 3 (Срыв):**

> **Герой:** (начинает говорить, но голос срывается) "Я... я просто хотел сказать, что... нет, забудь."
>
> **Друг:** (смеётся, хлопает по плечу) "Вот видишь! Ты и сам понимаешь, что раздуваешь из мухи слона. Хватит ныть, погнали лучше в приставку."
>
> **Оставшиеся варианты для игрока:**
> 1. *(Натянуто улыбнуться и согласиться играть)*
> 2. "Да, ты прав. Я просто устал"

**Запись в журнале:**

> *"Я хотел сказать ему, что мне нужна помощь. Я репетировал эту фразу всю дорогу до его дома. Но когда он посмотрел на меня, у меня в горле всё сжалось. Я снова извинился за то, чего не делал. Может, я правда слишком чувствительный? Может, если бы я был нормальным, они бы не смеялись?"*

* "Ты опять начинаешь свои теории заговора."
* "Я никогда так не говорила. Проверь свою память."
* "Ты просто ищешь повод обидеться."

### Категория 6: Угрозы abandonment (покидания)

**Реальные паттерны:**

* "Делай что хочешь. Уйди, если тебе тут не нравится."
* "Мне всё равно, что с тобой будет."
* "Я не обязана тебя терпеть."
* "Может, тебе лучше жить отдельно?"
* "Я устала от тебя."
* "Ты мне больше не нужен."
* "Найди себе другую мать."
* "Я не хочу тебя видеть."
* "Уйди и не возвращайся."
* "Мне без тебя будет лучше."


### Сцена 3: Момент срыва матери (редкое использование мата)

**Контекст:** Мать обычно использует пассивную агрессию. Но в этот момент она срывается. Это происходит редко, поэтому бьёт сильно.

**Диалог:**

> **Мать:** (обычным тоном) "Ты опять поздно лег. Опять будешь спать на уроках."
>
> **Герой:** "Мам, я готовился к экзамену..."
>
> **Мать:** (перебивает) "К какому экзамену? Ты даже не знаешь, чего хочешь от жизни. Сидишь за этим компьютером целыми днями."
>
> **Герой:** "Я не просто сижу, я..."
>
> **Мать:** (резко, повышая голос) "Ты меня слышишь, **блядь**?! Я с тобой разговариваю! Хватит сидеть за этим **ёбаным** компьютером!"
>
> *(Тишина. Слышно только тиканье часов.)*
>
> **Мать:** (тише, но ледяным тоном) "Извини. Я не хотела кричать. Просто я устала. Иди делай что хочешь."

**Эффект:** Одно грубое слово в конце фразы в 10 раз сильнее, чем если бы она кричала матом всю сцену. Контраст создаёт напряжение.

**Запись в журнале:**

> *"Она извинилась. Сказала, что не хотела кричать. Но я видел её лицо. Она не жалеет. Она просто знает, что я всё равно промолчу. Я всегда молчу."*

### Сцена 4: Друг срывается (токсичность выходит наружу)

**Контекст:** Друг обычно отшучивается. Но в этот момент герой настаивает на серьёзном разговоре.

**Диалог:**

> **Герой:** "Мне правда нужна помощь. Я не шучу."
>
> **Друг:** (перестаёт улыбаться, вздыхает, отводит взгляд) "Слушай, ты меня **заебал** со своими проблемами. Ты думаешь, только у тебя жизнь тяжёлая? Отвали уже со своей нытьёй."
>
> *(Друг отворачивается к экрану или телефону. Диалог обрывается.)*

**Эффект:** Игрок и герой получают пощёчину. Вся "дружба" оказалась условной: она существовала только до тех пор, пока герой был удобным и молчаливым.

**Запись в журнале:**

> *"Он сказал, что я его заебал. Я сидел и смотрел на него. Он не смотрел на меня. Я хотел сказать что-то. Но я просто встал и ушёл. Я не знаю, что делать. Я не знаю, кому можно рассказать. Может, никому?"*

### Сцена 5: Внутренний срыв героя в журнале

**Контекст:** Весь журнал героя ведётся в сдержанном тоне. Но после особенно унизительной сцены игрок открывает журнал.

**Запись:**

> *"Я сидел и слушал. Я кивал. Я сказал «прости», хотя не сделал ничего плохого. Я хотел закричать. Я хотел сказать им обоим, чтобы они просто **отъебались** от меня. Но я промолчал. Я снова промолчал. Я ненавижу себя за эту тишину."*

**Эффект:** Игрок видит, что внутри "хорошего, тихого парня" копится ярость, которую он не может выплеснуть наружу. Это делает персонажа живым, сложным и вызывает дикую эмпатию.


## Настройка в меню игры

В настройках игры добавляется чекбокс:

```
☐ Заменить нецензурную лексику
```

При включении этой опции все грубые слова заменяются на `***` или более мягкие аналоги.

---

## Психологический эффект

### 1. Контраст создаёт шок

Если мать обычно говорит спокойно, а потом срывается на мат — игрок чувствует: **что-то не так**. Это усиливает тревогу.

### 2. Мат показывает деградацию

Если герой в начале игры не использует мат, а к концу начинает писать его в журнале — игрок видит: **он сломался**. Это сильнее любой анимации.

### 3. Реалистичность среды

В реальных токсичных семьях мат — это часть языка. Если его убрать, игра станет "стерильной" и нереалистичной.

### 4. Редкость создаёт ценность

Если персонажи матерятся в каждой фразе, это просто шум. Но если персонаж, который всегда был сдержанным, вдруг срывается на одно-единственное грубое слово в момент пикового напряжения — это бьёт как обухом по голове.

---

## Правила использования (чек-лист)

### ✅ Уместно:

* Моменты срыва — когда персонаж теряет контроль.
* Токсичные отношения — когда друг или другие персонажи оскорбляют героя.
* Стрессовые ситуации — когда герой напуган или зол.
* Бытовые конфликты — когда люди спорят о мелочах и раздражаются.
* Внутренний монолог героя в журнале (если он в стрессе).

### ❌ Неуместно:

* Каждое предложение — это делает диалог дешёвым и нереалистичным.
* Спокойные разговоры — если мать всегда говорит матом, это теряет силу.
* Детские сцены — ребёнок не должен слышать мат от близких (или слышит его как что-то страшное).
* Внутренний монолог героя (если он не в стрессе) — это показывает его сдержанность.

**Главное правило:** Мат должен быть **редким, но точным**. Как соль в еде — если её слишком много, блюдо испорчено. Если её мало, но в нужном месте — вкус раскрывается.

---

## Дополнительные примеры фраз для разных ситуаций

### Мать в момент срыва:

* "Ты мне всю жизнь **вынес**, а у тебя, видите ли, дела."
* "Я тебя, **блядь**, вырастила, а ты..."
* "Хватит сидеть за этим **ёбаным** компьютером!"
* "Да пошёл ты нахуй со своими делами!"

### Друг в момент срыва:

* "Ты меня **заебал** со своими проблемами."
* "Да отъебись уже. Хватит ныть."
* "Отвали от меня, **блядь**."
* "Мне **похуй** на твои проблемы."

### Герой в журнале (в момент срыва):

* "Я хотел сказать им, чтобы они **отъебались**. Но я не смог."
* "Я даже не могу связать два слова, **блядь**."
* "Я опять промолчал, как тряпка."
* "Я ненавижу себя за эту тишину."

### Газлайтинг с матом:

* "Ты всё придумываешь, **блядь**. Я такого не говорила."
* "Хватит нести **хуйню**. Никто тебя не обижал."
* "Ты просто ищешь повод обидеться, **сука**."

---

## Заключение

Эта механика делает игру живой, узнаваемой и психологически точной. Она позволяет игроку почувствовать токсичность среды не через абстрактные описания, а через реальные слова, которые он слышит в диалогах.

Главное — использовать эту силу сдержанно и точно. Одно грубое слово в нужный момент сильнее, чем десять страниц мата.


---

## lore\ОСНОВА.md

# Основа истории

## Подтверждённые идеи

- Жанр — психологический триллер от первого лица с социальным давлением и приземлённой подачей, без классических монстров и скримеров.
- История начинается в детстве героя, когда ему примерно 10–12 лет. Он ходит по дому, играет с игрушками и занимается обычными детскими делами. Масштаб и точка зрения передают его возраст.
- Ребёнок слышит обрывки непонятных, слегка тревожных разговоров. При этом близкие говорят ему, что любят его, и внешне всё выглядит благополучно.
- После некоторого промежутка времени герою уже 17–18 лет. В этот период разворачиваются основная история и её развязка; дома он разговаривает с матерью.
- Первая локация — частный дом и собственный двор. Позднее игра выходит в более широкий полуоткрытый мир.
- В разговоре с матерью звучат бытовые темы и едва заметное беспокойство, похожее на обычные повседневные проблемы.
- Во дворе игрок осваивает управление. Простое обучение продолжается по пути к другу.
- Герой играет со щенком. Щенок убегает, герой идёт за ним и что-то видит или слышит. Содержание увиденного или услышанного пока не определено.
- Герой узнаёт или замечает нечто важное. После этого сюжет ведёт его из дома к другу, где они проводят время вместе.
- Начало создаёт ощущение обычной жизни. В общении есть весёлые и смешные моменты.
- Позже происходит нечто страшное и странное, меняющее восприятие происходящего.
- Отца сейчас нет в истории. Причина и обстоятельства не определены.

## Направление атмосферы

Привычный быт и отношения дают игроку время освоиться и привязаться к героям. Тревога нарастает через поведение людей, сомнения и детали окружения. Природа угрозы и её объяснение пока открыты.

## Вопросы

- Что именно герой узнаёт дома и почему это важно?
- Какова связь между этой находкой и визитом к другу?
- Какое событие нарушает ощущение безопасности?
- Где и когда разворачивается история?
- К какому возрастному периоду относятся разговор с матерью, обучение по дороге к другу и эпизод со щенком? Происходит ли эпизод до встречи с другом или после неё?
- Сколько лет герою в каждой части и сколько времени проходит между ними?
- Что означает услышанное в детстве и связано ли оно с основной историей?
- Как показать переход между периодами?
- Чего герой хочет в начале и как его цель меняется?

## Главный герой

Возраст: 10–12 лет в прологе, 17–18 лет в основной игре. Максимально обычный, узнаваемый парень — не гений, не амбал, не карикатурный задрот. Находится под тихим постоянным психологическим давлением: буллинг, пассивная агрессия матери, обесценивание со стороны друга.

**Открыто:** имя, точный возраст в каждом периоде, характер, цели, страхи, как изменился с детства.

## Связанные материалы

- [Геймплейный дизайн](ГЕЙМПЛЕЙ.md) — психологический профиль, механика срыва, личный журнал, структура сюжета.
- [Техническая философия](../ТЕХНИЧЕСКАЯ_ФИЛОСОФИЯ.md) — разделение логики и картинки, иллюзия ОС, анимации.


---

## lore\ПЕРЕЖИВАНИЯ_ГЕРОЯ.md

# 30 переживаний героя

> **Примечание для кодера:** Все переживания ниже написаны с учётом системы фильтра нецензурной лексики (`ProfanityFilter.cs`). Слова, выделенные **жирным**, при включённом фильтре заменяются на "***" или более мягкие аналоги. Переживания разбиты по категориям для удобства интеграции в разные сцены и концовки.

---

## Категория 1: Обесценивание чувств (после разговора с другом/матерью)

### Переживание №1

> *"Сегодня друг сказал: 'Да забей, не парься'. Я кивнул. Сказал 'ага'. А потом шёл домой и думал: почему мне так сложно забить? Почему я не могу просто не париться? Может, я правда какой-то не такой. Все же как-то справляются. А я сижу и ною."*

### Переживание №2

> *"Мама сказала, что я слишком чувствительный. Я хотел ответить, что это не чувствительность, это больно. Но я промолчал. Потому что если я скажу, она ответит: 'Вот видишь, опять ты начинаешь'. И будет права. В её мире. А в моём..."*

### Переживание №3

> *"Я рассказал ему, что меня сегодня толкнули у магазина. Он засмеялся. Сказал: 'Ну ты даёшь, опять вляпался'. Я тоже засмеялся. Потому что если не смеяться, то что тогда? Плакать? При нём? Нет уж. Лучше пусть думает, что мне пофиг."*

### Переживание №4

> *"Все говорят: 'Не обращай внимания'. Как будто это кнопка. Нажал — и не обращаешь. Как будто я специально думаю об этом по ночам. Как будто мне нравится чувствовать себя дерьмом."*

### Переживание №5

> *"Мать сказала: 'Все через это проходят'. Я не знаю, через что она проходила. Но я знаю, что мне сейчас плохо. И от этих слов не легче. От них вообще всегда только хуже."*

---

## Категория 2: Самообвинение и вина

### Переживание №6

> *"Я опять извинился. Хотя не сделал ничего плохого. Просто она вздохнула, и я сказал 'прости'. Почему я это делаю? Почему я всегда виноват, даже когда не знаю в чём?"*

### Переживание №7

> *"Может, они правы? Может, я правда ною? Может, если бы я был сильнее, мне бы не было так тошно? Я не знаю. Я просто знаю, что мне хреново. И что я сам виноват, что хреново."*

### Переживание №8

> *"Я посмотрел на себя в зеркало сегодня. Долго смотрел. Пытался понять, что во мне не так. Что делает меня таким... таким, что все хотят от меня отойти подальше. Не нашёл ответа. Но чувствую, что он где-то есть."*

### Переживание №9

> *"Мама сказала: 'Я для тебя всё, а ты...'. Она не закончила. Но я понял. Я неблагодарный. Я всё делаю не так. Я даже дышу не так, как надо. И самое страшное — я с ней согласен."*

### Переживание №10

> *"Я опять всё испортил. Не знаю, как именно. Просто чувствую. По тому, как на меня посмотрели. По тому, как замолчали. Я всегда это чувствую. За секунду до того, как мне скажут."*

## Категория 3: Одиночество и изоляция

### Переживание №11

> *"Я сижу в комнате. За дверью мать смотрит телевизор. Я слышу смех. Чужой смех. Мне хочется выйти и сесть рядом. Но я не выйду. Потому что если выйду, она спросит: 'Чего тебе?'. И я не знаю, что ответить. Что мне одиноко? Что мне страшно? Что я не знаю, кто я? Она не поймёт. Никто не поймёт."*

### Переживание №12

> *"У меня нет никого, кому можно позвонить в три часа ночи. Не потому что все спят. А потому что некому. Друг не возьмёт — он устал от меня. Мать не поймёт. А больше... больше и нет никого."*

### Переживание №13

> *"Я иду по улице. Вокруг люди. Они разговаривают, смеются. Я смотрю на них как на стекло. Я вижу их, но не чувствую, что я часть этого. Как будто я за стеной. И стена толстая. И я не знаю, как её пробить."*

### Переживание №14

> *"Сегодня в школе все над кем-то смеялись. Я тоже смеялся. Чтобы не стать тем, над кем смеются. Я стал частью стаи. На пять минут. А потом пошёл домой один. И снова стал никем."*

### Переживание №15

> *"Я иногда думаю: если я исчезну, кто заметит? Мать, наверное. Через день. Когда закончится еда. Друг — может быть. Через неделю. Когда не напишу первым. А больше... больше никто."*

---

## Категория 4: Срыв и ярость (с нецензурной лексикой)

### Переживание №16

> *"Я хотел **отъебаться**. Я хотел встать и сказать ей, чтобы она **отъебалась** от меня со своими советами, со своей заботой, со своим 'я для тебя всё'. Я хотел кричать. Но я сидел. И молчал. И кивал. Как всегда. Я ненавижу себя за это."*

### Переживание №17

> *"Они смеялись. Над мной. Прямо в лицо. А я стоял и улыбался. Улыбался, **блядь**. Как идиот. Потому что если не улыбаться, то что? Драться? Я не умею. Плакать? При них? Нет. Лучше уж улыбаться. Лучше уж быть клоуном, чем жертвой. Хотя разница, **хуй** её знает, какая."*

### Переживание №18

> *"Я **заебался**. Я просто **заебался**. Устал улыбаться, когда не хочу. Устал соглашаться, когда не согласен. Устал быть удобным. Но я не могу остановиться. Потому что если остановлюсь — что останется? Пустота? Страх? Я не знаю. Но это проще, чем разбираться."*

### Переживание №19

> *"Она сказала: 'Ты меня в могилу загонишь'. И я почувствовал... облегчение. Не вину. Облегчение. Потому что если я её в могилу загоню, то всё закончится. Этот кошмар закончится. Я чудовище за эту мысль. Но я её не отменяю."*

### Переживание №20

> *"Я разбил кружку. Просто так. Она стояла на столе, и я её разбил. Мать зашла, посмотрела, сказала: 'Ну ты даёшь'. И ушла. Я собрал осколки. Порезался. Кровь капала на пол. Я смотрел на неё и думал: вот она, настоящая. Всё остальное — **хуйня**."*



---

## lore\персонажи\ПЕРСОНАЖИ.md

# Персонажи

## Главный герой

**Основа:** в прологе герою примерно 10–12 лет. Спустя некоторое время ему 17–18 лет; в основной истории он разговаривает с матерью дома и затем идёт к другу.


Максимально обычный, узнаваемый парень — не гений, не амбал, не карикатурный задрот. Находится под тихим постоянным психологическим давлением: буллинг, пассивная агрессия матери, обесценивание со стороны друга.
**Открыто:** точный возраст в каждом периоде, имя, характер, повседневная жизнь, цели, страхи, отношения с близкими и то, как он изменился с детства.

## Мать
В её поведении заметно лёгкое беспокойство, похожее на обычные повседневные проблемы.

**Основа:** общается с героем дома в основной истории. Её участие в детских сценах и разговорах предстоит определить.

**Открыто:** имя, характер, тема разговора и отношения с сыном.

## Друг
Друг постоянно (даже «по-доброму») обесценивает чувства героя.

**Основа:** герой приходит к нему, они проводят время вместе. В начале их общение может быть весёлым.

**Открыто:** имя, характер, история дружбы и роль в дальнейшем сюжете.

## Щенок

**Основа:** герой играет со щенком, затем тот убегает, и герой следует за ним. Эпизод становится первой трещиной в иллюзии нормальности.
**Открыто:** чей это щенок, где происходит игра и что с ним случается дальше.

## Отец

Сейчас не участвует в истории. Причина отсутствия и его история не определены.


---

## lore\персонажи\С.md



---

## lore\сцены\СЦЕНЫ.md

# Сцены

## Пролог. Детство дома

**Статус:** основа  
**Время:** герою примерно 10–12 лет  
**Место:** дом  
**Участники:** герой и близкие; участники разговоров уточняются

Игрок ходит по дому с точки зрения ребёнка, играет с игрушками и занимается обычными детскими делами. Среди повседневной жизни герой слышит непонятные, немного тревожные разговоры. Близкие говорят ему, что любят его, и внешне всё хорошо.

**Открыто:** конкретные действия и игрушки, содержание разговоров, кто их ведёт и как завершается сцена.

## Переход к основной истории

**Статус:** основа  
**Время:** спустя неопределённый промежуток, герою 17–18 лет

Способ показать течение времени, изменения в жизни героя и связь двух периодов предстоит придумать.

## Начальная последовательность

Возраст героя и положение этих эпизодов относительно перехода во времени пока открыты.

### Бытовой разговор с матерью

В частном доме герой и мать разговаривают о повседневных делах. В её поведении присутствует лёгкое беспокойство, которое почти ни о чём не говорит и может выглядеть как обычная бытовая забота.

**Открыто:** тема разговора, детали поведения, действия игрока и возраст героя.

### Двор и дорога к другу

Герой выходит в собственный двор и осваивает управление. Простое обучение продолжается по дороге к другу.

**Открыто:** конкретные действия обучения, маршрут, возраст героя и события на пути.

### Игра со щенком

Герой играет со щенком. Тот убегает, и герой идёт за ним. По пути он что-то видит или слышит.

**Открыто:** чей щенок, где происходит игра, куда он убегает, что замечает герой и происходит ли эпизод до встречи с другом или после неё.

## Сцена 01. Разговор дома

**Статус:** основа  
**Место:** дом героя  
**Участники:** герой, мать

Ранее разговор с матерью предполагался в период, когда герою 17–18 лет. Возраст во время уточнённой сцены бытового разговора пока открыт.

## Сцена 02. Открытие

**Статус:** основа  
**Место и участники:** уточнить

Герой узнаёт или замечает нечто важное. Детали и последствия пока открыты.

## Сцена 03. Визит к другу

**Статус:** основа  
**Место:** у друга  
**Участники:** герой, друг

Друзья проводят время вместе. Здесь можно раскрыть их характеры через непринуждённое общение и совместные занятия.

## Сцена 04. Событие, меняющее тон

**Статус:** основа  
**Место и участники:** уточнить

Происходит нечто страшное и странное. Точные обстоятельства, действия игрока и последствия предстоит придумать.

## Шаблон новой сцены

### Название

**Статус:** вариант / основа  
**Место:**  
**Участники:**  
**Что происходит:**  
**Что делает игрок:**  
**Что узнаёт игрок:**  
**Последствия:**  
**Открытые вопросы:**


---

## lore\сюжет\ЭТАПЫ.md

# Этапы сюжета

Статусы помогают отличать установленную последовательность от деталей, которые ещё предстоит придумать.

## Пролог. Детство — основа

Герою примерно 10–12 лет. Игрок видит привычный дом глазами ребёнка, играет в игрушки и занимается повседневными делами. Среди этой обычной жизни слышны обрывки непонятных и слегка тревожных разговоров. Близкие говорят герою, что любят его, и внешне всё выглядит благополучно.

**Открыто:** точный возраст, содержание и участники разговоров, их значение, детские занятия и событие, завершающее пролог.

Связанные материалы: [сцена детства](../сцены/СЦЕНЫ.md#пролог-детство-дома), [тревожные разговоры](../загадки/ПОВОРОТЫ.md#разговоры-в-детстве).

## Переход во времени — основа

Проходит некоторое время. Герою становится 17–18 лет. В этом периоде разворачиваются основная история и её развязка.

**Открыто:** продолжительность промежутка, форма перехода и изменения в жизни героя.

## Начальная последовательность — основа

Её точное место относительно перехода во времени пока уточняется:

1. Герой находится в частном доме и разговаривает с матерью о бытовых вещах. В её поведении заметно лёгкое беспокойство, которое можно принять за обычные проблемы.
2. Герой выходит в собственный двор и начинает осваивать управление.
3. Простое обучение продолжается, пока он идёт к другу.
4. Герой играет со щенком. Тот убегает, герой следует за ним и что-то видит или слышит.

**Открыто:** возраст героя в этих эпизодах, порядок эпизода со щенком и встречи с другом, детали обучения, куда убегает щенок и что замечает герой.

Связанные материалы: [сцены](../сцены/СЦЕНЫ.md#начальная-последовательность), [щенок и находка](../загадки/ПОВОРОТЫ.md#щенок-и-находка).

## 1. Дома в 17–18 лет — основа

Бытовой, но напряжённый разговор с матерью на кухне. В её поведении заметно лёгкое беспокойство, похожее на обычные повседневные проблемы.

**Открыто:** тема разговора, отношения и первая цель игрока.

Связанные материалы: [сцена дома](../сцены/СЦЕНЫ.md#сцена-01-разговор-дома), [персонажи](../персонажи/ПЕРСОНАЖИ.md).

## 2. Эпизод со щенком — основа

Щенок убегает. Герой идёт за ним и становится свидетелем чего-то странного или важного — первая трещина в иллюзии нормальности.

**Открыто:** чей это щенок, куда он убегает, что именно видит или слышит герой, как это связано с дальнейшим открытием.

## 3. Герой узнаёт нечто важное — основа

Происходит открытие, которое станет частью дальнейшей истории.

**Открыто:** содержание открытия, его источник и реакция героя.

## 4. Дорога к другу — основа

Герой выходит из дома и направляется к другу.

**Открыто:** причина встречи, маршрут и то, что игрок увидит по пути.

## 5. Встреча с другом — основа

Друзья проводят время вместе. Общение выглядит естественным, весёлым и местами смешным. Друг постоянно (даже «по-доброму») обесценивает чувства героя.

**Открыто:** занятия, диалоги и место встречи.

## 6. Страшное и странное событие — основа

После спокойного начала происходит событие, которое меняет тон истории и запускает основной триллер.

**Открыто:** само событие, его последствия и связь с более ранним открытием.

## 7. Дальнейшая история — вопрос

Как герой действует после события и какие районы полуоткрытого мира становятся доступны?

---

Связанные материалы: [геймплейный дизайн](ГЕЙМПЛЕЙ.md) — психологический профиль, механика срыва, личный журнал.


---

## lore\ЭТАПЫ.md

# Этапы сюжета

Статусы помогают отличать установленную последовательность от деталей, которые ещё предстоит придумать.

## Пролог. Детство — основа

Герою примерно 10–12 лет. Игрок видит привычный дом глазами ребёнка, играет в игрушки и занимается повседневными делами. Среди этой обычной жизни слышны обрывки непонятных и слегка тревожных разговоров. Близкие говорят герою, что любят его, и внешне всё выглядит благополучно.

**Открыто:** точный возраст, содержание и участники разговоров, их значение, детские занятия и событие, завершающее пролог.

Связанные материалы: [сцена детства](../сцены/СЦЕНЫ.md#пролог-детство-дома), [тревожные разговоры](../загадки/ПОВОРОТЫ.md#разговоры-в-детстве).

## Переход во времени — основа

Проходит некоторое время. Герою становится 17–18 лет. В этом периоде разворачиваются основная история и её развязка.

**Открыто:** продолжительность промежутка, форма перехода и изменения в жизни героя.

## Начальная последовательность — основа

Её точное место относительно перехода во времени пока уточняется:

1. Герой находится в частном доме и разговаривает с матерью о бытовых вещах. В её поведении заметно лёгкое беспокойство, которое можно принять за обычные проблемы.
2. Герой выходит в собственный двор и начинает осваивать управление.
3. Простое обучение продолжается, пока он идёт к другу.
4. Герой играет со щенком. Тот убегает, герой следует за ним и что-то видит или слышит.

**Открыто:** возраст героя в этих эпизодах, порядок эпизода со щенком и встречи с другом, детали обучения, куда убегает щенок и что замечает герой.

Связанные материалы: [сцены](../сцены/СЦЕНЫ.md#начальная-последовательность), [щенок и находка](../загадки/ПОВОРОТЫ.md#щенок-и-находка).

## 1. Дома в 17–18 лет — основа

Бытовой, но напряжённый разговор с матерью на кухне. В её поведении заметно лёгкое беспокойство, похожее на обычные повседневные проблемы.

**Открыто:** тема разговора, отношения и первая цель игрока.

Связанные материалы: [сцена дома](../сцены/СЦЕНЫ.md#сцена-01-разговор-дома), [персонажи](../персонажи/ПЕРСОНАЖИ.md).

## 2. Эпизод со щенком — основа

Щенок убегает. Герой идёт за ним и становится свидетелем чего-то странного или важного — первая трещина в иллюзии нормальности.

**Открыто:** чей это щенок, куда он убегает, что именно видит или слышит герой, как это связано с дальнейшим открытием.

## 3. Герой узнаёт нечто важное — основа

Происходит открытие, которое станет частью дальнейшей истории.

**Открыто:** содержание открытия, его источник и реакция героя.

## 4. Дорога к другу — основа

Герой выходит из дома и направляется к другу.

**Открыто:** причина встречи, маршрут и то, что игрок увидит по пути.

## 5. Встреча с другом — основа

Друзья проводят время вместе. Общение выглядит естественным, весёлым и местами смешным. Друг постоянно (даже «по-доброму») обесценивает чувства героя.

**Открыто:** занятия, диалоги и место встречи.

## 6. Страшное и странное событие — основа

После спокойного начала происходит событие, которое меняет тон истории и запускает основной триллер.

**Открыто:** само событие, его последствия и связь с более ранним открытием.

## 7. Дальнейшая история — вопрос

Как герой действует после события и какие районы полуоткрытого мира становятся доступны?

---

Связанные материалы: [геймплейный дизайн](ГЕЙМПЛЕЙ.md) — психологический профиль, механика срыва, личный журнал.

---

## MENU.md

# Меню Horror

Главное меню и вступление показывают одноэтажный дом в сумерках. Для фасада использованы вертикальная обшивка, тёмные фронтоны и невысокое крыльцо из пользовательского референса. Кадр находится в `assets/ui/family_home.png`. Кухонное окно и отражение на мокрой дорожке дают тёплый акцент. Слабый параллакс и изменение яркости лампы работают в общем шейдере. Кнопка «Осмотреть двор» скрывает главное меню и позволяет приблизить кадр. Esc возвращает к меню.

Пауза и экран завершения используют те же шрифты, цвета и элементы управления. В паузе за меню остаётся приглушённая и размытая игровая сцена. Быстрое сохранение, загрузка и повтор с контрольной точки проходят через штатную логику сеанса.

## Настройки

Один экран доступен из главного меню и паузы. Поиск проходит по всем разделам. Менять значения можно сразу. Есть сброс раздела и сброс видимых настроек и клавиш.

- **Звук** управляет общим уровнем, фоном меню, музыкой, звуками игры, окружением и громкостью в паузе. Здесь же находятся ночной режим, отключение звука и звуки интерфейса.
- **Экран** содержит режим окна, V-Sync, частоту кадров, масштаб 3D-рендера, MSAA и настройки атласа теней.
- **Управление** содержит чувствительность и инверсию вертикального обзора. После выбора клавиши новое нажатие записывается в профиль, Esc отменяет ожидание.
- **Доступность** содержит угол обзора, покачивание и тряску камеры, видимость HUD, размер текста, контраст, прозрачность, уменьшенное движение и подписи звуков меню.
- **Игра** содержит параметры нового прохождения, вступление, автопаузу и настройки оформления меню.

`MenuSettingsStore` пишет настройки меню в `user://menu_settings.cfg`. `OptionsModule` сохраняет игровые настройки в `user://options.json`, а `InputBindingStore` хранит клавиши в `user://input_bindings.cfg`.

## Проверка

В Godot проверьте вступление, возврат из просмотра двора, поиск по настройкам, смену и сброс клавиши, открытие настроек из паузы и продолжение игры. Сборки Debug и Release и сценарий `--autostart --smoke-session` проверяют оставшиеся точки входа.


---

## PROCEDURAL_LOCATION_REFERENCE.md

# Генерация локаций Horror на C#

Референс по девяти исходникам из `D:/vs/projectt` и технический проект будущего генератора для Horror. Разделы «Исходник» описывают поведение прочитанного кода. Разделы «Для Horror» задают проектные решения и критерии проверки будущей реализации.

## Поток данных

```text
LevelId + seed + версия генератора + снимок профиля
  → граф зон, маршруты и обязательные точки
  → общее поле высот и веса биомов
  → площадки, коллизии и проверка проходимости
  → декор и необязательные объекты
  → план мира и неизменяемые данные чанков
  → публикация в сцену Godot
```

Начальная цель — одна ограниченная открытая хоррор-локация с безопасным входом, главной целью и обходным маршрутом. Для помещений с этажами, туннелями или навесами используются модульные сцены с коннекторами. Карта высот описывает только одну высоту на координату XZ.

## Девять файлов-референсов

### 1. Сборка игрового мира

[WinterWorldBuilder](/D:/vs/projectt/src/game/world/winter_world_builder.gd:34)

**Исходник.** В `_ready()` получает seed и данные загрузки из `GameSession`, подготавливает модель биомов, погоду и время суток. Создаёт окружение и рельеф, запускает запекание навигации, добавляет деревню и ориентиры, создаёт игрока, NPC, сундуки, опасности и врагов, затем включает стриминг декора. `collect_save_payload()` участвует в сохранении. Координаты сундуков, опасностей и святынь заданы в коде. Порядок вызовов ставит запрос запекания навигации перед добавлением деревни и ориентиров.

**Для Horror.** Чистый `LocationPlanner` возвращает `LocationPlan` с графом маршрутов, высотами, точками входа и списком размещений. Адаптер публикует только валидный план. Навигация получает актуальную геометрию обязательных препятствий, а сигнал готовности уровня приходит после подготовки коллизий входной зоны и навигации, если она нужна на входе. Установка UI, погоды, врагов и прогресса идёт через существующие владельцы этих систем. Ошибка генерации до публикации сохраняет текущий мир.

**Расширение.** Новая локация подключается через запись каталога и профиль, новая подсистема получает типизированные данные плана или событие готовности.

### 2. Зоны и высота поверхности

[BiomeLayoutModel](/D:/vs/projectt/src/core/world/biome_layout_model.gd:24)

**Исходник.** `setup(seed)` настраивает `FastNoiseLite`. `get_zone_at(x, z)` искривляет границы шумом и выбирает зону по положению относительно центра и периметра. В набор входят деревня, лес, руины, болото, поля, ущелье и внешняя зона. `get_height_at()` выравнивает центр, углубляет ущелье и уменьшает амплитуду холмов на болоте. `get_normal_at()` оценивает наклон конечными разностями. Через ту же модель доступны температура, ключ локализации зоны и квоты декора.

**Для Horror.** `BiomeField` возвращает доминирующий тип и веса соседних биомов, `HeightField` даёт высоту и уклон по мировым координатам. Для чистого слоя нужен управляемый C#-шум. Погодные параметры и плотность декора читаются из отдельных частей профиля. Площадки входа и зданий, дороги и зоны запрета получают явные маски, применяемые по фиксированному порядку. Визуальные переходы используют веса, правила проходимости — конкретные пороги уклона, высоты и ширины.

**Расширение.** Новый биом добавляется профилем весов, поверхностей и правил заселения. Контракты рельефа и стриминга сохраняются.

### 3. Меш рельефа и коллизии

[TerrainHeightMeshBuilder](/D:/vs/projectt/src/game/world/terrain_height_mesh_builder.gd:11)

**Исходник.** Обходит сетку 72 × 72 ячейки на участке ±220 м по X и Z. Для каждой ячейки записывает шесть вершин в `SurfaceTool`, запрашивает высоту, нормаль и цвет зоны. Из меша создаёт `MeshInstance3D` и треугольную коллизию под одним статическим телом. Высота и нормаль повторно вычисляются на общих вершинах соседних ячеек.

**Для Horror.** `TerrainMeshBuilder` создаёт индексированные буферы из общей сетки высот. Краевые вершины соседей получают одинаковые значения по глобальным индексам сетки, нормали вычисляются с каймой соседних выборок. Геометрия дальних чанков может использовать более редкую сетку, для стыков LOD нужен согласованный переход. Коллизия создаётся в ближнем поясе из фиксированной сетки и не меняется вместе с визуальным LOD. Генератор числовых буферов работает в фоне, публикация ресурсов и узлов Godot идёт в главном потоке в пределах бюджета.

**Расширение.** Новая поверхность получает профиль материала. Дополнительная детализация меша вводится без изменения планировщика маршрутов.

### 4. Стартовый участок и постройки

[VillageLayoutBuilder](/D:/vs/projectt/src/game/world/village_layout_builder.gd:15)

**Исходник.** Создаёт стартовый узел с костром, четырьмя домами на заданных координатах, башней, двумя воротами и жаровнями. Seed влияет на параметры моделей и небольшие повороты домов. Фонари стоят по кругу, сегменты частокола собираются в объединённый меш. Различия между seed сохраняют базовую планировку.

**Для Horror.** `SitePlanner` размещает шаблоны участков по правилам габаритов, уклона, входов, буферов и выхода к дороге. Шаблон задаёт границы, разъёмы проходов, точки появления и резерв для взаимодействий. Обязательные участки имеют гарантированный резервный шаблон. Сначала резервируются проходы и места для игровых объектов, затем выбираются варианты оформления. Для примера Horror подходят оригинальные участки вроде въезда на карантинную станцию, сторожки и узла электроснабжения.

**Расширение.** Новые помещения добавляются ресурсом шаблона и сценой с теми же коннекторами.

### 5. Ориентиры и точки интереса

[ZoneLandmarkBuilder](/D:/vs/projectt/src/game/world/zone_landmark_builder.gd:16)

**Исходник.** Шесть спецификаций задают ID, координаты, высоту и цвет свечения ориентиров. `build_landmarks()` уточняет Y по высоте рельефа и возвращает корневой узел и массив позиций для карты и компаса. Ветки сборки геометрии создают обелиск, башню, арку, алтарь, мельницу и ворота. Каждому объекту добавляются свет и цилиндрическая коллизия, которая может заполнить просвет арки.

**Для Horror.** `LandmarkPlanner` выдаёт типизированное размещение с устойчивым ID, назначением, поворотом, точками взаимодействия и геометрией занимаемой зоны. Каталог указывает, где ориентир допустим и должен ли быть заметен с маршрута. Проходимая арка получает коллизии опор и перемычки. Логика целей и карта читают общий реестр по ID. След обнаружения и состояние двери сохраняются в данных прохождения.

**Расширение.** Добавление нового ориентира сводится к записи каталога, сцене и правилам размещения.

### 6. Стриминг декора

[ChunkStreamer](/D:/vs/projectt/src/game/world/chunk_streamer.gd:25)

**Исходник.** Переводит позицию игрока в координаты чанка через floor, держит квадратное окно загрузки и больший радиус выгрузки. Умолчания конфигурации — чанк 56 м, радиусы 2 и 3, 3 мс на обработку очереди за кадр. `_spawn_chunk()` смешивает seed с координатами, выбирает биом по центру и распределяет до 64 точек Poisson с минимальным расстоянием 4,2 м внутри чанка. Деревья, камни и руины группируются через `MultiMesh`. Рельеф и основная геометрия живут отдельно. Стартовый вызов обновляет окно до первой привязки координат игрока, поэтому может использовать исходный сторожевой чанк. Очередь после перемещения сохраняет старые заявки, а проверка времени идёт после выполнения целого чанка.

**Для Horror.** `ChunkScheduler` хранит желаемое множество, очередь с приоритетом по расстоянию и идентификатор поколения мира. Координаты окна инициализируются по позиции спавна до запуска работ. При телепорте пересчитывается спрос, устаревшие работы отменяются и их результаты отбрасываются перед публикацией. Используются лимиты одновременных задач, буферов готовых чанков и времени интеграции за кадр. Тяжёлый чанк делится на публикацию коллизии, меша и партий декора. Состояние игрового объекта переживает выгрузку чанка.

**Расширение.** Дополнительные типы декора дают группы экземпляров и лимиты через данные. Код очереди остаётся общим.

### 7. Распределение точек

[PoissonDiskSampler](/D:/vs/projectt/src/core/world/poisson_disk_sampler.gd:10)

**Исходник.** Реализует алгоритм Бридсона с сеткой шагом `r / sqrt(2)`. Выбирает активную точку, пробует до 24 кандидатов в кольце `[r, 2r]`, проверяет квадрат соседних ячеек и завершает поиск при исчерпании активных точек или достижении лимита. Перемешивает результат, чтобы при использовании части точек избежать перекоса к месту старта. Начальная точка добавляется до проверки лимита. Межчанковая дистанция в стримере этой функцией не проверяется.

**Для Horror.** `PoissonSampler` получает seed, прямоугольник, расстояние, лимит и ограничение области. Проверяет конечность входов, размер сетки и случай с нулевым лимитом. Для ограниченного мира можно один раз сделать выборку по региону и разложить её по чанкам. Для потоковой версии подойдёт выбор кандидатов в глобальных ячейках с проверкой конфликтов в соседних ячейках по стабильному приоритету. Порядок загрузки чанков тогда не влияет на результат. Плотности и запреты для проходов, целей и уклона применяются до принятия кандидата.

**Расширение.** Новая группа объектов получает свои расстояния, квоты и ограничения размещения.

### 8. Контракт нативного генератора

[terrain_erosion.hpp](/D:/vs/projectt/native_cpp/include/droj/core/terrain_erosion.hpp:13)

**Исходник.** Объявляет карту высот с шириной, высотой и seed. Разделяет создание fBM, изменение поля эрозией, интерполяцию высоты и статическую генерацию Poisson. `ErosionParams` задаёт число капель, число шагов, инерцию, вместимость осадка, осаждение, размыв, испарение и гравитацию. Умолчания используют 2500 капель и до 32 шагов на каплю.

**Для Horror.** Контракты `HeightField`, `HeightNoiseSettings` и `HydraulicErosionSettings` принадлежат чистому C#. Генератор шумов, шаг эрозии и sampler имеют отдельные точки входа. Мутируемый буфер принадлежит одному владельцу во время расчёта, опубликованная карта доступна только для чтения. Конфигурация проверяется до выделения массивов. Долгие этапы принимают `CancellationToken`.

**Расширение.** Другой метод формирования высот заменяет отдельный этап. Адаптеры Godot получают прежний формат поля.

### 9. Алгоритмы нативного генератора

[terrain_erosion.cpp](/D:/vs/projectt/native_cpp/src/core/terrain_erosion.cpp:53)

**Исходник.** Хеширует узлы решётки, сглаживает координаты и интерполирует значение шума. fBM складывает октавы с падением амплитуды вдвое и увеличением частоты в 2,04 раза. Для эрозии XorShift64 задаёт начальные точки капель. Капля смешивает старое направление с отрицательным градиентом, сравнивает высоты и меняет четыре ближайших отсчёта по билинейным весам. Скорость зависит от перепада, вода испаряется, капля завершает работу по границе, малому градиенту или лимиту шагов. В файле отдельно реализован Poisson с удалением активной точки перестановкой с последней. Нативный код вызывается через `DrojNativeWorldServer`, а основной GDScript-меш использует `BiomeLayoutModel`.

**Для Horror.** Первый вариант использует нормализованный многомасштабный шум и явные площадки. Эрозия добавляется как отключаемый этап с фиксированным порядком капель и числовой политикой. Для пробной карты прогон выполняется на общем конечном поле, затем поле нарезается на чанки. Эрозия на независимых чанках способна создать швы и меняет результат на границе. Для крупных карт потребуется отдельная стратегия регионов и проверка границ. После эрозии площадки и проходы защищаются масками или восстанавливаются детерминированным ограниченным профилированием.

**Расширение.** Профили выбирают стоимость и характер обработки рельефа без отдельных нативных сборок.

## Предлагаемое место в Horror

| Слой | Контракты и обязанности |
| --- | --- |
| `Horror.Logic/World/Generation/` | `LocationRequest`, `LocationPlan`, `LocationPlanner`, `BiomeField`, `HeightField`, `TerrainMeshData`, `ChunkCoord`, `PlacementId`, планирование и валидация без Godot |
| `src/game/level/generation/` | Ресурсы профилей, их преобразование в доменные данные, создание ресурсов и узлов Godot, привязка размещений к каталогам сцен |
| `src/game/level/` | Существующий `LevelCatalog` получает способ открыть сцену-адаптер генерации и её профиль. Уровни, собранные вручную, продолжают открываться по своим записям |
| `src/game/World.cs` | Координация перехода и публикация готовности. Один владелец текущей сцены и отмены предыдущего перехода |
| `src/game/save/` | Подключение состояния процедурного мира через существующий `ISaveChunkProvider` |
| `test/src/` | Тесты генератора, регрессии переходов и смоук с тестовой сценой |

Имена будущих типов условны. Существующие точки интеграции доступны в [LevelCatalog.cs](/D:/vs/Horror/src/game/level/LevelCatalog.cs), [World.cs](/D:/vs/Horror/src/game/World.cs:252), [RunRules.cs](/D:/vs/Horror/Horror.Logic/Session/RunRules.cs) и [ISaveChunkProvider.cs](/D:/vs/Horror/Horror.Logic/Save/ISaveChunkProvider.cs).

### Детерминизм, валидация и сохранение

- Выводить независимые потоки случайности из `seed + version + domain + key`. Разделить маршруты, рельеф, ориентиры и декор. Зафиксировать алгоритм в коде и образцах тестов. Размещение обязательных объектов не должно сдвигаться при добавлении декоративной категории.
- Использовать стабильные ID размещений из ID локации и логического ключа или глобальной ячейки. Индекс по порядку инстанцирования меняется при подгрузке и для сейва непригоден.
- Проверять план до публикации. Вход, обязательные цели и выход доступны. Ключ находится на доступной стороне замка. Точки появления опираются на поверхность, не пересекаются с коллизией и не стоят в зоне риска вне заданных правил. Для обязательного обхода проверять связность графа и физическую ширину прохода.
- Ограничить число попыток перестроения. При невалидном seed выдавать причину и использовать проверенный запасной профиль только при создании нового мира. При загрузке существующего мира избегать молчаливой подмены плана.
- Сохранять `LevelId`, seed, версию генератора, идентификатор ревизии профиля и изменения игровых объектов по ID. Кеш мешей восстанавливается из плана. Для старых версий требуется генератор с сохранённой совместимостью или сохранённый план с миграцией.
- Восстановление поместить в две стадии. Сначала подготовка и проверка плана с текущим миром на экране. Затем применение готовых данных в рамках существующей операции восстановления. Ошибка и отмена не публикуют частичный мир и не подменяют активное прохождение.

### Бюджет и проверка

| Проверка | Условие приёмки |
| --- | --- |
| Повторяемость | Один seed, версия и профиль дают один канонический план. Смена порядка задач и чанков не меняет размещение. Сравнение на Windows и Linux проводится тестами |
| Швы | Соседи совпадают по вершинам и нормалям на общей границе. Переход LOD не создаёт щель. Raycast по краю находит поверхность |
| Проходимость | Пакет сидов проверяет маршруты, замки, проходы и размещение обязательных объектов. Каждый сбой сохраняет seed и причину |
| Стриминг | Быстрый обход, отрицательные координаты и телепорт не оставляют устаревшие чанки. Долгий обход проверяет стабильность памяти и числа нод |
| Сохранение | После выгрузки чанка и возврата или после перезапуска сохраняется состояние дверей, обнаруженных ориентиров и собранных предметов |
| Скорость | Измеряются время принятия плана, время до первого управления, p95/p99 основного кадра при движении, размеры очередей и пиковая память. Начальный ориентир для публикации чанков — 2–3 мс главного потока на кадр. Величина проверяется на целевом ПК |
| Игровой смоук | Запуск, вход на процедурную локацию, прохождение маршрута, возврат через границу чанка, сохранение, загрузка и выход. В Godot дополнительно проверяются кадры, коллизии и навигация |

### Порядок реализации

1. **Вертикальный срез.** Один профиль, конечная карта, предсказуемые высоты, вход, одна цель, выход, тестовая Godot-сцена. Проверить работу при обычной смене уровня Horror.
2. **Маршруты и контент.** Граф зон, площадки, коннекторы, несколько вариантов шаблонов, точки интереса и ограничения декора.
3. **Сохранение и потоковая загрузка.** Устойчивые ID, версионирование, отмена задач, публикация чанков по бюджету, проверки телепорта и восстановления.
4. **Качество поверхности и производительность.** Измерения на эталонном маршруте, дополнительные LOD, опциональная гидравлическая эрозия и настройка атмосферы по профилям.

## Расширенный проект генератора и графики

Для Horror подходит гибридная схема. Дизайнер задаёт узнаваемые места, композицию главного маршрута, точки напряжения и места передышки. Seed меняет связки между зонами, состояние участков, отдельные перекрытия, второстепенные ориентиры и декор. Общий профиль задаёт границы этих изменений. Так можно варьировать прохождение, сохраняя кадры, ради которых собиралась локация.

### Планировать маршрут до геометрии

| Этап | Результат | Ограничения |
| --- | --- | --- |
| Граф сценария | Вход, обязательные цели, запертые проходы, развилки, короткий путь назад и выход | Симуляция прогресса проверяет маршрут с учётом ключей и состояний дверей |
| Геометрия участков | Позиции площадок, входных коннекторов, вертикальные перепады и соединяющие коридоры | Проходы проверяются по ширине, высоте, уклону и радиусу разворота. Для этажей используются явные переходы |
| Слой композиции | Контрольные точки камеры, направления взгляда, силуэты, укрытия, зоны света и места появления врагов | Попадание ориентира в поле зрения и перекрытие объектами проверяются с контрольных точек. Важные детали получают читаемый фон |
| Поверхность | Макрорельеф, веса материалов, влажность, уклон и маски участков | Площадки, проходы и линии горизонта сохраняются после эрозии и детализации |
| Декор | Совместимые группы объектов, следы разрушения и случаи локального повторения мотивов | Плотность привязана к маскам среды и выразительности кадра. Декор не сужает обязательные проходы |
| Проверка | План, отчёт с причинами отклонённых кандидатов и набор ключевых видов | При ограниченном числе попыток сохраняется seed и причина. Резервный вариант проходит те же инварианты |

Для наружных участков используем поле высот и размещаем на нём модульные сцены. Для плотных интерьеров используем каталог комнат и переходов с габаритами, типами дверей, ориентацией, правилами стыка и навигационными входами. Wave Function Collapse можно применять локально для повторяемых панелей и декоративных комбинаций после резервирования проходов. Проходимость сохраняет отдельная проверка состояния маршрута.

В графе целей нужна проверка достижимости по состояниям `(участок, доступы, состояние препятствий)`. BFS по комнатам не обнаружит ключ за собственной дверью. Для первого среза достаточно ограничить число ключей и состояний. Позже симулятор дополнительно проверяет обязательные возвраты, допустимые падения и возможность восстановиться после загрузки на середине маршрута.

**Как это упрощает добавление новой механики** — режим задаёт собственные правила графа, а новый тип комнаты добавляется сценой с коннекторами и правилами размещения.

### Графика по слоям

В текущем `project.godot` указан Forward Plus. Берём его за основной профиль ПК и проверяем настройки в установленной Godot 4.8 .NET. Генератор, сборка сцен и управление ресурсами остаются на C#. Для материалов используются ресурсы Godot. Если нужен собственный GPU-шейдер, он пишется на языке шейдеров Godot как графический ресурс, который настраивает C#.

| Слой | Предлагаемая реализация |
| --- | --- |
| Геометрия | Значимый силуэт и масштаб сначала задают архитектурные модули. Использовать набор совместимых стен, дверей, лестниц, пропсов и элементов разрушения. Переход рельефа к фундаменту закрывать геометрией или маской примыкания. Показывать разные степени износа через материал и декали |
| PBR | Материалу задать albedo, roughness, normal и при необходимости AO или metallic. Цветовые текстуры интерпретировать как цвет, карты свойств как данные. Смешивать несколько поверхностей по уклону, влаге и маскам размещения. На крупных плоскостях совмещать макровариацию с детальным normal. Использовать трипланарное отображение выборочно, где заметны растянутые UV |
| Свет | У каждого ключевого кадра есть видимый или понятный источник света. Приоритет — силуэт врага, форма прохода и видимость интерактивного объекта. Для фиксированных цельных зон рассмотреть запечённый свет. При перестановке секций на лету сравнить динамическое освещение с SDFGI на эталонной сцене. Запекание модульных сцен отдельно проверять на стыках. Отражения в мокрых зонах проверять с локальными зондами и SSR по отдельности |
| Атмосфера | Дальний туман передаёт глубину, локальные объёмы выделяют участки с паром и пылью. Проверять, что фонарь и аварийные лампы сохраняют форму в движении. Профиль определяет плотность, цвет, дистанции и ограничение теневых источников для тумана. Частицы и декали имеют дистанции отключения |
| Постобработка | Один базовый цветовой профиль на локацию с переходами между зонами. Подобрать экспозицию, тональную компрессию и умеренный glow по контрольным кадрам. Сравнить нативное разрешение с TAA и отдельный режим апскейлинга. В режиме FSR 2.2 временное сглаживание выполняет сам апскейлер. Проверять шлейфы на проводах, листве и решётках при движении камеры |
| Видимость | Декор группируется по чанку и типу меша в `MultiMesh`. Границы групп должны соответствовать реальному объёму. Для дальних фасадов и плотных скоплений декора использовать отдельную упрощённую геометрию. Окклюзия помогает в помещениях и за крупными стенами. Интерактивные объекты сохраняют собственный жизненный цикл |

Шейдер и свет должны поддерживать выбранную композицию. Для пробной локации берём три кадра от первого лица. На входе силуэт станции виден через дальний туман. У служебного прохода холодное освещение и влажный бетон выделяют дверь и следы. После цели аварийный свет меняет знакомый маршрут, сохраняя ориентир для возвращения. Для каждого кадра задать контрольную позу камеры, световой профиль и видимые ориентиры. Так изменения генератора можно сравнивать визуально между коммитами.

**Как это упрощает добавление новой механики** — протечка, отключение питания или заражённая зона меняют локальные профили поверхностей, света и атмосферы через данные зоны.

### C# 14 и .NET 10 по месту

| Возможность | Где окупается | Проверка |
| --- | --- | --- |
| `readonly record struct`, `required`, `init` | `ChunkCoord`, `PlacementId`, описание входа и короткие значения в очередях. Обязательные поля профиля задаются при создании | Крупные поля высот держать в буферах с явным владельцем. `required` дополняется валидацией диапазонов и ссылок |
| `Span<T>`, `ReadOnlySpan<T>` и новые преобразования C# 14 | Синхронно заполнять последовательные строки карты высот, индексы меша и рабочие окна эрозии, передавая срезы без копирования | Через очередь и `await` передавать владельца буфера или `ReadOnlyMemory<T>`. Доступ к `Span<T>` ограничивать этапом вычислений |
| `ArrayPool<T>` | Переиспользовать временные крупные буферы нормалей, весов, карт расстояний и фаз эрозии | Сравнить с обычным массивом через BenchmarkDotNet. Возвращать буфер после завершения всех читателей, в том числе при отмене |
| `Vector<T>` | Обработка длинных массивов высот и весов, если скалярная версия измеримо ограничивает пропускную способность | Сравнить скалярный и SIMD-результат. В местах, где числовая погрешность меняет выбор маршрута или размещения, использовать целочисленный или квантизованный результат |
| Extension-блоки C# 14 | Небольшие операции границы Godot, например преобразование доменных координат и формирование буфера движка | Зависимость направлена от адаптера к Logic. Формулы высот и маршрутов остаются в домене |
| `field` в C# 14 | Валидация присваивания в обычных C#-настройках, когда достаточно простого setter | Совместимость с `[Export]` проверять минимальным примером в проекте 4.8. Проверки между полями выполнять при создании снимка профиля |
| `FrozenDictionary` и `FrozenSet` | Снимки каталогов по ID после загрузки и валидации. Потоки генерации читают готовые данные | Для генерации сохранять явно заданный порядок обработки ключей. Изменение каталога создаёт новый снимок |
| `Channel<T>`, `CancellationToken`, `PriorityQueue<TElement,TPriority>` | Ограниченная очередь результатов, конечное число исполнителей, приоритет близких чанков и отмена при телепорте. Использовать стабильный дополнительный ключ для равных приоритетов | Проверить насыщение, отзывчивость при отмене и освобождение буферов отброшенных работ. Размер очереди зависит от лимита памяти |
| `JsonSerializerContext` и `LoggerMessage` | Сейвы процедурного состояния, отчёты генерации и диагностика по seed и стадии | Проверить совместимость версий сейва. Логировать события этапов и агрегаты, избегая сообщений по вершинам и объектам |
| `TimeProvider` | Измерение этапов, бюджеты планирования публикаций и управляемое время в тестах | Seed и план не зависят от времени. Бюджет меняет момент публикации, а результаты уточняются только данными профиля |

Для прототипа выбираем один детерминированный C#-генератор шума и фиксированный алгоритм смешивания seed. Числа для воспроизводимости меша и для принятия игрового решения имеют разные требования. Геометрия допускает малую погрешность в пределах тестового допуска. При сравнении кандидатов, присвоении биома, определении прохода и выборке важных размещений нужна стабильная дискретизация. Её проверяем на Windows и Linux.

Генератор формирует данные в пуле ограниченных фоновых задач. Публикация через `ArrayMesh.AddSurfaceFromArrays` и присоединение нод выполняются на главном потоке по бюджету. Перед передачей буфера адаптеру сверяется идентификатор перехода. После загрузки важного чанка коллизии становятся активны раньше, чем игрок получает управление. Точные свойства упаковки, копирования и lifetime буфера проверяются локальным интеграционным тестом до внедрения пула на границе Godot.

**Как это упрощает добавление новой механики** — новый этап работает со снимком данных, выдаёт результаты по общему контракту и использует существующие отмену, учёт памяти и диагностику.

### Критерии визуального качества

- Собрать эталонную сцену с фиксированным seed, контрольными кадрами и повторяемым маршрутом. Для каждого кадра хранить позу камеры, настройки рендера, профиль света и ожидаемую игровую информацию. Отдельно записать типовой проход на пользовательской скорости.
- На выбранных GPU фиксировать разрешение, драйвер, конфигурацию, холодный и прогретый запуск. Для цели 60 FPS полный кадр укладывается примерно в 16,7 мс. Это цель измерения, фактическое распределение между CPU, GPU и запуском чанков определяется профилированием.
- Сравнивать качество по конкретным дефектам. Швы в рельефе и свете, заметная подмена LOD при беге, мерцание тонкой геометрии, шлейфы, ступени в тумане, читаемость силуэтов, двери и ориентиров. CPU и GPU проверять раздельно.
- Профили **«Ультра»**, **«Высокий»** и **«Сбалансированный»** различаются дальностью декора, качеством теней, отражениями, туманом и наложением постэффектов. Состав маршрута, коллизии и видимость обязательной игровой информации сохраняются.
- Добавлять эффекты по одному на эталонном маршруте и фиксировать изменение GPU-времени и пользу для кадра. После смены материальных или графических настроек повторять запись входа, движения и возврата. Скриншот дополняет запись, поскольку временные артефакты заметны в движении.

### Первая локация с заделом на продакшен

Собираем **служебный корпус карантинной станции** как короткий маршрут от КПП через закрытый проход к электрощитовой и обратно. У игрока есть видимая цель, развилка и короткий путь назад после включения питания. В состав первого варианта входит один уличный участок и два интерьера. Seed выбирает одну из двух допустимых связок между участками и меняет декор. Для каждого варианта сохраняются точки входа, цель и гарантированный выход.

| Что заложить сразу | Как это позволит развивать локацию |
| --- | --- |
| Одна запись в LevelCatalog, один профиль локации и три отдельных шаблона участков | Локация открывается обычным переходом Horror. Склад или второй корпус добавляются отдельным шаблоном с совместимым входом и записью в профиле |
| У каждого шаблона есть устойчивая метка, границы, коннекторы, места для целей и контрольная поза камеры | Можно заменить серую геометрию на финальную сцену, затем улучшать материалы, свет, звук и декор независимо от правил маршрута. Изменение коннекторов требует повторной проверки проходимости |
| Состояние питания, дверей и собранных предметов хранится по устойчивым ID | Эвакуационный режим, новый порядок целей и повторная загрузка участка используют существующие контракты. Старые сейвы привязаны к версии плана и профиля |
| Участок можно целиком собрать по seed в тестовой сцене | Дизайнер проверяет его до подключения к основному маршруту. Семена из найденных дефектов становятся регрессиями, а контрольные кадры показывают, как меняется качество |
| У каждого участка есть измеряемый бюджет нод, памяти и времени публикации | Добавление корпуса оценивается по тем же метрикам. Стриминг, пулы и дополнительный LOD вводятся при достижении измеренного ограничения |

**Первый чекпоинт.** Пройти маршрут от входа до цели и обратно на обоих вариантах связки. Сохраниться перед включением питания и после него, перезагрузить оба сейва и проверить состояние двери. Записать три контрольных кадра и короткий проход с замером времени кадра. Затем добавить пробный четвёртый шаблон участка через каталог и профиль, чтобы проверить расширяемость на практике.


### Документация для реализации

- Microsoft описывает extension-блоки, `field` и преобразования Span в [списке изменений C# 14](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14).
- Настройки освещения, тумана и постобработки описаны в документации Godot по [окружению](https://docs.godotengine.org/en/stable/tutorials/3d/environment_and_post_processing.html), [глобальному освещению](https://docs.godotengine.org/en/stable/tutorials/3d/global_illumination/index.html) и [масштабированию 3D-разрешения в 4.8](https://docs.godotengine.org/en/4.8/tutorials/3d/resolution_scaling.html).
- Для рендера чанков и параллельной подготовки полезны справочники по [диапазонам видимости](https://docs.godotengine.org/en/stable/tutorials/3d/visibility_ranges.html), [инстансингу через MultiMesh](https://docs.godotengine.org/en/stable/tutorials/performance/using_multimesh.html) и [потокобезопасным API Godot](https://docs.godotengine.org/en/stable/tutorials/performance/thread_safe_apis.html). Сигнатуры используемых C#-методов сверяются со сборкой GodotSharp 4.8.


---

## PROJECTT_INTEGRATION.md

# Карта интеграции projectt → Horror

Источник — D:/vs/projectt. Группировка выполнена по путям и именам файлов. Назначение предварительное, совместимость и реализация требуют проверки. Исходный проект не изменён.

## Порядок переноса

1. Выбрать нужную механику и проверить её исходники и тесты.
2. Сопоставить правила с Horror.Logic, адаптеры со src/game и src/ui.
3. Перенести ресурсы с обновлением ссылок и проверить в Godot.
4. Подключать native_cpp и addons только после проверки лицензий, сборки и измерений.

## Файлы по каталогам

### .

Настройки проекта и сборки. Не переносить целиком.

- `.gdlintrc` — Конфигурация или вспомогательный файл «.gdlintrc».
- `.gitignore` — Конфигурация или вспомогательный файл «.gitignore».
- `Droj.csproj` — Настройки сборки C#.
- `Droj.sln` — Решение .NET.
- `project.godot` — Настройки проекта Godot.
- `README.md` — Документ «ДРОЖЬ (DROJ) — Модульный монолит на Godot 4.7».

### .github/workflows

Конфигурация и автоматизация проекта.

- `ci.yml` — Конфигурация CI.

### addons/droj_framework

Подключаемые расширения. Проверить необходимость и лицензии.

- `DrojFrameworkPlugin.cs` — Редакторский плагин Godot 4.7 .NET, регистрирующий кастомные C#-узлы фреймворка.
- `plugin.cfg` — Конфигурация расширения.

### addons/droj_native

Подключаемые расширения. Проверить необходимость и лицензии.

- `droj_native.gdextension` — Подключение нативной библиотеки.

### data

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `default_game_config.tres` — Ресурс Godot с параметрами «default_game_config».

### data/abilities

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `ability_frost_bolt.tres` — Ресурс Godot с параметрами «ability_frost_bolt».
- `ability_frost_nova.tres` — Ресурс Godot с параметрами «ability_frost_nova».

### data/armor

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `warden_plate.tres` — Ресурс Godot с параметрами «warden_plate».
- `winter_cloak.tres` — Ресурс Godot с параметрами «winter_cloak».

### data/dialogues

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `elder_dialogue.tres` — Ресурс Godot с параметрами «elder_dialogue».

### data/items

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `herb_warmth.tres` — Ресурс Godot с параметрами «herb_warmth».

### data/localization

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `translation.csv` — Таблица локализации.

### data/loot

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `robot_loot_table.tres` — Ресурс Godot с параметрами «robot_loot_table».

### data/quests

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `quest_clear_sector.tres` — Ресурс Godot с параметрами «quest_clear_sector».
- `quest_defeat_warden.tres` — Ресурс Godot с параметрами «quest_defeat_warden».
- `quest_survive_blizzard.tres` — Ресурс Godot с параметрами «quest_survive_blizzard».

### data/recipes

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `recipe_frost_blade.tres` — Ресурс Godot с параметрами «recipe_frost_blade».
- `recipe_warmth_tonic.tres` — Ресурс Godot с параметрами «recipe_warmth_tonic».
- `recipe_winter_cloak.tres` — Ресурс Godot с параметрами «recipe_winter_cloak».

### data/stats

Контент Godot. Переносить после проверки схем ресурсов и ссылок.

- `enemy_archer_stats.tres` — Ресурс Godot с параметрами «enemy_archer_stats».
- `enemy_boss_stats.tres` — Ресурс Godot с параметрами «enemy_boss_stats».
- `enemy_bruiser_stats.tres` — Ресурс Godot с параметрами «enemy_bruiser_stats».
- `enemy_scout_stats.tres` — Ресурс Godot с параметрами «enemy_scout_stats».
- `enemy_wolf_stats.tres` — Ресурс Godot с параметрами «enemy_wolf_stats».
- `frost_blade.tres` — Ресурс Godot с параметрами «frost_blade».
- `frost_reaver.tres` — Ресурс Godot с параметрами «frost_reaver».
- `iron_blade.tres` — Ресурс Godot с параметрами «iron_blade».
- `player_stats.tres` — Ресурс Godot с параметрами «player_stats».

### docs

Документация и ограничения исходного проекта.

- `UNIMPLEMENTED_AND_LIMITATIONS.md` — Документ «Осознанно не реализовано и ограничения».

### docs/adr

Документация и ограничения исходного проекта.

- `001-modular-monolith-and-domain-separation.md` — Документ «ADR-001: Модульный монолит и изоляция домена».
- `002-data-format-tres-and-json-saves.md` — Документ «ADR-002: Форматы данных (.tres для контента, JSON v2 для сохранений)».
- `003-deterministic-singleplayer-simulation.md` — Документ «ADR-003: Детерминированная одиночная симуляция».
- `004-hybrid-gdscript-csharp-cpp20-architecture.md` — Документ «ADR-004: Гибридная архитектура GDScript 2.0 + C# (.NET 8) + C++20 (GDExtension)».

### docs/architecture

Документация и ограничения исходного проекта.

- `module_map.md` — Документ «Карта модулей и правила зависимостей (Дрожь / DROJ)».

### docs/guides

Документация и ограничения исходного проекта.

- `adding_content.md` — Документ «Добавление контента и миграция данных».
- `performance_budget.md` — Документ «Бюджеты производительности (Дрожь / DROJ)».

### native_cpp

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `CMakeLists.txt` — Конфигурация или вспомогательный файл «CMakeLists.txt».
- `SConstruct` — Конфигурация или вспомогательный файл «SConstruct».

### native_cpp/include/droj/core

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `aaa_character_rig_solver.hpp` — Определяет `RigVec3`, `RigQuat`, `SwingTwistResult`.
- `acoustic_ray_occlusion.hpp` — Определяет `AcousticObstacleBox`, `AcousticSampleResult`, `AcousticRayEstimator`.
- `audio_dsp_engine.hpp` — Определяет `BiquadFilter`, `class`, `CombFilter`.
- `audio_foley_synth.hpp` — Определяет `class`, `FoleyVoice`, `FoleyModalSynthesizer`.
- `binaural_hrtf_panner.hpp` — Определяет `BinauralParams`, `BinauralHrtfPanner`.
- `boss_phase_and_finisher_fsm.hpp` — Определяет `class`, `BossMoveSpec`, `FinisherChoreographyState`.
- `camera_shake_and_dof.hpp` — Определяет `CameraFxState`, `CameraShakeAndDofSolver`.
- `combat_frame_engine.hpp` — Определяет `class`, `BufferedInput`, `StatusInstance`.
- `combo_dag_and_buffer.hpp` — Определяет `class`, `ComboNodeDef`, `BufferedInput`.
- `ecs_registry.hpp` — Определяет `EntityId`, `ISparseStorage`, `SparseSet`.
- `flow_field_nav.hpp` — Определяет `Vec2f`, `CrowdAgent`, `FlowFieldNav`.
- `goap_utility_ai.hpp` — Определяет `WorldState`, `GoapAction`, `GoapPlanResult`.
- `job_system.hpp` — Определяет `JobCounter`, `JobTask`, `WorkStealingDeque`.
- `lighting_atmosphere.hpp` — Определяет `RgbColor`, `Vec3f`, `AtmosphereInputs`.
- `lightning_and_thunder_sim.hpp` — Определяет `PendingThunderEvent`, `ArcticStormFxScheduler`.
- `lockon_and_telegraph_ai.hpp` — Определяет `LockOnCandidate`, `class`, `LockOnAndTelegraphSystem`.
- `lod_and_culling_grid.hpp` — Определяет `FrustumPlane`, `LodThresholds`, `LightCandidate`.
- `loot_and_economy_graph.hpp` — Определяет `LootEntry`, `VoseAliasLootSampler`, `CraftRecipeNode`.
- `memory_arenas.hpp` — Определяет `FrameArena`, `ScopedArenaMarker`, `FixedBlockPool`.
- `posture_and_deflect_fsm.hpp` — Определяет `class`, `PostureConfig`, `IncomingStrike`.
- `procedural_combat_ik.hpp` — Определяет `Vec3a`, `TwoBoneIkOutput`, `ProceduralCombatIkSolver`.
- `procedural_music_sequencer.hpp` — Определяет `class`, `SequencerContext`, `NordicMusicSynthesizer`.
- `projectile_ballistics_and_parry.hpp` — Определяет `BallisticVec3`, `class`, `ProjectileConfig`.
- `quest_dag_validator.hpp` — Определяет `QuestStageNodeCpp`, `QuestDagReport`, `QuestDagValidator`.
- `quest_fsm_and_dialogue.hpp` — Определяет `class`, `QuestObjective`, `QuestTransition`.
- `ribbon_and_trail_mesh_sim.hpp` — Определяет `RibbonControlPoint`, `RibbonVertex`, `WeaponTrailSplineBuilder`.
- `spatial_bvh.hpp` — Определяет `Vec3f`, `Aabb3f`, `DynamicBvh`.
- `squad_tactical_blackboard.hpp` — Определяет `class`, `TacticalSlot`, `ThreatEntry`.
- `swept_melee_collision.hpp` — Определяет `class`, `Vec3c`, `BladeSegmentSample`.
- `telemetry_replay.hpp` — Определяет `FrameBudgetSample`, `PercentileReport`, `ReplayInputFrame`.
- `terrain_erosion.hpp` — Определяет `Point2f`, `ErosionParams`, `TerrainErosionGenerator`.
- `thermal_simulation.hpp` — Определяет `HeatSource`, `ThermalSample`, `ThermalSimulationGrid`.
- `verlet_rope_and_cloth_sim.hpp` — Определяет `ClothVec3`, `DistanceConstraint`, `SphereCollider`.
- `vfx_particle_field.hpp` — Определяет `class`, `VfxParticle`, `ParticleBurstRequest`.
- `volumetric_cloud_and_snow_sim.hpp` — Определяет `SnowAccumulationGrid`.

### native_cpp/src

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `register_types.cpp` — Исходник C++ для модуля «register_types».
- `register_types.hpp` — Исходник C++ для модуля «register_types».

### native_cpp/src/core

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `aaa_character_rig_solver.cpp` — Исходник C++ для модуля «aaa_character_rig_solver».
- `acoustic_ray_occlusion.cpp` — Исходник C++ для модуля «acoustic_ray_occlusion».
- `audio_dsp_engine.cpp` — Исходник C++ для звука.
- `audio_foley_synth.cpp` — Исходник C++ для звука.
- `binaural_hrtf_panner.cpp` — Исходник C++ для модуля «binaural_hrtf_panner».
- `boss_phase_and_finisher_fsm.cpp` — Исходник C++ для модуля «boss_phase_and_finisher_fsm».
- `camera_shake_and_dof.cpp` — Исходник C++ для камеры.
- `combat_frame_engine.cpp` — Исходник C++ для боя.
- `combo_dag_and_buffer.cpp` — Исходник C++ для модуля «combo_dag_and_buffer».
- `ecs_registry.cpp` — Исходник C++ для модуля «ecs_registry».
- `flow_field_nav.cpp` — Определяет `Node`.
- `goap_utility_ai.cpp` — Определяет `PlanNode`, `QueueEntry`, `WorldStateHash`.
- `job_system.cpp` — Исходник C++ для модуля «job_system».
- `lighting_atmosphere.cpp` — Исходник C++ для модуля «lighting_atmosphere».
- `lightning_and_thunder_sim.cpp` — Исходник C++ для модуля «lightning_and_thunder_sim».
- `lockon_and_telegraph_ai.cpp` — Исходник C++ для ИИ.
- `lod_and_culling_grid.cpp` — Определяет `ScoredLight`.
- `loot_and_economy_graph.cpp` — Исходник C++ для добычи.
- `memory_arenas.cpp` — Исходник C++ для модуля «memory_arenas».
- `posture_and_deflect_fsm.cpp` — Исходник C++ для модуля «posture_and_deflect_fsm».
- `procedural_combat_ik.cpp` — Исходник C++ для боя.
- `procedural_music_sequencer.cpp` — Исходник C++ для модуля «procedural_music_sequencer».
- `projectile_ballistics_and_parry.cpp` — Исходник C++ для модуля «projectile_ballistics_and_parry».
- `quest_dag_validator.cpp` — Исходник C++ для квестов.
- `quest_fsm_and_dialogue.cpp` — Исходник C++ для квестов.
- `ribbon_and_trail_mesh_sim.cpp` — Исходник C++ для ИИ.
- `spatial_bvh.cpp` — Исходник C++ для модуля «spatial_bvh».
- `squad_tactical_blackboard.cpp` — Исходник C++ для модуля «squad_tactical_blackboard».
- `swept_melee_collision.cpp` — Исходник C++ для модуля «swept_melee_collision».
- `telemetry_replay.cpp` — Исходник C++ для модуля «telemetry_replay».
- `terrain_erosion.cpp` — Определяет `XorShift64`.
- `thermal_simulation.cpp` — Исходник C++ для модуля «thermal_simulation».
- `verlet_rope_and_cloth_sim.cpp` — Исходник C++ для модуля «verlet_rope_and_cloth_sim».
- `vfx_particle_field.cpp` — Исходник C++ для модуля «vfx_particle_field».
- `volumetric_cloud_and_snow_sim.cpp` — Исходник C++ для модуля «volumetric_cloud_and_snow_sim».

### native_cpp/src/godot_bindings

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `droj_native_ai_director.cpp` — Исходник C++ для ИИ.
- `droj_native_ai_director.hpp` — Определяет `DrojNativeAiDirector`.
- `droj_native_av_server.cpp` — Исходник C++ для модуля «droj_native_av_server».
- `droj_native_av_server.hpp` — Определяет `DrojNativeAvServer`.
- `droj_native_combat_anim_server.cpp` — Исходник C++ для боя.
- `droj_native_combat_anim_server.hpp` — Определяет `DrojNativeCombatAnimServer`.
- `droj_native_combat_server.cpp` — Исходник C++ для боя.
- `droj_native_combat_server.hpp` — Определяет `DrojNativeCombatServer`.
- `droj_native_world_server.cpp` — Исходник C++ для мира.
- `droj_native_world_server.hpp` — Определяет `DrojNativeWorldServer`.

### native_cpp/tests

C++ и сборка GDExtension. Оценивать отдельно по профилю производительности.

- `test_native_av_systems.cpp` — Исходник C++ для тестирования.
- `test_native_combat_anim.cpp` — Исходник C++ для боя.
- `test_native_core.cpp` — Определяет `TransformComp`, `HealthComp`.
- `test_native_extended.cpp` — Исходник C++ для тестирования.

### scenes

Сцены Godot. Сопоставить узлы, ресурсы и пути скриптов.

- `main.tscn` — Сцена Godot с узлами MainMenu, Background, CenterContainer, VBox.

### scenes/actors

Сцены Godot. Сопоставить узлы, ресурсы и пути скриптов.

- `enemy.tscn` — Сцена Godot с узлами Enemy, CollisionShape3D, NavigationAgent3D, MeshRoot.
- `player.tscn` — Сцена Godot с узлами Player, CollisionShape3D, HeroVisualRig, CameraPivot.

### scenes/debug

Сцены Godot. Сопоставить узлы, ресурсы и пути скриптов.

- `perf_overlay.tscn` — Сцена Godot с узлами PerfOverlay, Panel, MetricsLabel.

### scenes/game

Сцены Godot. Сопоставить узлы, ресурсы и пути скриптов.

- `winter_world.tscn` — Сцена Godot с узлами WinterWorld, NavigationRegion3D, Actors, ChunkStreamer.

### scenes/ui

Сцены Godot. Сопоставить узлы, ресурсы и пути скриптов.

- `hud.tscn` — Сцена Godot с узлами HUD, Margin, TopLeft, HpLabel.
- `pause_menu.tscn` — Сцена Godot с узлами PauseMenu, Dim, CenterContainer, VBox.
- `save_load_menu.tscn` — Сцена Godot с узлами SaveLoadMenu, Panel, VBox, Slot0.
- `settings_menu.tscn` — Сцена Godot с узлами SettingsMenu, Panel, VBox, PresetRow.

### shaders

Графические эффекты. Проверить рендерер и стоимость на ПК.

- `aurora_winter_sky.gdshader` — Шейдер Godot для шейдера.
- `campfire_volumetric_ember.gdshader` — Шейдер Godot для шейдера.
- `cloth_frost_cape.gdshader` — Шейдер Godot для шейдера.
- `frost_foliage.gdshader` — Шейдер Godot для шейдера.
- `frost_hit_postprocess.gdshader` — Шейдер Godot для шейдера.
- `ice_crystal.gdshader` — Шейдер Godot для шейдера.
- `ice_refraction_caustics.gdshader` — Шейдер Godot для шейдера.
- `post_process.gdshader` — Шейдер Godot для шейдера.
- `runic_weapon_aura.gdshader` — Шейдер Godot для шейдера.
- `shield_frost_ward.gdshader` — Шейдер Godot для шейдера.
- `snow_sparkle_pbr.gdshader` — Шейдер Godot для шейдера.
- `snow_terrain.gdshader` — Шейдер Godot для шейдера.
- `torch_ember_billboard.gdshader` — Шейдер Godot для шейдера.
- `volumetric_blizzard_fog.gdshader` — Шейдер Godot для шейдера.
- `water_fjord_ice_edge.gdshader` — Шейдер Godot для шейдера.

### shaders/compute

Графические эффекты. Проверить рендерер и стоимость на ПК.

- `blizzard_particles.glsl` — Определяет `ParticleData`.
- `snow_footprint_sim.glsl` — Конфигурация или вспомогательный файл «snow_footprint_sim.glsl».

### src/core/ai

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `boss_phase_model.gd` — Определяет `Phase`, `reset`, `tick`.
- `enemy_perception_model.gd` — Определяет `_init`, `update_perception`, `force_alert`.
- `enemy_tactics_model.gd` — Определяет `setup`, `begin_windup`, `tick_windup`.
- `enemy_telegraph_model.gd` — Определяет `Phase`, `_init`, `start_attack`.
- `squad_coordinator_model.gd` — Определяет `_init`, `tick`, `request_attack_token`.

### src/core/animation

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `combat_ik_math_core.gd` — Определяет `solve_two_bone_analytic`, `solve_fabrik_chain`, `add_recoil_impulse`.
- `ik_math_core.gd` — Определяет `solve_two_bone`, `solve_fabrik`, `solve_clamped_look_at`.
- `procedural_gait_model.gd` — Определяет `GaitMode`, `_init`, `tick`.
- `spring_dynamics_model.gd` — Определяет `_init`, `configure`, `reset`.
- `weapon_trail_math.gd` — Определяет `_init`, `push_sample`, `tick`.

### src/core/audio

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `audio_mix_core.gd` — Определяет `MusicState`, `compute_stem_weights`, `compute_acoustic_filter`.

### src/core/combat

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `ability_system.gd` — Определяет `equip_ability`, `get_ability_in_slot`, `get_slot_count`.
- `combat_telemetry_model.gd` — Определяет `tick`, `record_outgoing_hit`, `record_incoming_damage`.
- `combo_chain_model.gd` — Определяет `_init`, `tick`, `get_current_stamina_cost`.
- `combo_dag_core.gd` — Определяет `InputKind`, `AnimPhase`, `_init`.
- `damage_calculator.gd` — Определяет `allocate_attack_id`, `reset`, `compute_hit`.
- `hitbox_math.gd` — Определяет `is_in_melee_cone`, `is_in_aoe_circle`, `compute_knockback_dir`.
- `input_command_buffer.gd` — Определяет `Command`, `_init`, `push`.
- `parry_and_stagger_model.gd` — Определяет `GuardState`, `ParryOutcome`, `_init`.
- `posture_deflect_core.gd` — Определяет `DefenseOutcome`, `_init`, `get_active_deflect_window_sec`.
- `projectile_ballistics_model.gd` — Определяет `_init`, `step`, `is_expired`.
- `status_effect_system.gd` — Определяет `EffectType`, `apply_effect`, `tick`.

### src/core/crafting

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `crafting_system.gd` — Определяет `register_recipe`, `get_recipe`, `get_all_recipes`.

### src/core/data

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `ability_def.gd` — Определяет `AbilityType`, `validate`.
- `actor_stats_def.gd` — Определяет `validate`.
- `armor_def.gd` — Определяет `validate`.
- `biome_zone_def.gd` — Определяет `validate`.
- `content_registry.gd` — Определяет `register_actor`, `register_weapon`, `register_armor`.
- `dialogue_def.gd` — Определяет `validate`.
- `game_config_def.gd` — Определяет `validate`.
- `item_def.gd` — Определяет `Category`, `validate`.
- `loot_table_def.gd` — Определяет `validate`, `to_roll_entries`.
- `quest_def.gd` — Определяет `ObjectiveType`, `validate`.
- `recipe_def.gd` — Определяет `Category`, `OutputType`, `validate`.
- `save_schema.gd` — Определяет `build_payload`, `validate_and_migrate`, `_migrate_v1_to_v2`.
- `weapon_def.gd` — Определяет `validate`.

### src/core/dialogue

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `dialogue_model.gd` — Определяет `start_dialogue`, `end_dialogue`, `get_current_view`.

### src/core/inventory

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `equipment_loadout.gd` — Определяет `equip_weapon`, `equip_armor`, `get_damage_reduction`.
- `inventory_model.gd` — Определяет `_init`, `add_item`, `remove_item`.
- `inventory_sort_and_filter.gd` — Определяет `SortMode`, `filter_and_sort_slots`.
- `loot_roller.gd` — Определяет `roll_drops`.
- `quick_slot_model.gd` — Определяет `bind_slot`, `get_bound_item`, `tick`.
- `stash_and_loadout_serializer.gd` — Определяет `serialize_extended`, `validate_extended`, `restore_quick_slots`.
- `stat_comparison_model.gd` — Определяет `compare_weapon`, `compare_armor`, `format_delta`.

### src/core/quests

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `dialogue_tree_core.gd` — Определяет `DialogueChoice`, `_init`, `DialogueNode`.
- `quest_chain_model.gd` — Определяет `ChainStatus`, `register_stage`, `get_stage_status`.
- `quest_graph_core.gd` — Определяет `QuestStatus`, `QuestCategory`, `QuestObjectiveDef`.
- `quest_objective_evaluator.gd` — Определяет `evaluate_condition_tree`, `map_gameplay_event_to_objective`.
- `quest_tracker_model.gd` — Определяет `add_quest`, `advance_objective`, `get_quest_status`.
- `radiant_contract_generator.gd` — Определяет `generate_contract`.

### src/core/rigging

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `aaa_rig_math_core.gd` — Определяет `decompose_swing_twist`, `clamp_swing_cone`, `compute_pole_vector`.

### src/core/state

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `enemy_domain_state.gd` — Определяет `_init`, `tick`, `apply_damage`.
- `player_domain_state.gd` — Определяет `_init`, `tick`, `try_start_dash`.
- `world_session_state.gd` — Определяет `Outcome`, `_init`, `advance_time`.

### src/core/survival

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `campfire_fuel_model.gd` — Определяет `FireStage`, `_init`, `tick`.
- `temperature_model.gd` — Определяет `tick`, `add_warmth`, `get_frost_ratio`.

### src/core/visual

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `atmosphere_math_core.gd` — Определяет `QualityTier`, `evaluate_atmosphere_state`, `kelvin_to_color`.

### src/core/world

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `atmosphere_lighting_model.gd` — Определяет `evaluate_atmosphere`, `_resolve_zone_fog_tint`.
- `biome_hazard_model.gd` — Определяет `HazardPhase`, `HazardKind`, `_init`.
- `biome_layout_model.gd` — Определяет `Zone`, `setup`, `get_zone_at`.
- `day_night_model.gd` — Определяет `_init`, `tick`, `get_sun_pitch_rad`.
- `deterministic_rng.gd` — Определяет `mix_seed`, `create_rng`, `shuffle_vec2`.
- `exploration_codex_model.gd` — Определяет `record_zone_visit`, `record_enemy_defeat`, `record_craft`.
- `poisson_disk_sampler.gd` — Определяет `sample`, `_is_valid_point`.
- `pool_metrics_model.gd` — Определяет `_init`, `record_acquire`, `record_release`.
- `shrine_blessing_model.gd` — Определяет `BlessingType`, `tick`, `try_activate`.
- `spatial_hash_grid.gd` — Определяет `_init`, `clear`, `upsert`.
- `weather_front_model.gd` — Определяет `WeatherState`, `setup`, `tick`.

### src/data/quests

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `droj_dialogue_scripts.gd` — Определяет `register_all`, `_build_scout_torin`, `_build_master_halvar`.
- `droj_guild_bounty_arcs.gd` — Определяет `register_guild_bounties`, `_build_g01_blood_miller`, `_build_g02_ash_colossus`.
- `droj_quest_catalog.gd` — Определяет `register_main_story`, `_build_q01_awakening_of_ash`, `_build_q02_blade_of_dusk`.
- `droj_side_and_faction_quests.gd` — Определяет `register_side_and_faction`, `_build_s01_smiths_debt`, `_build_s02_shadow_of_the_warden`.
- `droj_world_lore_quests.gd` — Определяет `register_world_lore_quests`, `_build_w01_forge_pact`, `_build_w02_echo_of_the_well`.

### src/data/rigging

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `aaa_rig_calibration_data.gd` — Скрипт «aaa_rig_calibration_data».

### src/game

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `game_session_controller.gd` — Определяет `AppState`, `_ready`, `_process`.

### src/game/animation

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `biped_procedural_animator.gd` — Определяет `bind_rig`, `update_state`, `play_attack`.
- `boss_warden_animator.gd` — Определяет `bind_boss_parts`, `trigger_overhead_slam`, `trigger_stagger`.
- `camera_cinematic_rig.gd` — Определяет `CameraMode`, `_ready`, `bind_camera`.
- `combat_animation_tree_bridge.gd` — Определяет `_ready`, `_process`, `travel_to_state`.
- `combat_hitstop_and_recoil.gd` — Определяет `bind_pivots`, `trigger_attack_impact`, `trigger_shield_block`.
- `facial_and_visor_animator.gd` — Определяет `VisorMood`, `bind_targets`, `set_mood`.
- `procedural_animation_library.gd` — Определяет `build_biped_library`, `_make_idle`, `_make_locomotion`.
- `procedural_ik_foot_placement.gd` — Определяет `bind_rig`, `update_foot_placement`, `get_pelvis_offset_y`.
- `quadruped_procedural_animator.gd` — Определяет `bind_quadruped`, `update_quadruped`.
- `skeleton_ik_combat_modifier.gd` — Определяет `_process`, `add_hit_recoil`, `get_recoil_offset`.
- `skeleton_ik_rig_builder.gd` — Определяет `build_humanoid_skeleton`, `_try_create_modifier`.
- `weapon_trail_ribbon.gd` — Определяет `_ready`, `bind_markers`, `set_emitting`.

### src/game/audio

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `acoustic_occlusion_probe.gd` — Определяет `_ready`, `_physics_process`, `probe_at_position`.
- `adaptive_music_director.gd` — Определяет `_ready`, `_process`, `set_music_context`.
- `ambient_wind_and_hearth_synth.gd` — Определяет `_ready`, `_process`, `set_environment_levels`.
- `audio_snapshot_interpolator.gd` — Определяет `SnapshotId`, `_process`, `transition_to_snapshot`.
- `binaural_spatial_panner.gd` — Определяет `evaluate_binaural_cue`.
- `combat_impact_audio_router.gd` — Определяет `_ready`, `bind_targets`, `on_parry_success`.
- `procedural_foley_player.gd` — Определяет `FoleyType`, `_ready`, `_process`.
- `spatial_audio_bus_manager.gd` — Определяет `_ready`, `_process`, `set_acoustic_state`.
- `voice_and_howl_formant_synth.gd` — Определяет `_ready`, `_process`, `trigger_wolf_howl`.

### src/game/combat

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `boss_choreography_controller.gd` — Определяет `BossPhase`, `setup`, `step_boss_ai`.
- `combat_and_quest_integration_router.gd` — Определяет `_ready`, `notify_perfect_deflect`, `notify_enemy_defeated`.
- `combat_audio_foley_bridge.gd` — Определяет `_ready`, `_exit_tree`, `register_stream`.
- `combat_camera_and_finisher_director.gd` — Определяет `_ready`, `add_mouse_look`, `set_lockon_target`.
- `combat_stamina_and_status_hud.gd` — Определяет `_ready`, `_process`, `update_stamina`.
- `dash_trail_vfx.gd` — Определяет `_ready`, `reset`, `deactivate`.
- `directional_hurtbox_3d.gd` — Определяет `HitZone`, `_ready`, `apply_incoming_hit`.
- `elemental_weapon_status_system.gd` — Определяет `apply_buildup`, `get_anim_speed_multiplier`, `get_posture_taken_multiplier`.
- `floating_damage_number.gd` — Определяет `_ready`, `reset`, `deactivate`.
- `frost_projectile.gd` — Определяет `_ready`, `reset`, `deactivate`.
- `hitbox_3d.gd` — Определяет `_ready`, `activate_swing`, `deactivate_swing`.
- `hitstop_and_feint_director.gd` — Определяет `TelegraphPhase`, `_process`, `trigger_hitstop`.
- `hurtbox_3d.gd` — Определяет `_ready`, `reset`, `_on_area_entered`.
- `mikiri_and_jump_counter_system.gd` — Определяет `PerilousKind`, `open_perilous_window`, `_process`.
- `parry_timing_telemetry_overlay.gd` — Определяет `_ready`, `toggle_overlay`, `set_telemetry`.
- `projectile_deflect_controller.gd` — Определяет `_physics_process`, `spawn_projectile`, `_compute_accel`.
- `swept_blade_hitbox.gd` — Определяет `_ready`, `begin_swing`, `end_swing`.
- `target_lock_on_system.gd` — Определяет `register_target`, `unregister_target`, `clear_lock`.
- `vfx_pool_manager.gd` — Определяет `_ready`, `spawn_damage_number`, `spawn_dash_trail`.
- `weapon_clash_and_spark_director.gd` — Определяет `_ready`, `_exit_tree`, `set_trail_active`.

### src/game/common

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `csharp_interop_bridge.gd` — Определяет `_ready`, `is_dotnet_bridge_active`, `upsert_entity`.
- `material_kit.gd` — Определяет `flat`, `create_snow_terrain_material`, `create_foliage_material`.
- `node_pool.gd` — Определяет `setup`, `acquire`, `release`.
- `parametric_mesh_builder.gd` — Определяет `build_lathe_mesh`, `build_lofted_tube`, `build_blade_geometry`.
- `scene_transition_loader.gd` — Определяет `_ready`, `start_threaded_transition`, `_process`.

### src/game/enemy

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `enemy_controller.gd` — Определяет `_ready`, `setup`, `_physics_process`.
- `enemy_spawner.gd` — Определяет `spawn_wave`, `resolve_stats`.
- `enemy_state_machine.gd` — Определяет `State`, `transition_to`.
- `enemy_telegraph_visual.gd` — Определяет `_ready`, `show_telegraph`, `hide_telegraph`.
- `enemy_visual_builder.gd` — Определяет `build_enemy_rig`, `_build_archer_rig`, `_build_quadruped_wolf_rig`.
- `squad_director_node.gd` — Определяет `_ready`, `_physics_process`, `request_attack_slot`.

### src/game/loot

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `loot_pickup.gd` — Определяет `_ready`, `_process`, `get_display_name`.

### src/game/npc

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `npc_controller.gd` — Определяет `_ready`, `setup`, `_process`.

### src/game/player

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `cloak_cloth_mesh.gd` — Определяет `_ready`, `step_cloth`, `_init_cloth_grid`.
- `hero_visual_rig.gd` — Определяет `_ready`, `update_locomotion`, `play_attack_animation`.
- `parry_shield_controller.gd` — Определяет `_ready`, `_process`, `set_guarding`.
- `player_controller.gd` — Определяет `_ready`, `setup`, `_unhandled_input`.
- `player_state_machine.gd` — Определяет `State`, `transition_to`.
- `tps_camera_controller.gd` — Определяет `_ready`, `_process`, `get_camera`.

### src/game/quests

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `quest_codex_and_lore_entries.gd` — Определяет `CodexEntry`, `_init`, `_register_defaults`.
- `quest_compass_and_waypoint_hud.gd` — Определяет `_ready`, `register_stage_waypoint`, `_process`.
- `quest_reward_and_bounty_board_ui.gd` — Определяет `_ready`, `open_board`, `refresh_contracts`.
- `quest_save_migration_tester.gd` — Определяет `audit_all_registered_quests`.
- `quest_world_trigger_bridge.gd` — Определяет `TriggerAction`, `_ready`, `activate_interaction`.

### src/game/rigging

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `aaa_ik_constraint_baker.gd` — Определяет `validate_skeleton_hierarchy`, `compute_limb_pole_markers`.
- `aaa_skeleton_rig_modifier.gd` — Определяет `_process_modification_with_delta`, `decompose_swing_twist`, `_apply_twist_chain`.
- `cloth_and_scabbard_physics_rig.gd` — Определяет `register_bone_chain`, `add_capsule_collider`, `_process_modification_with_delta`.
- `facial_and_eyetrack_rig.gd` — Определяет `_ready`, `trigger_flinch_expression`, `_process_modification_with_delta`.
- `ik_footstep_audio_and_decal_rig.gd` — Определяет `_ready`, `_physics_process`, `_check_foot`.
- `ik_weapon_clash_recoil_bridge.gd` — Определяет `_ready`, `_on_clash_triggered`.
- `procedural_breathing_and_recoil_rig.gd` — Определяет `trigger_combat_recoil`, `_process_modification_with_delta`, `_apply_shoulder_heave`.
- `ragdoll_and_hit_reaction_rig.gd` — Определяет `_ready`, `apply_partial_hit_impulse`, `activate_full_ragdoll`.
- `rig_constraint_and_lod_manager.gd` — Определяет `_ready`, `set_two_handed_grip`, `set_combat_stance`.
- `weapon_sheath_and_hand_ik_rig.gd` — Определяет `_ready`, `set_weapon_drawn`, `_process`.

### src/game/visual

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `aurora_horizon_sky_rig.gd` — Определяет `_ready`, `_process`, `set_aurora_visibility`.
- `cinematic_camera_fx_director.gd` — Определяет `_ready`, `_process`, `step_fx`.
- `cinematic_lighting_rig.gd` — Определяет `register_hearth_light`, `apply_quality_budget`, `update_lighting_budget`.
- `combat_vfx_and_decals.gd` — Определяет `_ready`, `_process`, `spawn_parry_burst`.
- `foliage_wind_sway_rig.gd` — Определяет `_process`, `register_foliage_mesh`, `set_wind_state`.
- `gpu_compute_snow_driver.gd` — Определяет `_ready`, `_exit_tree`, `set_wind_velocity`.
- `lod_prop_controller.gd` — Определяет `_ready`, `set_lod_bias`, `update_from_camera`.
- `post_process_director.gd` — Определяет `_ready`, `_process`, `set_hypothermia_ratio`.
- `procedural_pbr_material_kit.gd` — Определяет `get_material`, `set_runic_weapon_charge`, `set_fjord_freeze_edge`.
- `snow_accumulation_surface_updater.gd` — Определяет `_ready`, `bind_snow_material`, `deposit_snow`.
- `snow_footprint_decal_pool.gd` — Определяет `_ready`, `_process`, `place_footprint`.
- `weather_lightning_and_aurora_fx.gd` — Определяет `_ready`, `_process`, `trigger_lightning_strike`.
- `weather_vfx_orchestrator.gd` — Определяет `_ready`, `_process`, `set_weather_targets`.

### src/game/world

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `biome_hazard_emitter.gd` — Определяет `_ready`, `_physics_process`, `_update_visual_phase`.
- `campfire_station.gd` — Определяет `_ready`, `_process`, `interact_from_player`.
- `chunk_streamer.gd` — Определяет `setup`, `_process`, `_refresh_chunk_window`.
- `interactable_chest.gd` — Определяет `_ready`, `interact_from_player`, `_animate_open`.
- `runic_shrine.gd` — Определяет `_ready`, `_process`, `interact_from_player`.
- `terrain_height_mesh_builder.gd` — Определяет `build_terrain_node`, `_emit_vertex`, `_zone_ground_color`.
- `village_layout_builder.gd` — Определяет `build_village`, `_create_lantern`, `_build_palisade_segments`.
- `winter_world_builder.gd` — Определяет `_ready`, `_process`, `collect_save_payload`.
- `zone_landmark_builder.gd` — Определяет `build_landmarks`, `_build_landmark_by_id`, `_build_obelisk_mesh`.

### src/game/world/env

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `ambient_audio_controller.gd` — Определяет `_ready`, `set_environment_state`, `_process`.
- `atmosphere_director.gd` — Определяет `setup`, `update_atmosphere`, `_build_aurora_ribbon`.
- `hitstop_manager.gd` — Определяет `_ready`, `_exit_tree`, `trigger`.
- `post_process_controller.gd` — Определяет `_ready`, `_process`, `_on_warmth_changed`.
- `snowfall_controller.gd` — Определяет `setup`, `_process`, `_build_snowflake_crystal_mesh`.

### src/game/world/props

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `biome_prop_generators.gd` — Определяет `build_snow_pine_tree`, `build_granite_rock_cluster`, `build_ruin_pillar_assembly`.
- `ice_cavern_prop_builder.gd` — Определяет `create_ice_material`, `create_crystal_cluster_node`, `build_crystal_cluster_mesh`.
- `mesh_merger_utils.gd` — Определяет `merge_primitives`, `merge_material_groups`, `build_tapered_prism`.
- `nordic_architecture_builder.gd` — Определяет `build_nordic_gate_arch`, `build_iron_brazier`.
- `nordic_longhouse_builder.gd` — Определяет `create_longhouse_node`, `build_longhouse_mesh`, `create_watchtower_node`.
- `prop_mesh_factory.gd` — Определяет `create_tree_mesh`, `create_rock_mesh`, `create_ruin_mesh`.

### src/services

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `audio_service.gd` — Определяет `_ready`, `play_3d`, `play_synth`.
- `dialogue_service.gd` — Определяет `_ready`, `set_flag`, `start_dialogue`.
- `event_bus.gd` — Определяет `_ready`.
- `log_service.gd` — Определяет `Level`, `_ready`, `debug`.
- `mod_sandbox_loader.gd` — Определяет `is_safe_relative_path`, `parse_and_validate_manifest`, `load_manifest_from_disk`.
- `native_cpp_bridge.gd` — Определяет `_ready`, `initialize_native_servers`, `is_native_active`.
- `quest_service.gd` — Определяет `_ready`, `_physics_process`, `start_quest`.
- `save_service.gd` — Определяет `set_base_dir_for_tests`, `save_slot`, `load_slot`.
- `settings_service.gd` — Определяет `QualityPreset`, `_ready`, `apply_quality_preset`.

### src/ui/debug

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `combat_telemetry_overlay.gd` — Определяет `_ready`, `_process`, `toggle_overlay`.
- `perf_overlay.gd` — Определяет `_ready`, `_unhandled_input`, `_process`.

### src/ui/hud

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `ability_bar_control.gd` — Определяет `_ready`, `_on_slots_updated`, `_draw`.
- `audio_visual_telemetry_hud.gd` — Определяет `_ready`, `set_overlay_visible`, `update_metrics`.
- `codex_bestiary_panel.gd` — Определяет `_ready`, `refresh_from_codex`, `_build_ui`.
- `crafting_panel_controller.gd` — Определяет `_ready`, `toggle_panel`, `_on_crafting_requested`.
- `dialogue_choice_hud.gd` — Определяет `_ready`, `_process`, `_on_dialogue_updated`.
- `dialogue_panel_controller.gd` — Определяет `_ready`, `_unhandled_input`, `_on_dialogue_started`.
- `equipment_panel_controller.gd` — Определяет `_ready`, `toggle_panel`, `_build_ui`.
- `hud_controller.gd` — Определяет `_ready`, `_process`, `_unhandled_input`.
- `minimap_radar_control.gd` — Определяет `_ready`, `_process`, `_draw`.
- `posture_and_lockon_hud.gd` — Определяет `_ready`, `update_player_posture`, `update_locked_target`.
- `quest_journal_panel.gd` — Определяет `_ready`, `toggle_journal`, `rebuild_list`.
- `quest_tracker_hud.gd` — Определяет `_ready`, `_process`, `refresh`.
- `quick_slot_bar_control.gd` — Определяет `_ready`, `update_snapshots`, `_draw`.
- `toast_notification_controller.gd` — Определяет `_ready`, `_process`, `enqueue`.
- `world_map_panel.gd` — Определяет `_ready`, `toggle_map`, `_build_ui`.

### src/ui/menus

GDScript: игровая логика и адаптеры Godot. Сопоставить с Horror.Logic и src/game.

- `main_menu_controller.gd` — Определяет `_ready`, `_on_play_pressed`, `_on_continue_pressed`.
- `pause_menu_controller.gd` — Определяет `_ready`, `_unhandled_input`, `_set_open`.
- `save_load_menu_controller.gd` — Определяет `_ready`, `open_menu`, `_refresh_slots`.
- `settings_menu_controller.gd` — Определяет `_ready`, `open_menu`, `_sync_from_service`.
- `visual_audio_settings_panel.gd` — Определяет `_ready`, `get_selected_quality_tier`, `apply_preset_index`.

### src_cs/Core/Quests

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `DialogueAndWorldStateCSharp.cs` — Pure C# Dialogue & World-Flag State Machine coupled directly to QuestDagEngineCSharp.
- `QuestDagEngineCSharp.cs` — Pure C# DAG Quest Engine with Kahn topological cycle validation, event-driven objective advancement, and branch choice locking.
- `RadiantBountyAndFactionCSharp.cs` — C# Faction Standing Matrix (with rival reputation ripple effects) and deterministic seeded radiant contract generator.

### src_cs/Framework

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `NativeCppInterop.cs` — Мост межъязыкового взаимодействия C# (.NET 8) -> C++20 GDExtension (DrojNative*). Позволяет C#-системам вызывать нативные C++20 серверы мира, ИИ и телеметрии.

### src_cs/Framework/AI

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `BehaviorTreeRunner.cs` — Godot-узел запуска дерева поведения (BehaviorTreeRunner) с настраиваемой частотой тика и пресетами ИИ.
- `Blackboard.cs` — Типизированная доска контекста (Blackboard) для обмена данными между узлами дерева поведения с поддержкой унаследованных областей видимости (parent scope).
- `BtNode.cs` — Базовый узел дерева поведения (Behavior Tree) с жизненным циклом Enter / Tick / Exit / Abort.
- `BtStatus.cs` — Состояние выполнения узла дерева поведения (Behavior Tree).

### src_cs/Framework/Animation

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `AnimationBlendGraphCSharp.cs` — Граф смешивания скелетных поз (Pose Blending Graph) на структурах без аллокаций: линейное смешивание Blend1D, масочное наложение верхней части тела и аддитивные слои отдачи.
- `CcdIkSolver.cs` — Решатель обратной кинематики CCD (Cyclic Coordinate Descent) с угловыми ограничениями суставов для механических манипуляторов, позвоночника и щупалец.
- `FabrikChainSolver.cs` — Многосуставный решатель обратной кинематики FABRIK (Forward And Backward Reaching IK) для хвостов, плащей, цепей и шарнирных конечностей без аллокаций в куче (Span).
- `MotionWarpingController.cs` — Система Motion Warping: плавно корректирует траекторию выпада/рывка персонажа во время окна анимации, чтобы атака точно достигала цели без телепортации.
- `ProceduralPoseNoiseCSharp.cs` — Детерминированный 1D/3D генератор гладкого шума (Cubic Hermite / Gradient Noise) для микро-движений дыхания, дрожи от мороза, естественного покачивания в стойке и органического дрейфа ручной камеры без цикличной синусоидальной искусственности.
- `RagdollImpulseSystem.cs` — Контроллер активного рэгдолла и процедурной реакции на попадания (Physical Hit-Reaction): затухающие угловые импульсы костей с пружинным возвратом в исходную позу.
- `SecondaryMotionJiggleChain.cs` — Цепочка вторичной динамики (Secondary Motion / Jiggle Chain) для хвостов, кистей оружия, плащевых лент и цепей босса с аэродинамическим сопротивлением и угловым ограничением.
- `SplinePathEvaluator.cs` — Высокоточный оценщик 3D-сплайнов (Catmull-Rom и Cubic Hermite) с таблицей дуговых длин (LUT) для равномерного движения кинематографических камер, траекторий полёта босса и снарядов.
- `SpringDamperSolver.cs` — Решатель пружинно-демпферной динамики 2-го порядка (Second-Order Dynamics) для плавной инерции головы, оружия, плеч и камеры без линейного затухания.
- `TwoBoneIkSolver.cs` — Аналитический решатель двухкостной обратной кинематики (Two-Bone IK) по теореме косинусов с выравниванием плоскости сгиба через Pole-вектор и мягким ограничением выпрямления (soft-extension).
- `VerletClothSimulator.cs` — Физический симулятор ткани (плащи, знамёна, шарфы) на базе интегрирования Верле (Verlet) с ограничениями растяжения, сферическими коллайдерами тела и порывами ветра.

### src_cs/Framework/Core

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `DeterministicXorShift64.cs` — Детерминированный высокоскоростной генератор псевдослучайных чисел (Xorshift64*) для воспроизводимой симуляции боя, генерации подземелий и AI.
- `ServiceContainer.cs` — Потокобезопасный IoC-контейнер (Dependency Injection) с поддержкой Singleton и Scoped-времени жизни без рефлексии на горячем пути.
- `TypedEventBus.cs` — Строго типизированная шина событий с поддержкой struct-сообщений без аллокаций на упаковку (boxing).

### src_cs/Framework/StateCharts

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `StateChart.cs` — Иерархическая машина состояний (StateChart) с поддержкой составных, параллельных состояний и условных переходов (guarded transitions) по событиям StringName.

### src_cs/Game/CombatAnim

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `BossChoreographyAndFinisherCSharp.cs` — C# Boss multi-phase AI director with input-reading punish windows, stamina budgeting, and synchronized attacker-victim execution/riposte choreography.
- `CombatAnimationTreeDriverCSharp.cs` — Drives Godot 4 AnimationTree for combat: StateMachine travel, BlendSpace2D directional lock-on strafe, OneShot parry/hit-reaction layers, and root-motion velocity extraction.
- `CombatCameraAndHitstopRigCSharp.cs` — C# Combat Camera Trauma, Hitstop Time-Dilation, Wall-Clip SpringArm, and Finisher Orbit Rig for AAA tactile combat impact.
- `ComboGraphAndInputBufferCSharp.cs` — Directed Acyclic Graph (DAG) combo tree with 180ms input buffering and explicit animation cancel windows for dodge/deflect/combo chaining.
- `ElementalStatusAndPoiseCSharp.cs` — C# Elemental Status & Poise Threshold system for combat entities: - Frostbite: slows animation playback & increases posture damage taken - CinderBurn: continuous thermal DoT & armor weakening - StormShock: triggers immediate micro-stagger & posture burst.
- `HitstopAndTimeDilationCSharp.cs` — Asymmetric Hitstop / Hitlag controller: freezes animation speed on impact and applies brief parry time-dilation ramp for tactile combat weight.
- `PostureDeflectAndPoiseCSharp.cs` — Sekiro/Souls-inspired Posture, Poise, Hyper-Armor, and Deflect engine. Repeated guard-mashing narrows the deflect window; perfect deflects never break posture.
- `ProceduralCombatIkRigCSharp.cs` — Procedural combat IK & spring-damper flinch rig: Analytic Two-Bone IK with pole target, weapon recoil spring, and SkeletonModifier3D integration.
- `ProjectileBallisticsAndDeflectCSharp.cs` — C# RK4 aerodynamic projectile manager with swept PhysicsDirectSpaceState3D raycasts, blade-deflection reflection along camera aim, grazing ricochet, and bone-pinning.
- `RootMotionDodgeAndStaminaCSharp.cs` — C# Root-Motion Dodge & Roll controller with i-frame curve, ledge-fall protection, stamina exhaustion recovery delay, and timed elemental weapon resin buffs.
- `SweptWeaponHitboxCSharp.cs` — Anti-tunneling swept melee hitbox using sub-stepped physics raycasts between previous and current frame blade base/tip sockets, with per-swing hit deduplication.
- `TargetLockOnControllerCSharp.cs` — 3D Souls-like target lock-on controller: cone + distance + LOS scoring, lateral left/right target switching, and smooth camera/character yaw alignment.

### src_cs/Game/Interop

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `DrojBridgeNode.cs` — Мост межъязыкового взаимодействия (Cross-Language Scripting) между GDScript и C# (.NET 8). Позволяет GDScript-сценам вызывать высокопроизводительные C#-движки (SpatialGrid, CombatDamageEngine, DungeonGenerator).

### src_cs/Game/Modeling

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `CreatureSkeletonMeshGenerator.cs` — Процедурный генератор скелетных мешей существ и панцирной брони босса на C# с заполнением массивов BoneIndex / BoneWeight (4 кости на вершину) для Godot ArrayMesh.
- `FoliageAndSnowDriftsCSharp.cs` — C#-генератор заснеженной растительности и скульптурных снежных сугробов с запеканием весов ветровой раскачки в UV.y для вершинных шейдеров.
- `IcosphereSculptor.cs` — Скульптор органических валунов, айсбергов и ледяных глыб на базе подразделённой икосферы с детерминированным 3D-шумом и запеканием Ambient Occlusion в цвета вершин.
- `NordicArmorForgeCSharp.cs` — Параметрическая кузница доспехов и шлемов северян на C#: чешуйчатые кирасы, рогатые шлемы ярлов, наплечники с рёбрами жёсткости и рунические поножи.
- `NordicPropForgeCSharp.cs` — Параметрическая кузница скандинавских архитектурных и боевых пропов на C#: выпуклые щиты с умбоном, рунические обелиски, подвесные фонари и резные коньки крыш.
- `ProceduralSurfaceBuilder.cs` — Параметрический 3D-генератор высокодетализированных мешей на SurfaceTool: токарные тела вращения (Lathe), протяжённые сплайн-трубки (Loft), скульптурные икосферы и клинки.
- `WeaponForgeBuilderCSharp.cs` — Параметрическая кузница 3D-оружия на C#: двуручные секиры, боевые молоты и рекурсивные луки.

### src_cs/Game/Rigging

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `AaaHumanoidRigProfileCSharp.cs` — AAA Humanoid Rig Profile defining canonical bone chains, 3-joint twist dispersion specs, anatomical ROM clamps, pole vector offsets, and distance-based Rig LOD tiers.
- `AaaRigAnimationSyncCSharp.cs` — C# AnimationTree & AAA SkeletonModifier3D synchronization bridge: - Tracks stance-phase gait weights (left/right foot plant) from locomotion velocity - Drives two-hand offhand grip IK influence smoothly during weapon combos - Feeds hit-impact recoil impulses into chest/spine modifiers.
- `FingerCurlAndWeaponSocketRigCSharp.cs` — C# SkeletonModifier3D for procedural finger curl presets (proximal/intermediate/distal) and shield-arm defensive brace IK offset.
- `HumanoidRetargetAndPoseSnapshotCSharp.cs` — Runtime pose snapshot & ragdoll-to-animation recovery blender for AAA hit reactions and seamless death/knockdown transitions.
- `SecondaryMotionSpringRigCSharp.cs` — Secondary motion Verlet spring-bone simulator for AAA cloaks, hair, armor tassets, and weapon scabbards with capsule body collision pushout.
- `SwingTwistAndFootLockRigCSharp.cs` — Real-time AAA SkeletonModifier3D rig solver in C#: - Gimbal-lock-free Swing-Twist decomposition & 3-joint forearm/shin twist dispersion - Stance-phase foot locking + pelvis drop + clamped ankle surface-normal tilt - 5-bone Spine/Neck/Head LookAt aim-offset distribution with slew rate limiting.

### src_cs/Game/Systems

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `CombatDamageEngine.cs` — Детерминированный боевой конвейер расчёта урона на readonly-структурах без аллокаций в куче.
- `DungeonGeneratorCSharp.cs` — Процедурный C#-генератор секторов/подземелий: разбиение комнат, минимальное остовное дерево (Prim MST) и прокладка L-образных коридоров на плоской сетке байтов.
- `NativeObjectPool.cs` — Высокопроизводительный zero-GC пул объектов на базе стека O(1) с предзаполнением и телеметрией.
- `NativeSpatialGrid.cs` — Кэш-дружественная пространственная хеш-сетка 2D XZ на структурах и ArrayPool для запросов ближайших врагов/объектов без GC-аллокаций.
- `SaveSystemCSharp.cs` — Атомарная система сохранений на System.Text.Json с проверкой целостности SHA-256.

### src_cs/Game/VisualAudio

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `AcousticOcclusionBridgeCSharp.cs` — Performs 3D physics raycast probing around the listener to estimate indoor enclosure, Sabine RT60 reverberation, and direct source-to-listener wall occlusion.
- `AdaptiveMusicSynthCSharp.cs` — Real-time procedural Nordic modal music synthesizer backed by AudioStreamGenerator. Generates a D-Dorian / A-Aeolian drone, bowed tagelharpa motif, war drums, and ice chimes.
- `AtmosphereAndSkyDirectorCSharp.cs` — Drives WorldEnvironment, DirectionalLight3D, Aurora Sky Shader, and FogVolume density from physical Nordic time-of-day, blizzard intensity, and ambient temperature.
- `BinauralSpatialAudioCSharp.cs` — Computes Woodworth spherical-head ITD (Interaural Time Difference), ILD, and head-shadow lowpass parameters for 3D spatialized sound sources.
- `CinematicCameraFxCSharp.cs` — Controls Camera3D 6-DOF trauma shake, underdamped spring FOV punch on parry/dash, and smooth Depth-of-Field focal tracking.
- `ComputeShaderBridgeCSharp.cs` — Manages local RenderingDevice compute pipelines for blizzard particles and snow footprint heightmaps. Falls back cleanly to CPU buffers when running under Compatibility/OpenGL or headless mode.
- `DynamicAudioBusDirectorCSharp.cs` — Builds and modulates the Godot AudioServer bus hierarchy (Master, SFX, Ambience, Music, CavernReverb) with real-time cavern reverb, blizzard low-pass occlusion, and combat ducking.
- `LightingRigAndShadowBudgetCSharp.cs` — Enforces a strict GPU light & shadow budget (<= 12 active OmniLight3D, <= 4 shadow-casting) with smooth distance fade and zero per-frame allocations.
- `ProceduralFoleyBankCSharp.cs` — Real-time procedural PCM audio synthesizer backed by AudioStreamGenerator. Generates snow footsteps, metallic parry clangs, Karplus-Strong bow twangs, and UI chimes with pre-allocated voice pools and zero per-frame heap allocations.
- `ProceduralMaterialLibraryCSharp.cs` — Central factory and cache for Nordic PBR and ShaderMaterial presets (sparkle snow, glacial refractive ice, freezing fjord water, hearth fire, and runic steel).
- `ScreenSpaceFrostOverlayCSharp.cs` — Full-screen CanvasLayer controller for frost_hit_postprocess.gdshader, driving hypothermia border crystals, damage chromatic aberration, and parry shockwave pulses.
- `SpatialAmbienceEmitterCSharp.cs` — Manages spatialized 3D ambient emitters (hearths, waterfalls, howling ridge vents) with distance-based voice culling so distant emitters stay silent and zero-cost.
- `VfxDecalAndShockwavePoolCSharp.cs` — Pre-allocated object pool for 3D shockwave rings and frostburst impact crystals. Uses custom procedural ArrayMesh geometry (zero primitive meshes).
- `WeaponTrailRibbonMeshCSharp.cs` — Builds a smooth Catmull-Rom spline weapon slash ribbon mesh in real time with zero primitive meshes and pre-allocated control point ring buffers.
- `WeatherLightningAudioBridgeCSharp.cs` — Schedules arctic storm lightning flashes and computes realistic cold-air thunder delays (324 m/s at -12C), triggering rumble callbacks on arrival.

### tests/integration

Проверки исходного проекта. Использовать как основу регрессионных тестов.

- `test_world_smoke.gd` — Определяет `test_winter_world_loads_and_frees_cleanly`.

### tests/smoke

Проверки исходного проекта. Использовать как основу регрессионных тестов.

- `test_performance_regression.gd` — Определяет `test_deterministic_combat_and_thermal_step_within_cpu_budget`, `test_mod_sandbox_blocks_path_traversal_and_tres_execution`.

### tests/unit

Проверки исходного проекта. Использовать как основу регрессионных тестов.

- `test_aaa_character_rig.gd` — Определяет `run_all`.
- `test_advanced_combat_and_anim.gd` — Определяет `test_posture_deflect_core_mash_penalty_and_guard_break`, `test_combo_dag_core_buffering_and_cancel_window`, `test_combat_ik_math_core_two_bone_and_fabrik`.
- `test_animation_library_builder.gd` — Определяет `test_procedural_animation_library_has_all_combat_clips`, `test_skeleton_ik_rig_builder_creates_humanoid_bones`.
- `test_av_binaural_and_weather_fx.gd` — Определяет `test_binaural_spatial_panner_itd_ild_and_shadow`, `test_weather_lightning_and_aurora_fx`, `test_voice_and_howl_formant_synth`.
- `test_av_polish_and_materials.gd` — Определяет `test_procedural_pbr_material_kit_caches_all_surfaces`, `test_cinematic_lighting_rig_enforces_light_and_shadow_budget`, `test_ambient_wind_and_hearth_synth_offline_pcm`.
- `test_boss_phase_and_codex.gd` — Определяет `test_boss_phase_transitions_and_volley_fan`, `test_exploration_codex_tracking_and_serialization`.
- `test_camera_and_snow_accumulation.gd` — Определяет `test_cinematic_camera_fx_director_trauma_and_fov`, `test_snow_accumulation_surface_updater_carving_and_deposit`, `test_combat_impact_audio_router_dispatches_all_events`.
- `test_camera_cinematic_and_visor.gd` — Определяет `test_visor_animator_transitions_moods_and_hit_flash`, `test_camera_cinematic_rig_switches_modes_and_zooms`, `test_enemy_visual_builder_builds_wolf_archer_and_boss_rigs`.
- `test_combat_and_statuses.gd` — Определяет `test_damage_calculator_combo_and_crit`, `test_status_effects_tick_and_expire`.
- `test_content_registry_and_day_night.gd` — Определяет `test_registry_rejects_duplicate_ids_and_broken_loot_refs`, `test_day_night_wraps_and_computes_night_cold`.
- `test_crafting_and_abilities.gd` — Определяет `test_crafting_checks_campfire_and_consumes_ingredients`, `test_ability_cooldown_stamina_and_frost_shield`.
- `test_dialogue_and_combat_status.gd` — Определяет `run_all`.
- `test_dialogue_model.gd` — Определяет `test_dialogue_branching_and_requirement_gating`.
- `test_enemy_ai_models.gd` — Определяет `test_perception_detects_moving_target_and_decays`, `test_tactics_windup_fires_once`.
- `test_enemy_spawner_and_archetypes.gd` — Определяет `test_enemy_spawner_resolves_all_five_archetypes`.
- `test_fuel_and_biome_hazard_models.gd` — Определяет `test_campfire_fuel_burn_and_stoke`, `test_biome_hazard_phases_and_exposure`, `test_stash_and_loadout_serializer_roundtrip`.
- `test_full_synergy_review.gd` — Определяет `run_all`.
- `test_hitbox_and_combo.gd` — Определяет `test_melee_cone_and_aoe_geometry`, `test_combo_chain_rhythm_and_reset`, `test_equipment_loadout_modifiers`.
- `test_ice_cavern_and_longhouse.gd` — Определяет `test_longhouse_mesh_has_dual_surfaces_and_valid_aabb`, `test_watchtower_node_contains_beacon_and_collision`, `test_ice_cavern_crystal_cluster_and_arch_geometry`.
- `test_ik_and_spring_dynamics.gd` — Определяет `test_two_bone_ik_reaches_target_and_respects_lengths`, `test_fabrik_chain_converges_and_preserves_bone_lengths`, `test_spring_dynamics_converges_to_target`.
- `test_mesh_merger_and_props.gd` — Определяет `test_biome_prop_generators_produce_valid_array_meshes`.
- `test_motion_warping_and_pose_blend.gd` — Определяет `test_two_bone_ik_keeps_bone_lengths_accurate`, `test_fabrik_chain_reaches_within_tolerance`, `test_clamped_look_at_respects_max_yaw_and_pitch`.
- `test_native_cpp_bridge.gd` — Определяет `test_bridge_initializes_and_provides_thermal_fallback`, `test_bridge_evaluates_tactics_and_flow_direction`.
- `test_parametric_mesh_and_cloth.gd` — Определяет `test_parametric_mesh_builder_produces_valid_surfaces`, `test_nordic_architecture_and_cloth_nodes`.
- `test_parry_stagger_and_squad.gd` — Определяет `test_perfect_parry_block_and_guard_break`, `test_squad_coordinator_tokens_and_flank_slots`.
- `test_pool_metrics_and_combat_components.gd` — Определяет `test_pool_metrics_hit_rate_and_peak`, `test_hurtbox_attack_id_deduplication`.
- `test_procedural_gait_and_trails.gd` — Определяет `test_biped_and_quadruped_gait_cycles`, `test_weapon_trail_catmull_rom_and_expiration`.
- `test_quest_chain_and_stat_comparison.gd` — Определяет `test_quest_chain_unlocking_and_rewards`, `test_stat_comparison_weapon_and_armor`.
- `test_quest_system.gd` — Определяет `run_all`.
- `test_quick_slots_and_landmarks.gd` — Определяет `test_quick_slot_consumes_item_and_restores_hp_and_warmth`, `test_zone_landmarks_build_all_six_composite_structures`.
- `test_save_and_mod_security.gd` — Определяет `test_save_service_zlib_roundtrip_and_plain_compat`.
- `test_save_migration_v2.gd` — Определяет `test_v1_migrates_to_v2_and_rejects_v3`.
- `test_secondary_motion_and_hitstop.gd` — Определяет `test_combat_hitstop_and_recoil_triggers_slowdown_and_recovers`, `test_combat_parry_deflect_applies_shield_and_weapon_impulse`.
- `test_shrine_ballistics_and_atmosphere.gd` — Определяет `test_shrine_blessing_activation_and_cooldown`, `test_projectile_ballistics_and_enemy_telegraph`, `test_atmosphere_lighting_and_inventory_sort`.
- `test_spatial_grid_and_telemetry.gd` — Определяет `test_spatial_hash_grid_upsert_query_and_remove`, `test_combat_telemetry_rolling_dps_and_crit_rate`.
- `test_survival_inventory_quests.gd` — Определяет `test_temperature_cools_in_winter_and_warms_near_fire`, `test_inventory_stacking_and_consumable_usage`, `test_quest_tracker_completes_objective`.
- `test_visual_audio_systems.gd` — Определяет `test_atmosphere_math_core_day_night_aurora_and_kelvin`, `test_audio_mix_core_stems_and_occlusion`, `test_lod_prop_controller_hysteresis`.
- `test_weather_front_model.gd` — Определяет `test_weather_front_determinism_and_ranges`.
- `test_world_and_poisson.gd` — Определяет `test_poisson_respects_min_distance_and_determinism`.

### tools

Инструменты разработки и проверки ресурсов.

- `audit_resources.gd` — Определяет `_init`, `_scan_dir`.


---

## ТЕХНИЧЕСКАЯ_ФИЛОСОФИЯ.md

# Техническая философия

Принципы разработки Horror на Godot 4.8 + C# (.NET 10). Документ поможет не запутаться в архитектуре и сохранять проект масштабируемым.

## 1. Разделение «мозгов» и «картинки»

Вся логика (состояния героя, тексты диалогов, правила срыва, сохранения) живет в чистом C# в сборке `Horror.Logic`. Эта сборка **не ссылается на Godot**, поэтому её решения легко тестировать без сцены.

`Horror.Godot` (узлы, сцены, компоненты) — это тонкие оболочки: они подают входы в логику и превращают её выходы в вызовы движка.

**Правила:**
* `Horror.Logic` не ссылается на Godot (см. `AGENTS.md`, правило 1).
* Системы говорят через репозитории, шину событий и выходы — никогда не лезут во внутренности другого узла (правило 2).
* Добавление системы не требует редактирования существующих систем (правило 3).

## 2. Компьютер как часть геймплея

Игра не создаёт настоящую ОС, а создаёт убедительную иллюзию (кастомный интерфейс в стиле Windows 10, но с уникальным названием, чтобы не нарушать авторские права).

* Окна, папки и файлы — модульные сцены Godot.
* Данные подгружаются из простых файлов (JSON или C# классы).
* Добавить новую «программу» или «файл» — столь же просто, как добавить новый текстовый документ.

## 3. Анимации

Сложные риги с нуля не делаются. Используются:
* Mixamo для базовых движений,
* покупные анимационные паки,
* простые Blend Shapes для мимики.

Атмосфера удерживается звуком, паузами и работой камеры, а не дорогой анимацией.

## 4. Связь с архитектурой проекта

* Подробное описание слоёв, загрузки и точек расширения — [`docs/ARCHITECTURE.md`](ARCHITECTURE.md).
* Рецепты добавления систем — [`docs/ADD_A_SYSTEM.md`](ADD_A_SYSTEM.md).
* Правила вклада — [`AGENTS.md`](../AGENTS.md).


---



---

## ТЕХНИЧЕСКАЯ_ФИЛОСОФИЯ.md

# Техническая философия

Принципы разработки Horror на Godot 4.8 + C# (.NET 10). Документ поможет не запутаться в архитектуре и сохранять проект масштабируемым.

## 1. Разделение «мозгов» и «картинки»

Вся логика (состояния героя, тексты диалогов, правила срыва, сохранения) живет в чистом C# в сборке `Horror.Logic`. Эта сборка **не ссылается на Godot**, поэтому её решения легко тестировать без сцены.

`Horror.Godot` (узлы, сцены, компоненты) — это тонкие оболочки: они подают входы в логику и превращают её выходы в вызовы движка.

**Правила:**
* `Horror.Logic` не ссылается на Godot (см. `AGENTS.md`, правило 1).
* Системы говорят через репозитории, шину событий и выходы — никогда не лезут во внутренности другого узла (правило 2).
* Добавление системы не требует редактирования существующих систем (правило 3).

## 2. Компьютер как часть геймплея

Игра не создаёт настоящую ОС, а создаёт убедительную иллюзию (кастомный интерфейс в стиле Windows 10, но с уникальным названием, чтобы не нарушать авторские права).

* Окна, папки и файлы — модульные сцены Godot.
* Данные подгружаются из простых файлов (JSON или C# классы).
* Добавить новую «программу» или «файл» — столь же просто, как добавить новый текстовый документ.

## 3. Анимации

Сложные риги с нуля не делаются. Используются:
* Mixamo для базовых движений,
* покупные анимационные паки,
* простые Blend Shapes для мимики.

Атмосфера удерживается звуком, паузами и работой камеры, а не дорогой анимацией.

## 4. Связь с архитектурой проекта

* Подробное описание слоёв, загрузки и точек расширения — [`docs/ARCHITECTURE.md`](ARCHITECTURE.md).
* Рецепты добавления систем — [`docs/ADD_A_SYSTEM.md`](ADD_A_SYSTEM.md).
* Правила вклада — [`AGENTS.md`](../AGENTS.md).


---

