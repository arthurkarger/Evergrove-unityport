# Evergrove 0.6.0 — Viajante e Pescador

Figma: https://www.figma.com/design/cxJc3XlGIIotUoKxbN1Qc2 (new dialogue, wallet, progress and fishing shop; Unity Toolkit reproduces shared game palette and screen geometry; mock world background is schematic).
- Full active-game day is 840 seconds, 70% of Minecraft's 1200-second cycle; title, dialogue and shop pause the clock. Old saves preserve fraction of prior 120s day.
- Viajante arrives on day 2, provides fisher hint day 3. Pescador arrives day 3 or later after 20 cumulative successfully stored fish, regardless of species or sale. Existing discovery counts count. Arrivals retry if nearby dry accessible space is unavailable. No other NPCs introduced.
- Leaves per fish: Lambari 25, Carpa 40, Perca 65, Truta 130, Sardinha 30, Atum 180. Sell one at a time. Rod upgrades: 300 and 750 leaves, extend maximum reach from 6 to 8 to 10 and widen fishing target; permanent. Bait: 5 for 100 leaves, automatic consumption per valid cast, additional 35% rare-fish attraction chance by habitat. Prices/balance provisional.
- Saves: coins, rod tier, bait count, traveler hint, time migration, NPCs; existing inventory and shader assets unchanged.
- Pending Unity build/device tests: days 1–3, old save migration, arrival on all maps, blocked placement, 19/20 fish, selling, upgrade eligibility, bait consumption and effects, reopen save, shop input and safe area.
