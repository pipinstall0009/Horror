[К указателю](../OTHER.md)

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

