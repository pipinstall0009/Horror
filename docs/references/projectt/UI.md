# Projectt · UI

[К карте интеграции](README.md)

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

