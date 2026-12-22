using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace RecycleItem;

// Spike: logs FSMs of the quest NPCs. Deleted at the end of the quest plan.
[HarmonyPatch]
internal static class Recon
{
    static readonly string[] Keys = { "architect", "forge", "smith", "grindle", "toolmaster", "assistant", "daughter" };

    static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(PlayMakerFSM), "Awake") ?? AccessTools.Method(typeof(PlayMakerFSM), "Start");

    static void Postfix(PlayMakerFSM __instance)
    {
        string n = __instance.gameObject.name.ToLowerInvariant();
        if (!Keys.Any(n.Contains)) return;
        var states = string.Join(",", __instance.FsmStates.Select(s => s.Name));
        Plugin.Log.LogInfo($"[Recon] go='{__instance.gameObject.name}' fsm='{__instance.FsmName}' scene='{__instance.gameObject.scene.name}' states=[{states}]");
    }
}
