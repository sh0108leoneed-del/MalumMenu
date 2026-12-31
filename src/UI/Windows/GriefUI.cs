using AmongUs.GameOptions;
using UnityEngine;

namespace MalumMenu;

public class GriefUI : MonoBehaviour
{
    public static bool visible;
    private static Rect _rect = new(40f, 40f, 440f, 650f);
    private Vector2 _scroll;
    private string _nameBuf = "";

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F7)) visible = !visible;
        GriefCheats.Tick();
    }

    private void OnGUI()
    {
        if (!visible || MalumMenu.isPanicked) return;
        UIHelpers.ApplyUIColor();
        _rect = GUI.Window(12345, _rect, (GUI.WindowFunction)Draw, "Venice Grief Tools (F7)");
    }

    private void Draw(int id)
    {
        _scroll = GUILayout.BeginScrollView(_scroll);

        GUILayout.Label("HOST BYPASS");
        GriefCheats.hostBypass = GUILayout.Toggle(GriefCheats.hostBypass, " Bypass host checks");
        GUILayout.Label("切り分け中はOFFのままでも下の機能は動きます。");

        GUILayout.Space(6);
        GUILayout.Label("STATUS");
        GriefCheats.safeMode = GUILayout.Toggle(GriefCheats.safeMode, " Safe mode (0.3s spacing)");
        GUILayout.Label($"queued {GriefCheats.QueueCount} / ping {Utils.GetPing()}ms / last {GriefCheats.lastAction}");

        GUILayout.Space(10);
        GUILayout.Label("GUARDIAN ANGEL (alive / no role)");
        GriefCheats.localShieldVisual = GUILayout.Toggle(GriefCheats.localShieldVisual, " Show shield on myself (local only)");
        GriefCheats.autoReprotect = GUILayout.Toggle(GriefCheats.autoReprotect, " Auto re-protect every 3s");
        if (GUILayout.Button("Protect myself (1 shot)")) GriefCheats.Queue(() => GriefCheats.ProtectOne(PlayerControl.LocalPlayer));
        if (GUILayout.Button("Protect everyone (1 shot)")) GriefCheats.ProtectAll();
        if (GUILayout.Button("Clear all protection")) GriefCheats.ClearProtection();

        GUILayout.Space(10);
        GUILayout.Label("MEETINGS");
        if (GUILayout.Button("Skip meeting")) CheatToggles.skipMeeting = true;
        if (GUILayout.Button("Close meeting (local)")) CheatToggles.closeMeeting = true;
        if (GUILayout.Button("Eject random player")) GriefCheats.EjectRandom();
        GriefCheats.meetingSpam = GUILayout.Toggle(GriefCheats.meetingSpam, " Meeting spam");
        GUILayout.Label($"interval {GriefCheats.spamInterval:0.0}s");
        GriefCheats.spamInterval = GUILayout.HorizontalSlider(GriefCheats.spamInterval, 1f, 6f);

        GUILayout.Space(10);
        GUILayout.Label("MURDER");
        if (GUILayout.Button("Kill everyone")) GriefCheats.KillEveryone();
        if (GUILayout.Button("Kill all crewmates")) GriefCheats.KillTeam(RoleTeamTypes.Crewmate);
        if (GUILayout.Button("Kill all impostors")) GriefCheats.KillTeam(RoleTeamTypes.Impostor);

        GUILayout.Space(10);
        GUILayout.Label("MOVEMENT");
        if (GUILayout.Button("Teleport everyone to me")) GriefCheats.TeleportAllToMe();

        GUILayout.Space(10);
        GUILayout.Label("SABOTAGE");
        if (GUILayout.Button("Fix all sabotages")) GriefCheats.FixAllSabotage();
        if (GUILayout.Button("Break lights (unfixable)")) GriefCheats.BreakLights();
        GriefCheats.doorSpam = GUILayout.Toggle(GriefCheats.doorSpam, " Door spam");

        GUILayout.Space(10);
        GUILayout.Label("OVERLOAD");
        GUILayout.Label($"strength {GriefCheats.overloadStrength}");
        GriefCheats.overloadStrength = (int)GUILayout.HorizontalSlider(GriefCheats.overloadStrength, 50f, 2000f);
        if (GUILayout.Button("Fire overload")) GriefCheats.OverloadNow();

        GUILayout.Space(10);
        GUILayout.Label("NAME");
        _nameBuf = GUILayout.TextField(_nameBuf, 60);
        if (GUILayout.Button("Apply name")) GriefCheats.customName = _nameBuf;

        GUILayout.Space(10);
        GUILayout.Label("PLAYERS");
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data) continue;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"<color=#{ColorUtility.ToHtmlStringRGB(p.Data.Color)}>{p.Data.PlayerName}</color>",
                GUILayout.Width(130f));
            if (GUILayout.Button("Kill", GUILayout.Width(46f))) { var t = p; GriefCheats.Queue(() => GriefCheats.KillOne(t)); }
            if (GUILayout.Button("Protect", GUILayout.Width(56f))) { var t = p; GriefCheats.Queue(() => GriefCheats.ProtectOne(t)); }
            if (GUILayout.Button("TP", GUILayout.Width(38f))) { var t = p; GriefCheats.Queue(() => GriefCheats.TeleportTo(t)); }
            if (GUILayout.Button("Eject", GUILayout.Width(50f))) GriefCheats.Eject(p);
            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();
        GUI.DragWindow();
    }
}
