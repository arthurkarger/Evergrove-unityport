# Evergrove 0.5.7 — NPC foundation

No residents are defined and no arrival triggers, professions, automatic spawns, schedules, or quests have been added. New islands and legacy saves continue with zero NPCs unless future code explicitly calls SpawnNpc.

## API on LandscapeDemo
- SpawnNpc(id, displayName, position, dialogue, skin, hair, shirt, shorts): only after a world has loaded; rejects duplicate IDs and unsafe positions.
- MoveNpcTo(id, destination, speed), StopNpc(id): optional directed movement; stops on an obstacle or another actor. Not NavMesh/pathfinding.
- SetNpcDialogue(id, lines), RemoveNpc(id), HasNpc(id), NpcCount.
- Dialogue via nearby contextual button on touch or E on PC; E prioritizes existing pickup and bench interaction. Existing UI palette and Blender character parts reused.
- NPC position, rotation, identity, appearance and dialogue are serialized with each world slot, including prior-save backup. Directed movement commands are transient.
- No modifications to graphics presets, shaders, map generation or build settings.

## Manual validation required
Compile in Unity 6000.0.60f1. Verify empty islands, legacy saves, and all four layouts. For a disposable test scene or harness, explicitly spawn an NPC with a unique ID and authored dialogue; test duplicate rejection, movement stopping at water/objects, interaction, dialogue close and movement resume, saving/reloading, removing, and isolation between slots. No test NPC is shipped. No Unity build or device test performed here.
