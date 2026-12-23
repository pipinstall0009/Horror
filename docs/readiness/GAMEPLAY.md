# Игровой процесс

[К реестру](README.md)

| Система | Статус | Реализация | Осталось проверить или расширить |
| --- | --- | --- | --- |
| Игрок | PARTIAL | [PlayerLogic](../../Horror.Logic/Player/PlayerLogic.cs) управляет состояниями движения; [компоненты](../../src/game/player/components/) передают ввод, поворот и эффекты камеры | [PlayerLogicTest](../../test/src/PlayerLogicTest.cs) покрывает логику. Нужна проверка управления на новых маршрутах |
| Взаимодействие | PARTIAL | [InteractionComponent](../../src/game/interaction/InteractionComponent.cs), двери, предметы и сюжетные действия | Проверить доступность и подсказки при новых объектах и переназначении клавиш |
| Мир | PARTIAL | [World](../../src/game/World.cs) и [LevelCatalog](../../src/game/level/LevelCatalog.cs) загружают зарегистрированные сцены | Переходы полуоткрытого района и потоковая загрузка ещё требуют проекта и проверки |
| Бой | PARTIAL | [CombatRules](../../Horror.Logic/Combat/CombatRules.cs), [HitscanResolver](../../src/game/combat/HitscanResolver.cs), зоны попаданий и защита | Есть [тесты боя](../../test/src/CombatIntegrationTest.cs). Утвердить роль боя в основной истории и проверить игровые сцены |
| Оружие | PARTIAL | [Каталог и компонент](../../src/game/weapons/) поддерживают определения оружия и ближнего боя | Проверить контент и баланс в целевых сценах |
| Враги | PARTIAL | [EnemyLogic](../../Horror.Logic/Enemies/EnemyLogic.cs) содержит состояния поведения, [SpawnDirector](../../src/game/enemy/SpawnDirector.cs) управляет появлением | [EnemyLogicTest](../../test/src/EnemyLogicTest.cs) проверяет логику; игровые сценарии новых врагов открыты |
| Инвентарь | PARTIAL | [InventoryRepo](../../Horror.Logic/Items/InventoryRepo.cs), [каталоги предметов](../../src/game/items/) и подбор | [InventoryRepoTest](../../test/src/InventoryRepoTest.cs); проверить новые предметы и сохранение в целевых сценах |
| Цели | PARTIAL | [ObjectiveRepo](../../Horror.Logic/Objectives/ObjectiveRepo.cs) и [каталог](../../src/game/objectives/) хранят состояние задач | [ObjectiveRepoTest](../../test/src/ObjectiveRepoTest.cs); расширить содержание глав |
