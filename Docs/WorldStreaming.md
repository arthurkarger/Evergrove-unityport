# World streaming — surface world

## Runtime architecture
- Terrain: a coarse mesh per 40-cell sector remains resident. The near mesh is generated on demand, with full shared edge samples in the coarse mesh to avoid cracks between LODs. Fine mesh generation is time-sliced at roughly 1.6 ms per frame (one row minimum), except initial priming. Distant fine meshes are destroyed and removed from the relief and ownership lists.
- Grass: seeded decorative 8-unit sectors generated on demand and destroyed outside the retention range. The decorative scatter pattern is newly seeded per sector; resource placement and map IDs are unchanged.
- Water: only potentially wet tile descriptors are registered during startup; actual grids are generated in the visible/prefetch region and destroyed beyond the retention range. The four far-ocean strips stay resident. Canal edits register new wet tiles.
- Natural models: resource anchors, hit points, blockers, placement, seed and renewal records remain authoritative. Distant imported visual hierarchies are removed and reconstructed with their original materials and LOD/fruit registrations. Cached model bounds also allow distant trees and rocks to skip initial prefab instantiation.
- Biome decorations: original orientation, scale and material remapping are retained on reload. White Fields continues using its specialized streamer.
- Player, NPCs, houses, player-built structures, persistent gameplay state, shared imported assets and coarse terrain are intentionally resident. This is surface render streaming, not complete eviction of all world assets or simulation state.
- Monitor: displays loaded fine terrain, grass, water, and model counts.

## Static topology check
For a 40x40 cell sector, the coarse mesh has 277 vertices and 392 triangles versus 1,681 vertices and 3,200 triangles for the full mesh. Both have exactly 160 boundary edges; a direct topology check confirms full coverage of the sector and no edge shared by more than two triangles. This is a geometry count, not a measured FPS or RAM result.

## Regression checklist before release
1. Load old and new saves, verify resource positions, damaged/chopped trees, planted trees, buildings, inventory and respawn.
2. Walk/run/canoe across multiple sectors, then return. Inspect streaming counts, frame-time spikes, memory and visible pop-in.
3. Modify terrain and channels, leave and return, save/reload. Verify geometry, paths and water.
4. Verify fruit stages and LOD re-registration, shadows, natural decor, and resource renewal after a day passes.
5. Enter/leave caves and houses; test the title camera and free cinematic camera, including distant water coverage.
6. Compare identical routes and presets on low-end Android and high-end devices. No Unity player or device profiling was executed in this change; compile and runtime validation are still required.
