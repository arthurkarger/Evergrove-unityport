# Evergrove Unity 0.1.2 — Visual Polish

Unity 6 / URP 17.0.4. The tested 0.1.1 remains in Git history at 782905e. Camera, Android and PC input, walk/run speeds, collision footprints and 60 FPS target are preserved.

## Visual polish
- Rolling hills, more natural coastline, path-aware terrain leveling and wider grass blades.
- Terrain shader: small stones, grass detail, exposed soil on slopes; water: additional surface glints, caustic detail and foam bands; foliage: subtle tonal variation and soft backlighting.
- Blender: eleven FBX replacements including two broadleaf variants, fruit tree, pine, shrub, flowers, stones, hair and three cottages with modeled roofs, timber frames and windows. Runtime prefers Visual012 and falls back to Visual011 and original art. Procedural painted surface textures are shared by material type.
- Village garden accents and small avatar mouth and shirt emblem.

## Build
Wait for **Blender visual assets 0.1.2** GitHub Actions to succeed and commit the eleven FBX models to main, then build Android normally in Unity Cloud. Blender and Unity runtime validation is required; 60 FPS is a target, not a measured result for this release.
