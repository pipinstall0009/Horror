# Карта интеграции projectt → Horror

## Текущее состояние игровой копии

Дом и двор, переход к другу и обратно подключены к каталогу уровней. Диалоги, память персонажей и журнал используют собственный модуль `Horror.Logic/Narrative`. Игровые модели и HUD подключены через адаптеры Godot.

Город и школа находятся в [макете Blender](../art/town/README.md). Каталог уровней содержит родной дом и дом друга. Процедурная генерация города и потоковая загрузка кварталов остаются проектными решениями из [референса генерации](PROCEDURAL_LOCATION_REFERENCE.md).

Каталог ниже описывает исходные файлы projectt. Для проверки отдельных перенесённых механик используйте игровой код и тесты Horror.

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
