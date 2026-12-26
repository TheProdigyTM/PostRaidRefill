# Changelog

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
