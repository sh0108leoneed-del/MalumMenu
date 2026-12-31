using HarmonyLib;

namespace MalumMenu;

// キック理由を画面とログに残す（原因特定用）
[HarmonyPatch(typeof(DisconnectPopup), nameof(DisconnectPopup.Show))]
public static class DisconnectPopup_Show_Patch
{
    public static void Prefix(string text)
    {
        try
        {
            GriefCheats.kickReason = text;
            MalumMenu.Log.LogWarning("[KICK] " + text);
        }
        catch { }
    }
}
