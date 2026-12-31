using AmongUs.GameOptions;
using UnityEngine;

namespace MalumMenu;

public class GriefUI : MonoBehaviour
{
    public static bool visible;
    private static Rect _rect = new(30f, 30f, 450f, 690f);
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

        GUILayout.Label($"host:{GriefCheats.RealHost} ping:{Utils.GetPing()} fps:{Utils.GetFps()} q:{GriefCheats.QueueCount}");
        GUILayout.Label($"last: {GriefCheats.lastAction}");
        GUILayout.Label($"kick: {GriefCheats.kickReason}");
        GriefCheats.safeMode = GUILayout.Toggle(GriefCheats.safeMode, " Safe mode (0.5s spacing)");
        GriefCheats.hostBypass = GUILayout.Toggle(GriefCheats.hostBypass, " Bypass host checks");
        if (GUILayout.Button("Clear queue")) GriefCheats.ClearQueue();

        GUILayout.Space(8);
        GUILayout.Label("--- LOCAL ONLY (RPCなし・絶対に蹴られない) ---");
        GUILayout.Label($"speed {GriefCheats.speed:0.0} / ghost {GriefCheats.ghostSpeed:0.0}");
        GriefCheats.speed = GUILayout.HorizontalSlider(GriefCheats.speed, 0.5f, 8f);
        GriefCheats.ghostSpeed = GUILayout.HorizontalSlider(GriefCheats.ghostSpeed, 0.5f, 10f);
        if (GUILayout.Button("Reset speed")) { GriefCheats.speed = 2.5f; GriefCheats.ghostSpeed = 3f; }
        GriefCheats.freezeSelf = GUILayout.Toggle(GriefCheats.freezeSelf, " Freeze me");
        if (GUILayout.Button("Revive me (local only)")) GriefCheats.ReviveSelf();
        if (GUILayout.Button("Revive me + call meeting")) GriefCheats.ReviveSelfAndMeeting();

        GUILayout.Space(8);
        GUILayout.Label("--- RPC ---");
        GUILayout.Label("GUARDIAN ANGEL");
        GriefCheats.onlyWhenDead = GUILayout.Toggle(GriefCheats.onlyWhenDead, " Only while dead");
        GriefCheats.autoReprotect = GUILayout.Toggle(GriefCheats.autoReprotect, " Auto protect all (4s)");
        if (GUILayout.Button("Protect me (1 RPC)")) GriefCheats.Queue(() => GriefCheats.ProtectOne(PlayerControl.LocalPlayer));
        if (GUILayout.Button("Protect everyone")) GriefCheats.ProtectAll();
        if (GUILayout.Button("Clear protection")) GriefCheats.ClearProtection();

        GUILayout.Space(8);
        GUILayout.Label("MURDER");
        if (GUILayout.Button("Kill 1 (pick below)")) { }
        if (GUILayout.Button("Kill everyone")) GriefCheats.KillEveryone();
        if (GUILayout.Button("Kill all crewmates")) GriefCheats.KillTeam(RoleTeamTypes.Crewmate);
        if (GUILayout.Button("Kill all impostors")) GriefCheats.KillTeam(RoleTeamTypes.Impostor);

        GUILayout.Space(8);
        GUILayout.Label("MEETING");
        if (GUILayout.Button("Skip meeting")) CheatToggles.skipMeeting = true;
        if (GUILayout.Button("Close meeting (local)")) CheatToggles.closeMeeting = true;
        if (GUILayout.Button("Eject random")) GriefCheats.EjectRandom();
        GriefCheats.meetingSpam = GUILayout.Toggle(GriefCheats.meetingSpam, " Meeting spam");

        GUILayout.Space(8);
        GUILayout.Label("MOVE / TASK / SABOTAGE");
        if (GUILayout.Button("Snap to cursor")) GriefCheats.SnapToCursor();
        if (GUILayout.Button("Teleport everyone to me")) GriefCheats.TeleportAllToMe();
        if (GUILayout.Button("Complete my tasks")) GriefCheats.CompleteMyTasks();
        if (GUILayout.Button("Fix all sabotages")) GriefCheats.FixAllSabotage();
        if (GUILayout.Button("Break lights")) GriefCheats.BreakLights();
        GriefCheats.doorSpam = GUILayout.Toggle(GriefCheats.doorSpam, " Door spam");

        GUILayout.Space(8);
        GUILayout.Label("OVERLOAD");
        GUILayout.Label($"strength {GriefCheats.overloadStrength}");
        GriefCheats.overloadStrength = (int)GUILayout.HorizontalSlider(GriefCheats.overloadStrength, 50f, 2000f);
        if (GUILayout.Button("Fire overload")) GriefCheats.OverloadNow();

        GUILayout.Space(8);
        GUILayout.Label("NAME");
        _nameBuf = GUILayout.TextField(_nameBuf, 60);
        if (GUILayout.Button("Apply name")) GriefCheats.customName = _nameBuf;
        GriefCheats.nameSpam = GUILayout.Toggle(GriefCheats.nameSpam, " Random name 1.5s");

        GUILayout.Space(8);
        GUILayout.Label("PLAYERS");
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data) continue;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"<color=#{ColorUtility.ToHtmlStringRGB(p.Data.Color)}>{p.Data.PlayerName}</color>", GUILayout.Width(120f));
            if (GUILayout.Button("Rev", GUILayout.Width(42f))) { var t = p; GriefCheats.Queue(() => GriefCheats.ReviveLocal()); }
            if (GUILayout.Button("Kill", GUILayout.Width(42f))) { var t = p; GriefCheats.Queue(() => GriefCheats.KillOne(t)); }
            if (GUILayout.Button("Shield", GUILayout.Width(52f))) { var t = p; GriefCheats.Queue(() => GriefCheats.ProtectOne(t)); }
            if (GUILayout.Button("TP", GUILayout.Width(34f))) { var t = p; GriefCheats.Queue(() => GriefCheats.TeleportTo(t)); }
            if (GUILayout.Button("Eject", GUILayout.Width(46f))) GriefCheats.Eject(p);
            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();
        GUI.DragWindow();
    }
}
