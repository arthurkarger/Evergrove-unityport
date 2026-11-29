# Evergrove Unity 0.1.1 — Visual Overhaul

Native Unity 6 / URP 17.0.4. The Godot repository is unchanged. The working 0.1.0 is preserved in Git history at 56b609e.

## Visual changes
- Orthographic size 4.65 → 6.15, camera pitch ~36° → ~28°, smooth player follow retained.
- Higher-resolution island terrain, world-space layered grass and dirt shader, curved paths with textured edges, smoother beach colors.
- Animated translucent shoreline-aware water, distance-based depth color, wave normals, sunlight glints, Fresnel sky approximation, caustic-like details and animated foam. No expensive real scene reflection pass.
- New lightweight foliage shader, moving leaves and batched grass mesh patches, color variation, warmer sunlight and soft URP shadow settings.
- Existing Blender houses, trees and character models retained as fallbacks. Additional Blender art generation script exports seven replacement FBX files (tree, fruit tree, pine, shrub, wildflowers, river stones, hair) to Resources/Visual011. Unity automatically prefers those files when present. Old models are used when new assets have not been generated.
- More natural tree grouping, flower patches and furniture orientations, avatar details, smaller translucent mobile buttons.

## Blender pipeline
Run the GitHub Actions workflow **Blender visual assets** (automatically triggered on main when its script/workflow changes; can also be manually dispatched on main). It installs Blender, executes tools/blender_visual_011.py, checks seven FBX outputs and commits the models to main. Build the resulting main revision after the workflow succeeds. Alternatively use Blender locally: `blender -b -t 2 --python-exit-code 1 --python tools/blender_visual_011.py`.

## Gameplay and validation
Android joystick, simultaneous run/move, PC keyboard movement, collision and terrain following remain. Target 60 FPS; actual frame rate, shader compilation and graphics must be validated on Android after Cloud Build. No new menu, save or NPC systems in this visual milestone. Unity and Blender are not installed in the code-editing sandbox.
