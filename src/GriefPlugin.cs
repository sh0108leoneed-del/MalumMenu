using System;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace MalumMenu;

[BepInPlugin("venice.grieftools", "Venice Grief Tools", "1.0.0")]
[BepInProcess("Among Us.exe")]
public class GriefPlugin : BasePlugin
{
    public static ManualLogSource Log2;
    public Harmony Harmony { get; } = new("venice.grieftools");

    public override void Load()
    {
        Log2 = Log;

        // 失敗しても UI は出す（本体を道連れにしない）
        try
        {
            Harmony.PatchAll();
            Log.LogInfo("GriefTools: PatchAll done");
        }
        catch (Exception e)
        {
            Log.LogError("GriefTools: PatchAll failed -> " + e.Message);
        }

        TryPatchKickLog();

        AddComponent<GriefUI>();
        Log.LogInfo("GriefTools: UI added");
    }

    private void TryPatchKickLog()
    {
        try
        {
            var target = AccessTools.GetDeclaredMethods(typeof(DisconnectPopup))
                .FirstOrDefault(m => m.Name == "Show");

            if (target == null)
            {
                Log.LogWarning("GriefTools: DisconnectPopup.Show not found");
                return;
            }

            Harmony.Patch(target,
                prefix: new HarmonyMethod(typeof(KickLogPatch), nameof(KickLogPatch.Prefix)));

            Log.LogInfo("GriefTools: kick log attached to " + target);
        }
        catch (Exception e)
        {
            Log.LogWarning("GriefTools: kick log failed -> " + e.Message);
        }
    }
}

// MalumMenu のホスト判定だけ true にすり替える（ゲーム本体の AmHost は触らない）
[HarmonyPatch(typeof(Utils), "get_isHost")]
public static class Utils_isHost_Patch
{
    public static void Postfix(ref bool __result)
    {
        if (GriefCheats.hostBypass) __result = true;
    }
}
