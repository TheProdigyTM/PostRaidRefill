using System.Reflection;
using System.Text.Json;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Health;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.InRaid;
using Version = SemanticVersioning.Version;
using Range = SemanticVersioning.Range;

namespace PostRaidRefill;

public sealed record PostRaidRefillMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.theprodigalgoob.postraidrefill";
    public string Name { get; init; } = "Goob's Post-Raid Refill";
    public string Author { get; init; } = "TheProdigalGoob";
    public List<string> Contributors { get; init; } = [];
    public Version Version { get; init; } = new("1.3.0");
    public Range SptVersion { get; init; } = new("~5.0.0");
    public bool HasPrepatcher { get; init; }
    public List<string> Incompatibilities { get; init; } = [];
    public Dictionary<string, Range> ModDependencies { get; init; } = [];
    public string? Url { get; init; } = "https://github.com/TheProdigyTM/PostRaidRefill";
    public string License { get; init; } = "MIT";
}

public sealed class RefillConfig
{
    /// <summary>Master switch.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>How full energy is topped up to after a raid, as a percent of its maximum. 100 = full.
    /// It only ever raises it: if you are already above this, nothing changes.</summary>
    public double RefillEnergyPercent { get; set; } = 100;

    /// <summary>Same as RefillEnergyPercent, but for hydration. Set the two separately if you want, say, full water but only half food.</summary>
    public double RefillHydrationPercent { get; set; } = 100;

    /// <summary>Old 1.0.0 setting (one value for both). Only read if an old config.json still has it and the two new settings are missing. Never written.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public double? RefillPercent { get; set; }

    /// <summary>Top up after a raid you survived (extracted).</summary>
    public bool RefillOnSurvive { get; set; } = true;

    /// <summary>Top up after a raid you died in (or got left behind in).</summary>
    public bool RefillOnDeath { get; set; } = true;

    /// <summary>Also top up when a raid ends in a transit to another map. Off by default: a transit is still the same raid chain.</summary>
    public bool RefillOnTransit { get; set; } = false;

    /// <summary>Write a line to the server log every time somebody is topped up.</summary>
    public bool LogRefills { get; set; } = true;

    /// <summary>The free top-up right after the raid (the 1.0 and 1.1 behavior). Turn it off if players should buy their refill from Therapist instead.</summary>
    public bool AutoRefill { get; set; } = true;

    /// <summary>1.2.0: put Energy and Hydration on the Therapist treatment screen after a raid, next to health. Needs the client plugin (BepInEx\plugins\PostRaidRefill). Off by default.</summary>
    public bool TherapistRefill { get; set; } = false;

    /// <summary>Roubles per energy point at Therapist (before her loyalty discount). 0 = free. Only used when TherapistRefill is on.</summary>
    public int EnergyPointPrice { get; set; } = 0;

    /// <summary>Roubles per hydration point at Therapist (before her loyalty discount). 0 = free. Only used when TherapistRefill is on.</summary>
    public int HydrationPointPrice { get; set; } = 0;

    /// <summary>1.3.0: when a fresh Scav profile is made, fill its Energy and Hydration to its maximum. The game always spawns a new Scav at 100, so this matters when the maximum is higher (ScavEnergyMax / ScavHydrationMax). Does nothing when the maximum is already 100.</summary>
    public bool FillScavOnCreate { get; set; } = true;

    /// <summary>1.3.0: set a new Scav's Energy maximum (and fill it) to this value. 0 = leave the maximum alone. Use it when you want Scavs to match a raised PMC maximum.</summary>
    public int ScavEnergyMax { get; set; } = 0;

    /// <summary>1.3.0: same as ScavEnergyMax, for Hydration. 0 = leave alone.</summary>
    public int ScavHydrationMax { get; set; } = 0;
}

