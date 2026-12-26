# Goob's Post-Raid Refill (SPT 5.0 server mod)

Nobody forgets to eat or drink after a raid anymore. When a raid ends, the server tops up your energy and hydration, whether you extracted or died.

- **Server only.** Nothing for your players to install.
- **Configurable.** Set energy and hydration separately (full water, half food, whatever you like), survive only, death only, or both.
- It only ever raises energy and hydration, it never lowers them.
- **PMC raids only.** Scavs are not touched. The game resets your scav's food, water and health by itself after every scav raid.
- Does not touch health or the Therapist screen.
- Works on SPT 5.0 (`~5.0.0`). Server side only, so it is safe with Fika.

## Install
1. Server OFF. Extract the zip into your SPT folder so you end up with `SPT_Runtime\user\mods\PostRaidRefill\`.
2. Start the server. It writes `config\config.json` on first start.

## Config (`config\config.json`)
- `Enabled`: master switch.
- `RefillEnergyPercent` / `RefillHydrationPercent`: how full to top each one up to, 0 to 100. Default 100 for both. It is a percent of the maximum, so it also works if another mod changed your max energy or hydration.
- Coming from 1.0.0? An old `RefillPercent` line still works and counts for both until you add the two new ones.
- `RefillOnSurvive` / `RefillOnDeath`: which raid endings count. Both on by default.
- `RefillOnTransit`: also top up when a raid ends in a transit. Off by default.
- `LogRefills`: log a line for every top-up.

## Planned
An optional paid heal on the post-raid screen is being tested for a future update. It is not guaranteed and may not make it. The free refill stays as it is either way.

## 💬 Join the Discord

Found a bug? Got an idea? Want to yell at the bots? Come hang out in Goob's Workshop, where I take requests and break things on purpose: https://discord.gg/S4J2jrF7q2

## Credits
The idea comes from TKMaida's *Post-Raid Healing Tweaks* (PostRaidResources, MIT), which adds paid energy and hydration treatment to Therapist's post-raid screen. This mod is a separate, from-scratch 5.0 server mod that simply refills for free, and no code was taken from the original. Thanks to TKMaida for the idea.

## Building from source
Install the .NET 10 SDK and run `BUILD.bat`. It references the DLLs from `D:\SPT 5.0` (or pass your own SPT path). Nothing is copied into the game folder.

## License
MIT.
