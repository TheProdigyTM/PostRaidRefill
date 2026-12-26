# Goob's Post-Raid Refill (SPT 5.0)

Nobody forgets to eat or drink after a raid anymore. Two ways to use it, pick one in the config:

1. **Free top-up (default, server only).** When a raid ends, the server fills your energy and hydration, whether you extracted or died. Nothing for your players to install.
2. **Pay Therapist (optional, needs the client plugin).** Energy and Hydration show up on Therapist's post-raid screen next to your health, with a price. You tick what you want, pay, and only what you ticked is refilled. Food and water aren't free in real life. Set the price to 0 if you want it free.

- **Configurable.** Set energy and hydration separately, survive only, death only, or both.
- It only ever raises energy and hydration, it never lowers them.
- **PMC raids and Scavs.** The refill after a raid is for your PMC. A Scav's food, water and health are reset by the game after every Scav raid. New in 1.3.0: a fresh Scav now starts with full Energy and Hydration, and you can set a higher Scav maximum (see `ScavEnergyMax` / `ScavHydrationMax`). The game normally spawns a new Scav at 100.
- Works on SPT 5.0 (`~5.0.0`) and with Fika.

## Install
1. Server OFF. Extract the zip into your SPT folder. You end up with `SPT_Runtime\user\mods\PostRaidRefill\` (server) and `BepInEx\plugins\PostRaidRefill\` (client).
2. Start the server. It writes `config\config.json` on first start.
3. Only if you turn on the Therapist option: every player needs the `BepInEx\plugins\PostRaidRefill` folder. If you use a mod sync (like SPT AUTH or NarcoNet), add it to the sync list. For the free top-up, players need nothing.

## Config (`config\config.json`)
- `Enabled`: master switch.
- `AutoRefill`: the free top-up right after the raid. On by default. Turn it off if players should buy their refill from Therapist instead.
- `TherapistRefill`: show Energy and Hydration on Therapist's screen. Off by default. Needs the client plugin.
- `EnergyPointPrice` / `HydrationPointPrice`: price per point at Therapist. `0` is free (default). Health costs 30 per point in stock SPT, for comparison. The game scales these numbers up (about 3.5 times on the screen) and Therapist's loyalty discount comes off the total, so test your numbers once and adjust.
- `RefillEnergyPercent` / `RefillHydrationPercent`: how full the free top-up fills each one, 0 to 100. Default 100 for both. It is a percent of the maximum, so it also works if another mod changed your max energy or hydration.
- Coming from 1.0.0? An old `RefillPercent` line still works and counts for both until you add the two new ones.
- `RefillOnSurvive` / `RefillOnDeath`: which raid endings count for the free top-up. Both on by default.
- `RefillOnTransit`: also top up when a raid ends in a transit. Off by default.
- `LogRefills`: log a line for every refill.
- `FillScavOnCreate`: when a new Scav profile is made, fill its Energy and Hydration to its maximum. On by default. It only does something when the maximum is above 100, since the game spawns a new Scav at 100.
- `ScavEnergyMax` / `ScavHydrationMax`: set the maximum Energy and Hydration of every new Scav, and start it full. `0` (default) leaves the maximum alone. Example: set both to `1000` to match a 1000 PMC maximum. Works on its own, no other mod needed.

### Example: paid refill only
```
"AutoRefill": false,
"TherapistRefill": true,
"EnergyPointPrice": 15,
"HydrationPointPrice": 15
```

## 💬 Join the Discord

Found a bug? Got an idea? Want to yell at the bots? Come hang out in Goob's Workshop, where I take requests and break things on purpose: https://discord.gg/S4J2jrF7q2

## Credits
The idea, and the trick of adding Energy and Hydration to Therapist's screen, come from TKMaida's *Post-Raid Healing Tweaks* (PostRaidResources, MIT). Thanks to TKMaida! This is a separate, from-scratch 5.0 version: the code is new, it only refills what you actually ticked and paid for, and it also has the free top-up.

## Building from source
Install the .NET 10 SDK and run `BUILD.bat`. It builds the server mod and the client plugin from the DLLs in `D:\SPT 5.0` (or pass your own SPT path). Nothing is copied into the game folder.

## License
MIT.
