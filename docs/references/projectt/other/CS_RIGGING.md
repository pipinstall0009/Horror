[К указателю](../OTHER.md)

### src_cs/Game/Rigging

C#: ядро и адаптеры. Проверить зависимости и пересечения с Horror.Logic.

- `AaaHumanoidRigProfileCSharp.cs` — AAA Humanoid Rig Profile defining canonical bone chains, 3-joint twist dispersion specs, anatomical ROM clamps, pole vector offsets, and distance-based Rig LOD tiers.
- `AaaRigAnimationSyncCSharp.cs` — C# AnimationTree & AAA SkeletonModifier3D synchronization bridge: - Tracks stance-phase gait weights (left/right foot plant) from locomotion velocity - Drives two-hand offhand grip IK influence smoothly during weapon combos - Feeds hit-impact recoil impulses into chest/spine modifiers.
- `FingerCurlAndWeaponSocketRigCSharp.cs` — C# SkeletonModifier3D for procedural finger curl presets (proximal/intermediate/distal) and shield-arm defensive brace IK offset.
- `HumanoidRetargetAndPoseSnapshotCSharp.cs` — Runtime pose snapshot & ragdoll-to-animation recovery blender for AAA hit reactions and seamless death/knockdown transitions.
- `SecondaryMotionSpringRigCSharp.cs` — Secondary motion Verlet spring-bone simulator for AAA cloaks, hair, armor tassets, and weapon scabbards with capsule body collision pushout.
- `SwingTwistAndFootLockRigCSharp.cs` — Real-time AAA SkeletonModifier3D rig solver in C#: - Gimbal-lock-free Swing-Twist decomposition & 3-joint forearm/shin twist dispersion - Stance-phase foot locking + pelvis drop + clamped ankle surface-normal tilt - 5-bone Spine/Neck/Head LookAt aim-offset distribution with slew rate limiting.

