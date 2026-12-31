using AmongUs.GameOptions;
using UnityEngine;

namespace MalumMenu;

public class GriefUI : MonoBehaviour
{
    public static bool visible;
    private static Rect _rect = new(20f, 20f, 470f, 700f);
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
        if (GUILayout.Button("Copy kick reason")) GUIUtility.systemCopyBuffer = GriefCheats.kickReason;
        GriefCheats.safeMode = GUILayout.Toggle(GriefCheats.safeMode, " Safe mode (0.5s spacing)");
        GriefCheats.hostBypass = GUILayout.Toggle(GriefCheats.hostBypass, " Bypass host checks");
        if (GUILayout.Button("PANIC (all off + clear queue)")) GriefCheats.Panic();

        GUILayout.Space(8);
        GUILayout.Label("=== LOCAL (RPCなし) ===");
        GUILayout.Label($"speed {GriefCheats.speed:0.0} / ghost {GriefCheats.ghostSpeed:0.0}");
        GriefCheats.speed = GUILayout.HorizontalSlider(GriefCheats.speed, 0.5f, 8f);
        GriefCheats.ghostSpeed = GUILayout.HorizontalSlider(GriefCheats.ghostSpeed, 0.5f, 10f);
        GriefCheats.noclip = GUILayout.Toggle(GriefCheats.noclip, " NoClip (wall through)");
        GriefCheats.freezeSelf = GUILayout.Toggle(GriefCheats.freezeSelf, " Freeze me");
        GriefCheats.zoomEnabled = GUILayout.Toggle(GriefCheats.zoomEnabled, " Zoom");
        GUILayout.Label($"zoom {GriefCheats.zoom:0.0}");
        GriefCheats.zoom = GUILayout.HorizontalSlider(GriefCheats.zoom, 1f, 14f);
        GriefCheats.showRoles = GUILayout.Toggle(GriefCheats.showRoles, " Show all roles");
        if (GUILayout.Button("Revive me (local only)")) GriefCheats.ReviveSelf();
        if (GUILayout.Button("Revive me + call meeting")) GriefCheats.ReviveSelfAndMeeting();

        GUILayout.Space(8);
        GUILayout.Label("=== RPC (軽い) ===");
        GUILayout.Label("GUARDIAN ANGEL");
        GriefCheats.onlyWhenDead = GUILayout.Toggle(GriefCheats.onlyWhenDead, " Only while dead");
        GriefCheats.autoReprotect = GUILayout.Toggle(GriefCheats.autoReprotect, " Auto protect all (4s)");
        if (GUILayout.Button("Protect me (1 RPC)")) GriefCheats.Queue(() => GriefCheats.ProtectOne(PlayerControl.LocalPlayer));
        if (GUILayout.Button("Protect everyone")) GriefCheats.ProtectAll();
        if (GUILayout.Button("Clear protection")) GriefCheats.ClearProtection();

        GUILayout.Space(8);
        GUILayout.Label("MEETING / REPORT");
        if (GUILayout.Button("Call meeting")) GriefCheats.Queue(() => { try { PlayerControl.LocalPlayer.CmdReportDeadBody(null); } catch { } });
        if (GUILayout.Button("Report any body")) GriefCheats.ReportAnyBody();
        if (GUILayout.Button("Skip meeting")) CheatToggles.skipMeeting = true;
        if (GUILayout.Button("Close meeting (local)")) CheatToggles.closeMeeting = true;
        if (GUILayout.Button("Eject random")) GriefCheats.EjectRandom();

        GUILayout.Space(8);
        GUILayout.Label("MOVE / TASK");
        if (GUILayout.Button("Snap to cursor")) GriefCheats.SnapToCursor();
        if (GUILayout.Button("Teleport everyone to me")) GriefCheats.TeleportAllToMe();
        if (GUILayout.Button("Complete my tasks")) GriefCheats.CompleteMyTasks();

        GUILayout.Space(8);
        GUILayout.Label("CHAT");
        GriefCheats.chatMessage = GUILayout.TextField(GriefCheats.chatMessage, 120);
        if (GUILayout.Button("Send chat")) GriefCheats.SendChat(GriefCheats.chatMessage);
        GriefCheats.chatSpam = GUILayout.Toggle(GriefCheats.chatSpam, " Chat spam");

        GUILayout.Space(8);
        GUILayout.Label("NAME");
        _nameBuf = GUILayout.TextField(_nameBuf, 60);
        if (GUILayout.Button("Apply name")) GriefCheats.customName = _nameBuf;
        if (GUILayout.Button("Random name once")) GriefCheats.Queue(() => { try { PlayerControl.LocalPlayer.RpcSetName(Utils.GetRandomName()); } catch { } });
        GriefCheats.nameSpam = GUILayout.Toggle(GriefCheats.nameSpam, " Random name 1.5s");

        GUILayout.Space(8);
        GUILayout.Label("=== HEAVY (蹴られやすい) ===");
        if (GUILayout.Button("Kill everyone")) GriefCheats.KillEveryone();
        if (GUILayout.Button("Kill all crewmates")) GriefCheats.KillTeam(RoleTeamTypes.Crewmate);
        if (GUILayout.Button("Kill all impostors")) GriefCheats.KillTeam(RoleTeamTypes.Impostor);
        if (GUILayout.Button("Fix all sabotages")) GriefCheats.FixAllSabotage();
        if (GUILayout.Button("Break lights")) GriefCheats.BreakLights();
        if (GUILayout.Button("Mushroom mixup")) GriefCheats.Mixup();
        if (GUILayout.Button("Kick everyone from vents")) GriefCheats.KickVents();
        GriefCheats.doorSpam = GUILayout.Toggle(GriefCheats.doorSpam, " Door spam");
        GriefCheats.meetingSpam = GUILayout.Toggle(GriefCheats.meetingSpam, " Meeting spam");
        GUILayout.Label($"interval {GriefCheats.spamInterval:0.0}s");
        GriefCheats.spamInterval = GUILayout.HorizontalSlider(GriefCheats.spamInterval, 1f, 8f);
        GUILayout.Label($"overload {GriefCheats.overloadStrength}");
        GriefCheats.overloadStrength = (int)GUILayout.HorizontalSlider(GriefCheats.overloadStrength, 50f, 2000f);
        if (GUILayout.Button("Fire overload")) GriefCheats.OverloadNow();

        GUILayout.Space(8);
        GUILayout.Label("=== PLAYERS ===");
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data) continue;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"<color=#{ColorUtility.ToHtmlStringRGB(p.Data.Color)}>{p.Data.PlayerName}</color>", GUILayout.Width(110f));
            GUILayout.Label(GriefCheats.showRoles ? GriefCheats.RoleText(p.Data) : "", GUILayout.Width(70f));
            GUILayout.Label(p.Data.IsDead ? "DEAD" : "alive", GUILayout.Width(42f));
            if (GUILayout.Button("K", GUILayout.Width(24f))) { var t = p; GriefCheats.Queue(() => GriefCheats.KillOne(t)); }
            if (GUILayout.Button("S", GUILayout.Width(24f))) { var t = p; GriefCheats.Queue(() => GriefCheats.ProtectOne(t)); }
            if (GUILayout.Button("T", GUILayout.Width(24f))) { var t = p; GriefCheats.Queue(() => GriefCheats.TeleportTo(t)); }
            if (GUILayout.Button("R", GUILayout.Width(24f))) { var t = p; GriefCheats.ReportBody(t); }
            if (GUILayout.Button("E", GUILayout.Width(24f))) GriefCheats.Eject(p);
            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();
        GUI.DragWindow();
    }
}
