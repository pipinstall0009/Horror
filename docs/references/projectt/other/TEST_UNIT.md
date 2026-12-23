[К указателю](../OTHER.md)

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