/// <summary>
/// 1.3.0: runs right after the server builds a fresh player Scav profile. Optionally sets the Scav's Energy and Hydration maximum
/// (ScavEnergyMax / ScavHydrationMax), then fills both to the profile's maximum so the Scav starts full.
/// </summary>
public sealed class ScavFillPatch
{
    internal static RefillConfig Config = new();
    internal static ISptLogger<Plugin>? Log;

    public static void Enable()
    {
        var target = AccessTools.Method(typeof(SPTarkov.Server.Core.Generators.Bot.PlayerScavGenerator), "Generate")
                     ?? throw new InvalidOperationException("PlayerScavGenerator.Generate was not found in this game version");
        var post = new HarmonyMethod(typeof(ScavFillPatch).GetMethod(nameof(Postfix))!) { priority = Priority.Last };
        new Harmony("com.theprodigalgoob.postraidrefill.scav").Patch(target, postfix: post);
    }

    public static void Postfix(PmcData __result) => Apply(__result);

    private static void Apply(PmcData? __result)
    {
        try
        {
            var c = Config;
            if (!c.Enabled || !c.FillScavOnCreate) return;
            var health = __result?.Health;
            if (health == null) return;

            var energyBefore = health.Energy == null ? 0 : Convert.ToDouble(health.Energy.Current);
            var hydrationBefore = health.Hydration == null ? 0 : Convert.ToDouble(health.Hydration.Current);
            if (c.ScavEnergyMax > 0 && health.Energy != null) health.Energy.Maximum = c.ScavEnergyMax;
            if (c.ScavHydrationMax > 0 && health.Hydration != null) health.Hydration.Maximum = c.ScavHydrationMax;
            var e = Fill(health.Energy);
            var h = Fill(health.Hydration);
            if (c.LogRefills)
            {
                var eMax = health.Energy == null ? 0 : Convert.ToDouble(health.Energy.Maximum);
                var hMax = health.Hydration == null ? 0 : Convert.ToDouble(health.Hydration.Maximum);
                Log?.Info(e || h
                    ? $"[PostRaidRefill] New Scav profile: energy {energyBefore:0} -> {eMax:0}, hydration {hydrationBefore:0} -> {hMax:0}."
                    : $"[PostRaidRefill] New Scav profile: energy {energyBefore:0}/{eMax:0}, hydration {hydrationBefore:0}/{hMax:0} (already full, nothing to do).");
            }
        }
        catch (Exception ex)
        {
            Log?.Warning($"[PostRaidRefill] Could not fill the new Scav's bars: {ex.Message}");
        }
    }

    private static bool Fill(CurrentMinMax? value)
    {
        if (value == null) return false;
        var max = Convert.ToDouble(value.Maximum);
        if (max <= 0 || Convert.ToDouble(value.Current) >= max) return false;
        value.Current = max;
        return true;
    }
}

/// <summary>Runs right after the server has merged a finished raid into the player's PMC profile, and tops up energy and hydration.</summary>
public sealed class RefillPatch : AbstractPatch
{
    internal static RefillConfig Config = new();
    internal static ISptLogger<Plugin>? Log;

    protected override MethodBase? GetTargetMethod() =>
        AccessTools.Method(typeof(LocationLifecycleService), "HandlePostRaidPmc");

    [PatchPostfix]
    public static void Postfix(SptProfile fullServerProfile, bool isDead, bool isTransfer)
    {
        try
        {
            var c = Config;
            if (!c.Enabled || !c.AutoRefill) return;
            if (isTransfer && !c.RefillOnTransit) return;
            if (isDead && !c.RefillOnDeath) return;
            if (!isDead && !c.RefillOnSurvive) return;

            var pmc = fullServerProfile?.CharacterData?.PmcData;
            var health = pmc?.Health;
            if (health == null) return;

            var ePct = Math.Clamp(c.RefillEnergyPercent, 0, 100);
            var hPct = Math.Clamp(c.RefillHydrationPercent, 0, 100);
            var e = Raise(health.Energy, ePct);
            var h = Raise(health.Hydration, hPct);
            if (c.LogRefills && (e || h))
            {
                var what = e && h ? $"energy to {ePct:0}% and hydration to {hPct:0}%" : e ? $"energy to {ePct:0}%" : $"hydration to {hPct:0}%";
                Log?.Info($"[PostRaidRefill] Topped up {pmc!.Info?.Nickname ?? "a player"}: {what}.");
            }
        }
        catch (Exception ex)
        {
            Log?.Warning($"[PostRaidRefill] Could not top up after the raid: {ex.Message}");
        }
    }

