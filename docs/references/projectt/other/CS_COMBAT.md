[К указателю](../OTHER.md)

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

