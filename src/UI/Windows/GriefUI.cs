using AmongUs.GameOptions;
using UnityEngine;

namespace MalumMenu;

public class GriefUI : MonoBehaviour
{
    public static bool visible;
    private static Rect _rect = new(30f, 30f, 450f, 680f);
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

        GUILayout.Label($"host: {(GriefCheats.RealHost ? "YES" : "no")}  ping: {Utils.GetPing()}ms");
        GUILayout.Label($"queued: {GriefCheats.QueueCount}  last: {GriefCheats.lastAction}");
        GUILayout.Label($"kick reason: {GriefCheats.kickReason}");
        GriefCheats.safeMode = GUILayout.Toggle(GriefCheats.safeMode, " Safe mode (0.3s spacing)");
        GriefCheats.hostBypass = GUILayout.Toggle(GriefCheats.hostBypass, " Bypass host checks (MalumMenu side)");
        if (GUILayout.Button("Clear queue")) GriefCheats.ClearQueue();

        GUILayout.Space(10);
        GUILayout.Label("REVIVE");
        if (GUILayout.Button("Revive me")) GriefCheats.ReviveSelf();
        if (GUILayout.Button("Revive me + call meeting")) GriefCheats.ReviveAndMeeting();
        if (GUILayout.Button("Revive everyone (local)")) GriefCheats.ReviveAll();

        GUILayout.Space(10);
        GUILayout.Label("GUARDIAN ANGEL");
        GriefCheats.invincibleSelf = GUILayout.Toggle(GriefCheats.invincibleSelf, " Shield me (local, no RPC)");
        GriefCheats.onlyWhenDead = GUILayout.Toggle(GriefCheats.onlyWhenDead, " Only protect while dead");
        GriefCheats.autoReprotect = GUILayout.Toggle(GriefCheats.autoReprotect, " Auto protect everyone every 3s");
        if (GUILayout.Button("Protect me (1 RPC)")) GriefCheats.Queue(() => GriefCheats.ProtectOne(PlayerControl.LocalPlayer));
        if (GUILayout.Button("Protect everyone (1 shot)")) GriefCheats.ProtectAll();
        if (GUILayout.Button("Clear all protection")) GriefCheats.ClearProtection();

        GUILayout.Space(10);
        GUILayout.Label("SPEED / FREEZE");
        GUILayout.Label($"speed {GriefCheats.speed:0.0}");
        GriefCheats.speed = GUILayout.HorizontalSlider(GriefCheats.speed, 0.5f, 8f);
        if (GUILayout.Button("Reset speed")) GriefCheats.speed = 2.5f;
        GriefCheats.freezeSelf = GUILayout.Toggle(GriefCheats.freezeSelf, " Freeze me");

        GUILayout.Space(10);
        GUILayout.Label("MEETINGS");
        if (GUILayout.Button("Skip meeting")) CheatToggles.skipMeeting = true;
        if (GUILayout.Button("Close meeting (local)")) CheatToggles.closeMeeting = true;
        if (GUILayout.Button("Eject random player")) GriefCheats.EjectRandom();
        GriefCheats.meetingSpam = GUILayout.Toggle(GriefCheats.meetingSpam, " Meeting spam");

        GUILayout.Space(10);
        GUILayout.Label("MURDER (後回し推奨)");
        if (GUILayout.Button("Kill everyone")) GriefCheats.KillEveryone();
        if (GUILayout.Button("Kill all crewmates")) GriefCheats.KillTeam(RoleTeamTypes.Crewmate);
        if (GUILayout.Button("Kill all impostors")) GriefCheats.KillTeam(RoleTeamTypes.Impostor);

        GUILayout.Space(10);
        GUILayout.Label("MOVEMENT / TASKS");
        if (GUILayout.Button("Snap to cursor")) GriefCheats.SnapToCursor();
        if (GUILayout.Button("Teleport everyone to me")) GriefCheats.TeleportAllToMe();
        if (GUILayout.Button("Complete my tasks")) GriefCheats.CompleteMyTasks();

        GUILayout.Space(10);
        GUILayout.Label("SABOTAGE");
        if (GUILayout.Button("Fix all sabotages")) GriefCheats.FixAllSabotage();
        if (GUILayout.Button("Break lights")) GriefCheats.BreakLights();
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
        GriefCheats.nameSpam = GUILayout.Toggle(GriefCheats.nameSpam, " Random name every 1s");

        GUILayout.Space(10);
        GUILayout.Label("PLAYERS");
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data) continue;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"<color=#{ColorUtility.ToHtmlStringRGB(p.Data.Color)}>{p.Data.PlayerName}</color>",
                GUILayout.Width(120f));
            if (GUILayout.Button("Rev", GUILayout.Width(42f))) { var t = p; GriefCheats.Queue(() => GriefCheats.ReviveOne(t)); }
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