    private static bool Raise(CurrentMinMax? value, double pct)
    {
        if (value == null) return false;
        var max = Convert.ToDouble(value.Maximum);
        if (max <= 0) return false;
        var target = max * pct / 100.0;
        if (Convert.ToDouble(value.Current) >= target) return false;
        value.Current = target;
        return true;
    }
}

/// <summary>
/// Runs after Therapist's post-raid treatment is paid for. If the player ticked Energy and/or Hydration on the screen, fill them.
/// Idea and technique: PostRaidResources by TKMaida (MIT). This is our own code, and it only fills what was ticked and paid for.
/// </summary>
public sealed class TherapistPatch : AbstractPatch
{
    internal static RefillConfig Config = new();
    internal static ISptLogger<Plugin>? Log;

    protected override MethodBase? GetTargetMethod() =>
        AccessTools.Method(typeof(HealthController), "HealthTreatment");

    [PatchPostfix]
    public static void Postfix(PmcData pmcData, HealthTreatmentRequestData healthTreatmentRequest, ItemEventRouterResponse __result)
    {
        try
        {
            var c = Config;
            if (!c.Enabled || !c.TherapistRefill) return;
            // The base method stops early if the payment failed. Then nothing was bought, so nothing is filled.
            if ((__result?.Warnings?.Count ?? 0) > 0) return;

            var diff = healthTreatmentRequest?.Difference;
            var health = pmcData?.Health;
            if (diff == null || health == null) return;

            var wantEnergy = AsDouble(diff.Energy);
            var wantHydration = AsDouble(diff.Hydration);
            if (c.LogRefills) Log?.Info($"[PostRaidRefill] Therapist treatment: energy {wantEnergy}, hydration {wantHydration} (what the screen asked for).");

            var e = wantEnergy > 0 && Fill(health.Energy);
            var h = wantHydration > 0 && Fill(health.Hydration);
            if (c.LogRefills && (e || h))
            {
                var what = e && h ? "energy and hydration" : e ? "energy" : "hydration";
                Log?.Info($"[PostRaidRefill] Therapist refilled {what} for {pmcData!.Info?.Nickname ?? "a player"}.");
            }
        }
        catch (Exception ex)
        {
            Log?.Warning($"[PostRaidRefill] Could not apply the Therapist refill: {ex.Message}");
        }
    }

    private static double AsDouble(object? v) => v == null ? 0 : Convert.ToDouble(v);

    private static bool Fill(CurrentMinMax? value)
    {
        if (value == null) return false;
        var max = Convert.ToDouble(value.Maximum);
        if (max <= 0 || Convert.ToDouble(value.Current) >= max) return false;
        value.Current = max;
        return true;
    }
}

