using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT.UI;
using EFT.UI.HealthTreatment;
using HarmonyLib;

namespace PostRaidRefill.Client
{
    // Goob's Post-Raid Refill, client side (SPT 5.0 / IL2CPP).
    // Idea and technique: PostRaidResources by TKMaida (MIT), which added Energy and Hydration to Therapist's post-raid screen.
    //
    // The game already has Energy and Hydration treatment classes, but they are not in the list of treatments the
    // Therapist screen shows (HealthTreatmentServiceView.PossibleHealthFactors). This plugin adds them to that list.
    // What they cost comes from the server (HealPrice settings), which the server mod sets.
    [BepInPlugin("com.theprodigalgoob.postraidrefill.client", "Goob's Post-Raid Refill (client)", "0.0.2")]
    public class ClientPlugin : BasePlugin
    {
        internal static ManualLogSource Logger;
        private static bool _injected;

        public override void Load()
        {
            Logger = base.Log;
            try
            {
                var harmony = new Harmony("com.theprodigalgoob.postraidrefill.client");

                // Safety net: if the list did not exist yet at load, add to it when the screen opens.
                var view = typeof(HealthTreatmentServiceView);
                foreach (var m in view.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
                                                  System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (m.Name != "Show") continue;
                    harmony.Patch(m, prefix: new HarmonyMethod(typeof(ClientPlugin), nameof(ShowPrefix)));
                    Logger.LogInfo("Watching " + view.Name + ".Show as a backup.");
                }

                Inject("plugin load");
            }
            catch (Exception e)
            {
                Logger.LogError("Load failed: " + e);
            }
        }

        public static void ShowPrefix()
        {
            Logger.LogInfo("Therapist screen is opening.");
            Inject("screen opening");
        }

        private static void Inject(string when)
        {
            if (_injected) return;
            try
            {
                var list = HealthTreatmentServiceView.PossibleHealthFactors;
                if (list == null)
                {
                    Logger.LogWarning("The treatment list is not ready yet (" + when + "). Will try again when the screen opens.");
                    return;
                }
                var before = list.Count;
                list.Add(new EnergyObserver());
                list.Add(new HydrationObserver());
                _injected = true;
                Logger.LogInfo("Added Energy and Hydration to the Therapist treatment list (" + when + "). It had " + before + " entries, now " + list.Count + ".");
            }
            catch (Exception e)
            {
                Logger.LogError("Could not add Energy and Hydration to the Therapist screen (" + when + "): " + e);
            }
        }
    }
}
