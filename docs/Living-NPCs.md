# Living NPCs — Traveler and Fisherman

- Existing arrivals unchanged: traveler on day 2, hint on day 3, fisherman after 20 total fish on day 3 or later.
- Dialogue pools consider hour, weather, friendship, catch journal and progression; first greeting, recruitment hint and arrival celebration override chatter. Last ten random line IDs are persisted. Fisherman opens the existing shop when the dialogue is finished (Negociar); X exits without trading.
- Friendship increases at most once per day through conversation and once per day through a successful fisher trade, capped at 10. Save stores last conversation day, catch observations, successful trades, social encounters and home anchor for each resident.
- Routine decisions run approximately every 7–13 seconds: traveler walks around their arrival area, fisherman seeks dry shore positions during morning and late afternoon, both rest near their anchor at night or in storms and may approach one another in daytime. Routes are sampled for walkability and farm plots, movement uses existing collision checks. This is local wandering, not full pathfinding; shoreline observation is not real autonomous fishing. No new house or gift UI.
- Existing player model, UI skin, shop prices, world generation and 14-minute day are unchanged. No external service or generative AI.
- Manual Unity checks required: day 2 greeting; day 3 hint once; unlock at 20 fish; fisherman next button opens shop, X cancels; sell and buy then reload; weather/time variants; repeat dialogue; farm/river/obstacle safety; old save migration and Android/PC compile.
