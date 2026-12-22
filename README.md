# Horror

Хоррор-триллер от первого лица для ПК на Godot 4.8 .NET и C# 14 / .NET 10. История начинается в родном доме героя. Поступки и разговоры меняют доступные сцены, знания персонажей и последующие реакции.

## Запуск

Установите .NET 10 SDK и Godot 4.8 .NET. Из корня репозитория выполните

```powershell
dotnet build -warnaserror
godot --editor --path .
```

Для входа в новую игру сразу из командной строки

```powershell
godot --path . -- --autostart
```

## Что есть в проекте

| Область | Где смотреть |
| --- | --- |
| Правила игры, состояние, события и сохранения без Godot | [Horror.Logic](Horror.Logic/) |
| Запуск, модули, сервисы и менеджеры | [Архитектура](docs/ARCHITECTURE.md) |
| Игрок, мир, взаимодействия и сцены | [Игровые системы](src/game/) |
| Меню, настройки и HUD | [Интерфейс](src/ui/) |
| Дом, двор и визит к другу, реплики и последствия | [Нарративная система](docs/NARRATIVE_SYSTEM.md) |
| План дома и работа с Blender | [Родной дом](art/home/README.md) |
| Замысел, персонажи, сцены и открытые вопросы | [Лор](docs/lore/README.md) |
| Подключение новой системы | [Рецепты расширения](docs/ADD_A_SYSTEM.md) |
| Инструменты и локальные библиотеки | [Сторонние инструменты](docs/THIRD_PARTY_TOOLS.md) |
| Изменения | [Журнал изменений](docs/CHANGELOG.md) |

Игровой каталог содержит родной дом и дом друга. Новая игра начинается в родном доме. Маршрут и последствия описаны в нарративной документации.

## Проверка

```powershell
dotnet build -warnaserror
dotnet build -c Release -warnaserror
dotnet test test/narrative
godot --headless --import
godot --headless --run-tests --quit-on-finish
godot --headless --fixed-fps 60 --quit-after 950 -- --autostart --smoke-session
```

Смоук должен вывести `SMOKE PASS`. Для ручной проверки запускайте игру с окном. В Debug клавиша F12 открывает консоль, F1 показывает состояние движка. Команды сюжетной диагностики перечислены в [документации сюжета](docs/NARRATIVE_SYSTEM.md).
