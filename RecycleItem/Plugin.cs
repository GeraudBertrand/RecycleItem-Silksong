using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Needleforge;
using Needleforge.Data;
using TeamCherry.Localization;
using UnityEngine.SceneManagement;

namespace RecycleItem;

[BepInAutoPlugin(id: "local.recycleitem")]
[BepInDependency("org.silksong-modding.i18n")]
[BepInDependency("org.silksong-modding.fsmutil")]
[BepInDependency("io.github.needleforge")]
public partial class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log;
    internal static ToolData Tool;
    internal static ConfigEntry<float> Chance;
    internal static ConfigEntry<int> MinShards, MaxShards, CapPerScene;
    internal static ConfigEntry<bool> StartUnlocked;
    static readonly Random Rng = new();
    static int grantedThisScene;

    private void Awake()
    {
        Log = Logger;
        Chance = Config.Bind("Drop", "Chance", 0.4f, "Chance per nail hit to drop shards (0-1).");
        MinShards = Config.Bind("Drop", "MinShards", 10, "Minimum shards per drop.");
        MaxShards = Config.Bind("Drop", "MaxShards", 20, "Maximum shards per drop.");
        // shortcut: cap resets on scene change, not per fight; refine once the combat boundary is known.
        CapPerScene = Config.Bind("Drop", "CapPerScene", -1, "Max shards granted per scene (-1 = unlimited).");
        StartUnlocked = Config.Bind("Testing", "UnlockedAtStart", true, "Tool is owned from the start (testing; the quest will replace this).");

        Tool = NeedleforgePlugin.AddTool("Burin de recuperation", ToolItemType.Yellow,
            new LocalisedString { Key = "Burin_Tool", Sheet = $"Mods.{Id}" },
            new LocalisedString { Key = "Burin_ToolDesc", Sheet = $"Mods.{Id}" }, null);
        Tool.UnlockedAtStart = StartUnlocked.Value;

        SceneManager.activeSceneChanged += (_, _) => grantedThisScene = 0;
        new Harmony(Id).PatchAll();
        Logger.LogInfo($"{Name} {Version} loaded (chance={Chance.Value}, min={MinShards.Value}, max={MaxShards.Value}, cap={CapPerScene.Value})");
    }

    /// <summary>Called after a hero nail hit damaged an enemy.</summary>
    internal static void OnNailHit()
    {
        if (!Tool.IsEquipped) return;
        int cap = CapPerScene.Value < 0 ? -1 : Math.Max(0, CapPerScene.Value - grantedThisScene);
        int n = Roll.Shards(Rng, Chance.Value, MinShards.Value, MaxShards.Value, cap);
        if (n <= 0) return;
        grantedThisScene += n;
        CurrencyManager.AddShards(n);
        Log.LogInfo($"Shards +{n} (chance={Chance.Value}, min={MinShards.Value}, max={MaxShards.Value}, sceneTotal={grantedThisScene})");
    }
}

[HarmonyPatch(typeof(HealthManager), nameof(HealthManager.Hit))]
internal static class HitPatch
{
    static void Postfix(HitInstance hitInstance, IHitResponder.HitResponse __result)
    {
        if ((IHitResponder.Response)__result != IHitResponder.Response.DamageEnemy) return;
        if (hitInstance.AttackType != AttackTypes.Nail || !hitInstance.IsHeroDamage) return;
        Plugin.OnNailHit();
    }
}
