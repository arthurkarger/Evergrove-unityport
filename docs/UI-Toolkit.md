# Evergrove 0.5.4 — UI Overhaul
Figma source: https://www.figma.com/design/Yem6Tyqba7eNjjoK3Dbnmg (existing inventory and contextual pickup design).
Preserves the established dark green palette, gold selection and cream text; adds shared panel, tile, scrim, control and type hierarchy primitives. Existing icon atlas and pooled UI Toolkit elements are reused; no new rendering dependency.
Updated title, world slots, options, resource HUD, quick access, joystick, contextual actions, inventory, crafting, journal, fishing, and weather. Modal panels now draw after gameplay controls with a dimmed backdrop. Existing touch rectangles and save formats remain unchanged.
Validation pending in Unity: compile, Android landscape safe areas, all modal screens, inventory swap/merge, simultaneous movement/run/action, fishing, weather, and device FPS. This revision is not a pixel-perfect Figma export; runtime uses the existing bundled font and icon textures.
