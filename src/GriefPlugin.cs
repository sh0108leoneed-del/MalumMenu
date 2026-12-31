using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace MalumMenu;

[BepInPlugin("venice.grieftools", "Venice Grief Tools", "1.0.0")]
[BepInProcess("Among Us.exe")]
public class GriefPlugin : BasePlugin
{
    public Harmony Harmony { get; } = new("venice.grieftools");

    public override void Load()
    {
        Harmony.PatchAll();
        AddComponent<GriefUI>();
    }
}

// MalumMenu の「ホスト限定」判定だけを true にすり替える。
// ゲーム本体の AmHost は触らないので、RPC は普通のクライアントとして飛ぶ。
[HarmonyPatch(typeof(Utils), "get_isHost")]
public static class Utils_isHost_Patch
{
    public static void Postfix(ref bool __result)
    {
        if (GriefCheats.hostBypass) __result = true;
    }
}
