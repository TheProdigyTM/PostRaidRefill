# Changelog

## 1.3.0
- New: a fresh Scav now starts with full Energy and Hydration. The game always spawns a new Scav at 100, so if you raised the maximum (say to 1000), the bars started low (100 out of 1000). Now the Scav starts full. Server only.
- New settings: `ScavEnergyMax` and `ScavHydrationMax`. Set a number and every new Scav gets that maximum and starts full. `0` (default) leaves the maximum alone, so nothing changes unless you want it to.
- New setting: `FillScavOnCreate` (on by default). Set it to `false` to turn all of the Scav stuff off.
- Tested on every ending: survived, run-through, died and left. All four gave a full Scav.
- Client plugin: no code changes, only the version number was bumped to 1.3.0 so it matches the server (the sp-mod checker wants both to match).
- How we figured it out (the nerdy bit): our first try filled the Scav "to its own maximum", but SVM raises the maximum later than we ran, so the fill saw a maximum of 100 and did nothing (log said "already full"). Chasing SVM's timing was a mess, so we set the maximum ourselves and fill it in the same step. No dependency on any other mod's timing, and it works with SVM's Scav stats turned off. We also tried a second hook after SVM, and the log proved it never fired, so we deleted it. Fewer moving parts.

## 1.2.0
- New, optional: pay Therapist. Energy and Hydration now show up on the post-raid Therapist screen next to your health, with a price. Tick what you want, pay, and only what you ticked is refilled. Off by default.
- New client plugin for this (`BepInEx\plugins\PostRaidRefill`). Only needed if you turn the Therapist option on. The free top-up still needs nothing on players' PCs.
- New settings: `AutoRefill`, `TherapistRefill`, `EnergyPointPrice`, `HydrationPointPrice`. Prices default to 0, so nothing changes or costs anything unless you want it to.
- Nothing changes for existing setups: the free top-up after every raid stays on by default.

## 1.1.0
- Energy and hydration now have their own settings: `RefillEnergyPercent` and `RefillHydrationPercent`. Set them separately, for example full water and half food.
- An old 1.0.0 `RefillPercent` setting still works (used for both) until you add the new ones.
- The log line now says which one was topped up and to what percent.
- README: PMC raids only. The game already resets a scav's food, water and health after every scav raid.

## 1.0.0
- First release. Tops up energy and hydration after every raid (survived or died), configurable percent.
