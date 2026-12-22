using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Needleforge;
using Needleforge.Data;
using TeamCherry.Localization;
using UnityEngine;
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
    internal static ConfigEntry<int> MinShards, MaxShards, CapPerScene, PilfererHp, GrindlePrice;
    internal static ConfigEntry<bool> StartUnlocked, DebugKeys;
    static readonly System.Random Rng = new();
    static int grantedThisScene;

    /// <summary>The cast matters: HeroController hides "transform" with a private field, unreadable at runtime.</summary>
    internal static Transform Hero => HeroController.instance ? ((Component)HeroController.instance).transform : null;

    private void Awake()
    {
        Log = Logger;
        Chance = Config.Bind("Drop", "Chance", 0.4f, "Chance per nail hit to drop shards (0-1).");
        MinShards = Config.Bind("Drop", "MinShards", 10, "Minimum shards per drop.");
        MaxShards = Config.Bind("Drop", "MaxShards", 20, "Maximum shards per drop.");
        // shortcut: cap resets on scene change, not per fight; refine once the combat boundary is known.
        CapPerScene = Config.Bind("Drop", "CapPerScene", -1, "Max shards granted per scene (-1 = unlimited).");
        StartUnlocked = Config.Bind("Testing", "UnlockedAtStart", false, "Tool is owned from the start, without doing the quest.");
        DebugKeys = Config.Bind("Testing", "DebugKeys", true, "F9 spawns the pilferer next to the hero, F10 moves the quest to its next step.");
        PilfererHp = Config.Bind("Quest", "PilfererHp", 900, "Health of the pilferer.");
        GrindlePrice = Config.Bind("Quest", "GrindlePrice", 60, "Rosaries Grindle asks for.");

        Tool = NeedleforgePlugin.AddTool("Burin de recuperation", ToolItemType.Yellow,
            new LocalisedString { Key = "Burin_Tool", Sheet = $"Mods.{Id}" },
            new LocalisedString { Key = "Burin_ToolDesc", Sheet = $"Mods.{Id}" }, null);
        Tool.UnlockedAtStart = StartUnlocked.Value;

        SceneManager.activeSceneChanged += (_, scene) =>
        {
            grantedThisScene = 0;
            StartCoroutine(Quest.OnScene(scene.name));
        };
        new Harmony(Id).PatchAll();
        Logger.LogInfo($"{Name} {Version} loaded (chance={Chance.Value}, min={MinShards.Value}, max={MaxShards.Value}, cap={CapPerScene.Value})");
    }

    private void Update()
    {
        if (!DebugKeys.Value || !Hero) return;
        if (UnityInput.Current.GetKeyDown(KeyCode.F9))
            StartCoroutine(Pilferer.Spawn(Hero.position + new Vector3(4f * -Mathf.Sign(Hero.localScale.x), 1f)));
        if (UnityInput.Current.GetKeyDown(KeyCode.F10))
            Quest.Step = Quest.Step == QuestStep.Done ? QuestStep.NotStarted : Quest.Step + 1;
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
