namespace MalumMenu;

[BepInEx.BepInPlugin("venice.grieftools", "Venice Grief Tools", "1.6.0")]
[BepInEx.BepInProcess("Among Us.exe")]
public class GriefPlugin : BepInEx.Unity.IL2CPP.BasePlugin
{
    public static BepInEx.Logging.ManualLogSource Log2;
    public HarmonyLib.Harmony Harmony { get; } = new("venice.grieftools");

    public override void Load()
    {
        Log2 = Log;

        try
        {
            Harmony.PatchAll();
            Log.LogInfo("GriefTools: PatchAll done");
        }
        catch (System.Exception e)
        {
            Log.LogError("GriefTools: PatchAll failed -> " + e.Message);
        }

        TryPatch("ShowCustom", typeof(KickPopupPatch), "Prefix", true);
        TryPatch("Show", typeof(KickPopupPatch2), "Prefix", false);

        AddComponent<GriefUI>();
        Log.LogInfo("GriefTools: UI added");
    }

    private void TryPatch(string methodName, System.Type patchType, string patchMethod, bool wantsStringArg)
    {
        try
        {
            var methods = HarmonyLib.AccessTools.GetDeclaredMethods(typeof(DisconnectPopup));

            var target = System.Linq.Enumerable.FirstOrDefault(methods, m =>
            {
                if (m.Name != methodName) return false;
                var ps = m.GetParameters();
                if (wantsStringArg) return ps.Length == 1 && ps[0].ParameterType == typeof(string);
                return ps.Length == 0;
            });

            if (target == null)
            {
                Log.LogWarning("GriefTools: " + methodName + " not found");
                return;
            }

            Harmony.Patch(target, prefix: new HarmonyLib.HarmonyMethod(patchType, patchMethod));
            Log.LogInfo("GriefTools: kick log on " + target);
        }
        catch (System.Exception e)
        {
            Log.LogWarning("GriefTools: kick log failed -> " + e.Message);
        }
    }
}

public static class KickPopupPatch
{
    public static void Prefix(string __0)
    {
        try
        {
            GriefCheats.kickReason = __0;
            GriefPlugin.Log2?.LogWarning("[KICK] " + __0);
        }
        catch { }
    }
}

public static class KickPopupPatch2
{
    public static void Prefix()
    {
        try
        {
            var inst = UnityEngine.Object.FindObjectOfType<DisconnectPopup>();
            if (!inst) { GriefCheats.kickReason = "(popup not found)"; return; }

            var sb = new System.Text.StringBuilder();

            foreach (var c in inst.GetComponentsInChildren<TMPro.TMP_Text>(true))
                if (c && !string.IsNullOrEmpty(c.text)) sb.Append(c.text).Append(" | ");

            foreach (var f in inst.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            {
                if (f.FieldType != typeof(string)) continue;
                var v = f.GetValue(inst) as string;
                if (!string.IsNullOrEmpty(v)) sb.Append(f.Name).Append('=').Append(v).Append(" | ");
            }

            GriefCheats.kickReason = sb.Length > 0 ? sb.ToString() : "(empty)";
            GriefPlugin.Log2?.LogWarning("[KICK] " + GriefCheats.kickReason);
        }
        catch (System.Exception e)
        {
            GriefCheats.kickReason = "read failed: " + e.Message;
        }
    }
}

[HarmonyLib.HarmonyPatch(typeof(Utils), "get_isHost")]
public static class Utils_isHost_Patch
{
    public static void Postfix(ref bool __result)
    {
        if (GriefCheats.hostBypass) __result = true;
    }
}

[HarmonyLib.HarmonyPatch(typeof(PlayerControl), "SetKillTimer")]
public static class PlayerControl_SetKillTimer_Patch
{
    public static void Prefix(PlayerControl __instance, ref float time)
    {
        if (!GriefCheats.hostBypass || !CheatToggles.noKillCd) return;
        if (!__instance.AmOwner) return;
        time = 0f;
    }
}
