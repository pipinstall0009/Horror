[К указателю](../OTHER.md)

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

