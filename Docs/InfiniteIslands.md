# Infinite Islands — visual overhaul

New saves use an immutable seed (mapId 10000..900000). IDs 0–4 retain their previous terrain and population. The new world menu generates four candidates and can reroll. Previews sample the same coast, water and biome color functions as the terrain.

Five regional visual profiles: beach, forest, meadow, river, tropical jungle. The fifth gameplay index remains unchanged for existing copper resources and insect distribution. Trees remain registered gathering nodes. Terrain uses weighted, domain-warped biome transitions and chunked rendering. The river connects the seeded lake to the ocean. The jungle features buttress-root trees, lianas, broadleaf plants and dense undergrowth. Weather and day/night remain authoritative; biome ambient color is layered on top.

Blender workflow generates 24 FBX assets with per-mesh triangle budgets. Build Android only after the asset workflow publishes its commit; fallback trees can render before models are available, but new decorative props will be absent. Existing water is a single-level surface, so actual multi-elevation waterfalls are not implemented in this change. Maps remain bounded islands, not infinite streaming terrain. Device FPS and Unity compilation require an actual build.
