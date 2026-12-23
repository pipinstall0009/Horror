# Projectt · TOOLS

[К карте интеграции](README.md)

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

