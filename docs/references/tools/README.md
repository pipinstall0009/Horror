# Сторонние инструменты

## Подключено к проекту

В Horror.csproj добавлены Chickensoft.Serialization 2.2.0, Chickensoft.Log 2.0.0,
GDTask 3.3.0, ZLinq 1.6.1 и R3 1.3.1. Chickensoft.GodotTestDriver 3.1.93
добавлен в Debug-тесты. GoDotTest 1.6.1 уже использовался.
Системы игры на новые API пока не переведены.

## Локальные исходники

В _references/tooling/nuget лежат восемь пакетов NuGet, включая AutoInject 2.14.25.
AutoInject требует GodotNodeInterfaces. Загрузить эту зависимость не удалось,
поэтому AutoInject пока не подключён к сборке.

В _references/tooling/sources лежат архивы GodotInk, Yarn Spinner Godot,
Audio Service, Blendkit и Godot Shaders Library. Архивы проверены на целостность,
источники и SHA-256 записаны в _references/tooling/sources.json.
Плагины не активированы. Для диалогов следует выбрать один движок.
Audio Service пересекается с существующим звуковым менеджером.

Poly Haven и ambientCG уже доступны в _references/home-assets, а материалы
Poly Haven также в _references/pbr-library.

Mixamo требует входа в Adobe и выбора персонажа и анимаций. Файлы не скачаны.
BlenderKit требует отдельной установки дополнения в Blender и выбора ассетов.
Лицензию каждого ассета BlenderKit следует проверять отдельно.

Каталог _references игнорируется Git и остаётся локальным.

## Blender MCP

MCP for Blender установлен в пользовательский Blender 5.2. Сервер слушает
127.0.0.1:9876. Телеметрия и удалённые подключения выключены.

Для локальных материалов через execute_blender_code загрузите
art/tools/horror_blender_library.py через importlib и вызовите
load_material("old_wood_floor"). Проверено в Blender через MCP.

Poly Haven включён. Для Sketchfab и Poly Pizza нужны персональные API-ключи
в настройках дополнения. Сетевой запрос Poly Haven при проверке завершился
по тайм-ауту. Локальные материалы доступны без сети.

Sketchfab и Poly Pizza настроены в активном дополнении Blender MCP.
Поиск в обоих каталогах проверен. Ключи хранятся в настройках Blender.
