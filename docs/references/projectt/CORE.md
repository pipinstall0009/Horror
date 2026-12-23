# Projectt · CORE

[К карте интеграции](README.md)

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

