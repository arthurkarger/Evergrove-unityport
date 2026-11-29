# Evergrove Unity 0.2.0 — Roots of Life

Unity 6 / URP 17.0.4. The tested 0.1.1 remains in Git history at 782905e. Camera, Android and PC input, walk/run speeds, collision footprints and 60 FPS target are preserved.

## Visual polish
- Rolling hills, more natural coastline, path-aware terrain leveling and wider grass blades.
- Terrain shader: small stones, grass detail, exposed soil on slopes; water: additional surface glints, caustic detail and foam bands; foliage: subtle tonal variation and soft backlighting.
- Blender: eleven FBX replacements including two broadleaf variants, fruit tree, pine, shrub, flowers, stones, hair and three cottages with modeled roofs, timber frames and windows. Runtime prefers Visual012 and falls back to Visual011 and original art. Procedural painted surface textures are shared by material type.
- Village garden accents and small avatar mouth and shirt emblem.

## 0.2.0 — Roots of Life

- Select hand, axe or pickaxe in the tool bar; press E/Space on PC or the action button on mobile.
- Chop trees and mine scattered larger rocks with three hits; collect the three dropped items manually. Gather fallen branches directly from the ground.
- Open the backpack with I/Tab or the backpack button; resource quantities are session-based.
- Nine custom Figma icon sprites are embedded in the source and drawn by the gathering HUD. Existing controls, lighting and scenery are preserved.
- Figma design: https://www.figma.com/design/LllmwllNAUqGL4yIygPrjy?node-id=1-45

## 0.1.3 — Living Motion
- Distance-driven walk/run blending, idle breathing, head motion, blinking, arm and leg swing. Existing Blender avatar meshes retained.
- Surface-dependent original synthesized footsteps (grass, dirt, sand), looping breeze and shoreline ambience, intermittent original synthesized birdsong; no external audio assets. Sound toggle via HUD or M.
- Pooled soft footstep particles and seven lightweight decorative butterflies with animated wings. No new Unity packages.
- The 0.1.2 landscape, shaders, camera and controls are unchanged. Build and runtime audio/animation validation still required.

## Build
All eleven Blender FBX models from 0.1.2 are already in main. Build Android normally in Unity Cloud; no new Blender workflow is required. Blender and Unity runtime validation is required; 60 FPS is a target, not a measured result for this release.
