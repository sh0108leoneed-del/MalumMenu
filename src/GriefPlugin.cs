using System;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace MalumMenu;

[BepInPlugin("venice.grieftools", "Venice Grief Tools", "1.2.0")]
[BepInProcess("Among Us.exe")]
public class GriefPlugin : BasePlugin
{
    public static ManualLogSource Log2;
    public Harmony Harmony { get; } = new("venice.grieftools");

    public override void Load()
    {
        Log2 = Log;

        try
        {
            Harmony.PatchAll();
            Log.LogInfo("GriefTools: PatchAll done");
        }
        catch (Exception e)
        {
            Log.LogError("GriefTools: PatchAll failed -> " + e.Message);
        }

        TryPatch("ShowCustom", typeof(KickLogPatch), nameof(KickLogPatch.Prefix));
        TryPatch("Show", typeof(KickLogPatch2), nameof(KickLogPatch2.Prefix));

        AddComponent<GriefUI>();
        Log.LogInfo("GriefTools: UI added");
    }

    private void TryPatch(string methodName, Type patchType, string patchMethod)
    {
        try
        {
            var target = AccessTools.GetDeclaredMethods(typeof(DisconnectPopup))
                .FirstOrDefault(m => m.Name == methodName && m.GetParameters().Length == (methodName == "Show" ? 0 : 1));

            if (target == null)
            {
                Log.LogWarning("GriefTools: " + methodName + " not found");
                return;
            }

            Harmony.Patch(target, prefix: new HarmonyMethod(patchType, patchMethod));
            Log.LogInfo("GriefTools: kick log on " + target);
        }
        catch (Exception e)
        {
            Log.LogWarning("GriefTools: kick log failed -> " + e.Message);
        }
    }
}

[HarmonyPatch(typeof(Utils), "get_isHost")]
public static class Utils_isHost_Patch
{
    public static void Postfix(ref bool __result)
    {
        if (GriefCheats.hostBypass) __result = true;
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.SetKillTimer))]
public static class PlayerControl_SetKillTimer_Patch
{
    public static void Prefix(PlayerControl __instance, ref float time)
    {
        if (GriefCheats.hostBypass || !CheatToggles.noKillCd) return;
        if (!__instance.AmOwner) return;
        time = 0f;
    }
}
