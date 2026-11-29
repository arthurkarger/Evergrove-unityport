# Evergrove Unity 0.1.0 — Playable Foundation

Native Unity 6 / URP 17.0.4. The Godot project remains unchanged; previous Unity work is preserved on branch legacy-prototype and in Git history.

## Playable foundation
- Existing height-field island, connected lake/river/ocean, vegetation, houses and lighting retained.
- Spawn a stylized 3D avatar using the imported Blender character parts, independently fitted to a consistent size, with primitive fallback for missing/invalid parts.
- Camera follows the player automatically; free map panning and pinch zoom removed.
- Android: left virtual joystick, right hold-to-run button; independent finger tracking permits simultaneous running and movement.
- PC: WASD or arrows, Shift to run.
- Ground-height following, shoreline restriction and obstacle footprints for houses, benches, tree trunks and river stones.
- Procedural walking/running limb animation, direction smoothing, version and FPS HUD, 60 FPS target (not measured).
- No menu, inventory, save, crafting or NPC system in this milestone.

## Validation
Unity execution and device testing are not available in the editing environment. Run Unity Cloud Build Android, install the APK, and check spawn, camera, movement in all directions, simultaneous touch controls, obstacles, shoreline and actual FPS. Existing Cloud scene and build settings are retained.
