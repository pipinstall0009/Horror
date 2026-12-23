# Projectt · GAME

[К карте интеграции](README.md)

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