[Injectable(TypePriority = OnLoadOrder.PostLoad + 1)]
public sealed class Plugin(ISptLogger<Plugin> logger, GlobalTable globalTable) : IOnLoad
{
    private static readonly JsonSerializerOptions ReadOpts = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, PropertyNameCaseInsensitive = true
    };

    private static void SetPrice(object target, string name, int value)
    {
        var prop = target.GetType().GetProperty(name) ?? throw new InvalidOperationException($"no {name} setting in this game version");
        var type = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
        prop.SetValue(target, Convert.ChangeType(Math.Max(0, value), type));
    }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var modPath = System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? ".";
        var cfgDir = System.IO.Path.Combine(modPath, "config");
        Directory.CreateDirectory(cfgDir);
        var cfgPath = System.IO.Path.Combine(cfgDir, "config.json");

        var cfg = new RefillConfig();
        if (!File.Exists(cfgPath))
        {
            try
            {
                File.WriteAllText(cfgPath, JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true }));
                logger.Info("[PostRaidRefill] Wrote a default config/config.json.");
            }
            catch (Exception ex) { logger.Warning($"[PostRaidRefill] Could not write config.json: {ex.Message}"); }
        }
        else
        {
            try
            {
                var text = File.ReadAllText(cfgPath);
                cfg = JsonSerializer.Deserialize<RefillConfig>(text, ReadOpts) ?? cfg;
                // An old 1.0.0 config only has RefillPercent: use it for both until the new settings are added.
                if (cfg.RefillPercent is double legacy)
                {
                    using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                    bool Has(string n) => doc.RootElement.EnumerateObject().Any(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase));
                    if (!Has("RefillEnergyPercent")) cfg.RefillEnergyPercent = legacy;
                    if (!Has("RefillHydrationPercent")) cfg.RefillHydrationPercent = legacy;
                }
            }
            catch (Exception ex) { logger.Error($"[PostRaidRefill] config.json is broken, using defaults: {ex.Message}"); }
        }

        if (!cfg.Enabled)
        {
            logger.Info("[PostRaidRefill] Disabled in config.json.");
            return Task.CompletedTask;
        }

        RefillPatch.Config = cfg;
        RefillPatch.Log = logger;
        TherapistPatch.Config = cfg;
        TherapistPatch.Log = logger;
        ScavFillPatch.Config = cfg;
        ScavFillPatch.Log = logger;

        if (cfg.FillScavOnCreate)
        {
            try
            {
                ScavFillPatch.Enable();
                logger.Info("[PostRaidRefill] Scav fill is ON: a new Scav profile starts with Energy and Hydration at its maximum (matters when SVM or another mod raised the Scav maximums).");
            }
            catch (Exception ex)
            {
                logger.Error($"[PostRaidRefill] Could not set up the Scav fill: {ex.Message}");
            }
        }

        if (cfg.TherapistRefill)
        {
            try
            {
                var prices = globalTable.Configuration?.Health?.HealPrice;
                if (prices == null) throw new InvalidOperationException("the game's heal price settings were not found");
                SetPrice(prices, "EnergyPointPrice", cfg.EnergyPointPrice);
                SetPrice(prices, "HydrationPointPrice", cfg.HydrationPointPrice);
                new TherapistPatch().Enable();
                logger.Info($"[PostRaidRefill] Therapist refill is ON: energy {cfg.EnergyPointPrice} and hydration {cfg.HydrationPointPrice} roubles per point (0 = free). Players need the PostRaidRefill client plugin to see it." +
                            (cfg.AutoRefill ? " AutoRefill is also on, so the bars will already be full when they reach Therapist." : ""));
            }
            catch (Exception ex)
            {
                logger.Error($"[PostRaidRefill] Could not set up the Therapist refill: {ex.Message}");
            }
        }

        if (!cfg.AutoRefill)
        {
            logger.Info(cfg.TherapistRefill ? "[PostRaidRefill] AutoRefill is off. Energy and hydration are only refilled at Therapist." : "[PostRaidRefill] AutoRefill is off and Therapist refill is off, so nothing is refilled.");
            return Task.CompletedTask;
        }

        try
        {
            new RefillPatch().Enable();
            logger.Info($"[PostRaidRefill] Loaded. Energy is topped up to {Math.Clamp(cfg.RefillEnergyPercent, 0, 100):0}% and hydration to {Math.Clamp(cfg.RefillHydrationPercent, 0, 100):0}% after every raid" +
                        $"{(cfg.RefillOnDeath ? "" : " you survive")}{(cfg.RefillOnSurvive ? "" : " you die in")}.");
        }
        catch (Exception ex)
        {
            logger.Error($"[PostRaidRefill] Could not hook the end of raid, nothing will be refilled: {ex.Message}");
        }
        return Task.CompletedTask;
    }
}
