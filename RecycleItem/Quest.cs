using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using TeamCherry.Localization;
using UnityEngine;

namespace RecycleItem;

/// <summary>Quest state (stored in the game's save), what each NPC says, and what each scene needs.</summary>
internal static class Quest
{
    // A made-up scene name: the game keeps the entry in the save and ignores it if the mod is removed.
    const string SaveScene = "RecycleItem", SaveId = "QuestStep";

    internal static QuestStep Step
    {
        get => QuestProgress.Parse(SceneData.instance.PersistentInts.GetValueOrDefault(SaveScene, SaveId));
        set
        {
            Plugin.Log.LogInfo($"Quest: {Step} -> {value}");
            SceneData.instance.PersistentInts.SetValue(new PersistentItemData<int> { SceneName = SaveScene, ID = SaveId, Value = (int)value });
        }
    }

    internal static bool Advance(QuestStep from)
    {
        var next = QuestProgress.Advance(Step, from);
        if (next == Step) return false;
        Step = next;
        return true;
    }

    internal static LocalisedString Text(string key) => new() { Sheet = $"Mods.{Plugin.Id}", Key = key };

    internal static void ShowMessage(string key)
    {
        var message = new UIMsgDisplay
        {
            Name = Text(key), Icon = Plugin.Tool.Item.GetInventorySprite(ToolItem.IconVariants.Default), IconScale = 1f,
        };
        // By reflection: the second parameter's type differs between the reference assemblies (1.0.30000) and game 1.1.
        AccessTools.GetDeclaredMethods(typeof(CollectableUIMsg))
            .First(m => m.Name == "Spawn" && m.GetParameters().Length == 3)
            .Invoke(null, new object[] { message, null, false });
    }

    /// <summary>Also called on scene load, so quitting during the last dialogue cannot lose the reward.</summary>
    internal static void GiveReward()
    {
        if (Step == QuestStep.Done && Plugin.Tool.Item && !Plugin.Tool.Item.IsUnlocked) Plugin.Tool.Item.Unlock();
    }

    internal static IEnumerator OnScene(string scene)
    {
        yield return new WaitUntil(() => HeroController.instance && GameManager.instance && !GameManager.instance.IsInSceneTransition);
        if (GameManager.instance.sceneName != scene) yield break;
        GiveReward();
        if (scene == "Under_17" && PlayerData.instance.ArchitectLeft) ArchitectNote.Place();
        // Next to the fallen golem, on the game's own hero respawn point.
        if (scene == "Bone_East_08" && Step == QuestStep.GrindleMet && PlayerData.instance.defeatedSongGolem)
            yield return Pilferer.Spawn(new Vector2(80.3f, 9.5f));
    }

    /// <summary>The quest line this NPC has to say now, or null to leave the vanilla dialogue alone.</summary>
    static string LineFor(PlayMakerNPC npc)
    {
        var pd = PlayerData.instance;
        return (npc.gameObject.scene.name, npc.name, Step) switch
        {
            // The vanilla introductions always come first.
            ("Under_17", "Architect NPC", QuestStep.NotStarted) when pd.MetArchitect => "Architect_Quest_Start",
            ("Under_17", "Architect NPC", QuestStep.LootTaken) => "Architect_Quest_End",
            ("Room_Forge", "Talk Prompt", QuestStep.ArchitectMet) when pd.MetForgeDaughter => "Forge_Quest",
            ("Room_Forge", "Forge Worker", QuestStep.ForgeMet) => "Assistant_Quest",
            ("Coral_42", "Thief NPC Shop", QuestStep.AssistantMet) when pd.SeenGrindleShop => "Grindle_Quest_Before",
            _ => null,
        };
    }

    /// <summary>NPC currently speaking a quest line: its own FSM must not hear about it.</summary>
    static PlayMakerNPC speaker;

    static readonly Action<PlayMakerNPC> DisableInteraction =
        AccessTools.MethodDelegate<Action<PlayMakerNPC>>(AccessTools.Method(typeof(InteractableBase), "DisableInteraction"));

    static bool TrySpeak(PlayMakerNPC npc)
    {
        string line = LineFor(npc);
        if (line == null) return false;
        var step = Step;
        speaker = npc;
        DisableInteraction(npc);
        AccessTools.PropertySetter(typeof(PlayMakerNPC), nameof(PlayMakerNPC.IsRunningDialogue)).Invoke(npc, new object[] { true });
        if (line == "Grindle_Quest_Before") Say(npc, line, () => AskGrindlePrice(npc));
        else Say(npc, line, () => { Advance(step); End(npc); });
        return true;
    }

    static void Say(PlayMakerNPC npc, string key, Action onEnd) =>
        DialogueBox.StartConversation(Text(key), npc, false, DialogueBox.DisplayOptions.Default, onEnd);

    static void End(PlayMakerNPC npc) => npc.CloseDialogueBox(returnControl: true, returnHud: true, () => { speaker = null; GiveReward(); });

    static void AskGrindlePrice(PlayMakerNPC npc) => DialogueYesNoBox.Open(
        // Advance as soon as he is paid: leaving during his answer must not cost the rosaries for nothing.
        () => { Advance(QuestStep.AssistantMet); Say(npc, "Grindle_Quest_After", () => End(npc)); },
        () => End(npc),
        returnHud: false, Text("Grindle_Quest_Pay"), CurrencyType.Money, Plugin.GrindlePrice.Value);

    [HarmonyPatch(typeof(PlayMakerNPC), "OnStartDialogue")]
    static class StartPatch { static bool Prefix(PlayMakerNPC __instance) => !TrySpeak(__instance); }

    [HarmonyPatch(typeof(PlayMakerNPC), "OnNewLineStarted")]
    static class LinePatch { static bool Prefix(PlayMakerNPC __instance) => !speaker || __instance != speaker; }

    [HarmonyPatch(typeof(PlayMakerNPC), nameof(PlayMakerNPC.OnDialogueBoxEnded))]
    static class BoxEndPatch { static bool Prefix(PlayMakerNPC __instance) => !speaker || __instance != speaker; }
}

/// <summary>The Architect's workbench once she is gone: her note starts the quest, and the tools are laid down there at the end.</summary>
internal class ArchitectNote : NPCControlBase
{
    internal static void Place()
    {
        var go = new GameObject("Architect Note") { layer = (int)GlobalEnums.PhysLayers.HERO_DETECTOR };
        go.SetActive(false);
        go.transform.position = new Vector3(79f, 23.4f, 0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(2f, 2f);
        var marker = new GameObject("Prompt Marker").transform;
        marker.SetParent(go.transform, false);
        marker.localPosition = new Vector3(0f, 2f, 0f);
        var note = go.AddComponent<ArchitectNote>();
        note.PromptMarker = marker;
        note.TargetDistance = 0f;
        go.SetActive(true);
        // The label is only settable once the base class has converted its old default.
        note.InteractLabel = PromptLabels.Inspect;
    }

    // "public": the reference assemblies are publicized.
    public override void OnStartDialogue()
    {
        DisableInteraction();
        bool returning = Quest.Step == QuestStep.LootTaken;
        DialogueBox.StartConversation(Quest.Text(returning ? "Architect_Bench_End" : "Architect_Note_Dead"), this, false,
            DialogueBox.DisplayOptions.Default, () => Quest.Advance(returning ? QuestStep.LootTaken : QuestStep.NotStarted));
    }

    public override void OnEndDialogue()
    {
        EnableInteraction();
        Quest.GiveReward();
    }
}
