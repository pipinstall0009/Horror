# Прямые зависимости сцен на d199028 с локальными изменениями

Сцена | Скрипты и дочерние сцены
---|---
src/app/App.tscn | src/app/App.cs, src/game/Game.tscn
src/framework/Bootstrap.tscn | src/framework/Bootstrap.cs, src/framework/components/GameComponentManager.cs
src/game/enemy/Enemy.tscn | src/game/enemy/Enemy.cs, src/game/combat/Hitbox.cs
src/game/Game.tscn | src/game/Game.cs, src/game/World.tscn, src/ui/MainMenu.cs, src/ui/Hud.cs, src/ui/PauseMenu.cs, src/ui/GameOverMenu.cs, src/ui/OptionsMenu.cs
src/game/interaction/PickupItem.tscn | src/game/interaction/PickupItem.cs
src/game/interaction/SimpleInteractable.tscn | src/game/interaction/SimpleInteractable.cs
src/game/level/Level01Props.tscn | src/game/interaction/PickupItem.tscn, src/game/interaction/SimpleInteractable.tscn
src/game/level/Level_01.tscn | src/game/level/Level01Props.tscn
src/game/player/Player.tscn | src/game/Player.cs
src/game/World.tscn | src/game/World.cs, src/game/enemy/Enemy.tscn
src/Main.tscn | src/Main.cs
src/ui/MainMenu.tscn | src/ui/MainMenu.cs
