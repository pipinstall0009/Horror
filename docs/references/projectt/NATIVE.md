# Projectt · NATIVE

[К карте интеграции](README.md)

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

