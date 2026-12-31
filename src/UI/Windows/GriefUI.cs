namespace MalumMenu;

public class GriefUI : UnityEngine.MonoBehaviour
{
    public static bool visible;
    private static UnityEngine.Rect _rect = new(20f, 20f, 470f, 700f);
    private UnityEngine.Vector2 _scroll;
    private string _nameBuf = "";

    private void Update()
    {
        if (UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.F7)) visible = !visible;
        GriefCheats.Tick();
    }

    private void OnGUI()
    {
        if (!visible || MalumMenu.isPanicked) return;
        UIHelpers.ApplyUIColor();
        _rect = UnityEngine.GUI.Window(12345, _rect, (UnityEngine.GUI.WindowFunction)Draw, "Venice Grief Tools (F7)");
    }

    private void Draw(int id)
    {
        _scroll = UnityEngine.GUILayout.BeginScrollView(_scroll);

        UnityEngine.GUILayout.Label($"host:{GriefCheats.RealHost} ping:{Utils.GetPing()} fps:{Utils.GetFps()} q:{GriefCheats.QueueCount}");
        UnityEngine.GUILayout.Label($"last: {GriefCheats.lastAction}");
        UnityEngine.GUILayout.Label($"kick: {GriefCheats.kickReason}");
        if (UnityEngine.GUILayout.Button("Copy kick reason")) UnityEngine.GUIUtility.systemCopyBuffer = GriefCheats.kickReason;
        GriefCheats.safeMode = UnityEngine.GUILayout.Toggle(GriefCheats.safeMode, " Safe mode (0.5s spacing)");
        GriefCheats.hostBypass = UnityEngine.GUILayout.Toggle(GriefCheats.hostBypass, " Bypass host checks");
        if (UnityEngine.GUILayout.Button("PANIC (all off + clear queue)")) GriefCheats.Panic();

        UnityEngine.GUILayout.Space(8);
        UnityEngine.GUILayout.Label("=== LOCAL (RPCなし) ===");
        UnityEngine.GUILayout.Label($"speed {GriefCheats.speed:0.0} / ghost {GriefCheats.ghostSpeed:0.0}");
        GriefCheats.speed = UnityEngine.GUILayout.HorizontalSlider(GriefCheats.speed, 0.5f, 8f);
        GriefCheats.ghostSpeed = UnityEngine.GUILayout.HorizontalSlider(GriefCheats.ghostSpeed, 0.5f, 10f);
        GriefCheats.noclip = UnityEngine.GUILayout.Toggle(GriefCheats.noclip, " NoClip (wall through)");
        GriefCheats.freezeSelf = UnityEngine.GUILayout.Toggle(GriefCheats.freezeSelf, " Freeze me");
        GriefCheats.zoomEnabled = UnityEngine.GUILayout.Toggle(GriefCheats.zoomEnabled, " Zoom");
        UnityEngine.GUILayout.Label($"zoom {GriefCheats.zoom:0.0}");
        GriefCheats.zoom = UnityEngine.GUILayout.HorizontalSlider(GriefCheats.zoom, 1f, 14f);
        GriefCheats.showRoles = UnityEngine.GUILayout.Toggle(GriefCheats.showRoles, " Show all roles");
        if (UnityEngine.GUILayout.Button("Revive me (local only)")) GriefCheats.ReviveSelf();
        if (UnityEngine.GUILayout.Button("Revive me + call meeting")) GriefCheats.ReviveSelfAndMeeting();

        UnityEngine.GUILayout.Space(8);
        UnityEngine.GUILayout.Label("=== RPC (軽い) ===");
        UnityEngine.GUILayout.Label("GUARDIAN ANGEL");
        GriefCheats.onlyWhenDead = UnityEngine.GUILayout.Toggle(GriefCheats.onlyWhenDead, " Only while dead");
        GriefCheats.autoReprotect = UnityEngine.GUILayout.Toggle(GriefCheats.autoReprotect, " Auto protect all (4s)");
        if (UnityEngine.GUILayout.Button("Protect me (1 RPC)")) GriefCheats.Queue(() => GriefCheats.ProtectOne(PlayerControl.LocalPlayer));
        if (UnityEngine.GUILayout.Button("Protect everyone")) GriefCheats.ProtectAll();
        if (UnityEngine.GUILayout.Button("Clear protection")) GriefCheats.ClearProtection();

        UnityEngine.GUILayout.Space(8);
        UnityEngine.GUILayout.Label("MEETING / REPORT");
        if (UnityEngine.GUILayout.Button("Call meeting")) GriefCheats.Queue(() => { try { PlayerControl.LocalPlayer.CmdReportDeadBody(null); } catch { } });
        if (UnityEngine.GUILayout.Button("Report any body")) GriefCheats.ReportAnyBody();
        if (UnityEngine.GUILayout.Button("Skip meeting")) CheatToggles.skipMeeting = true;
        if (UnityEngine.GUILayout.Button("Close meeting (local)")) CheatToggles.closeMeeting = true;
        if (UnityEngine.GUILayout.Button("Eject random")) GriefCheats.EjectRandom();

        UnityEngine.GUILayout.Space(8);
        UnityEngine.GUILayout.Label("MOVE / TASK");
        if (UnityEngine.GUILayout.Button("Snap to cursor")) GriefCheats.SnapToCursor();
        if (UnityEngine.GUILayout.Button("Teleport everyone to me")) GriefCheats.TeleportAllToMe();
        if (UnityEngine.GUILayout.Button("Complete my tasks")) GriefCheats.CompleteMyTasks();

        UnityEngine.GUILayout.Space(8);
        UnityEngine.GUILayout.Label("CHAT");
        GriefCheats.chatMessage = UnityEngine.GUILayout.TextField(GriefCheats.chatMessage, 120);
        if (UnityEngine.GUILayout.Button("Send chat")) GriefCheats.SendChat(GriefCheats.chatMessage);
        GriefCheats.chatSpam = UnityEngine.GUILayout.Toggle(GriefCheats.chatSpam, " Chat spam");

        UnityEngine.GUILayout.Space(8);
        UnityEngine.GUILayout.Label("NAME");
        _nameBuf = UnityEngine.GUILayout.TextField(_nameBuf, 60);
        if (UnityEngine.GUILayout.Button("Apply name")) GriefCheats.customName = _nameBuf;
        if (UnityEngine.GUILayout.Button("Random name once")) GriefCheats.Queue(() => { try { PlayerControl.LocalPlayer.RpcSetName(Utils.GetRandomName()); } catch { } });
        GriefCheats.nameSpam = UnityEngine.GUILayout.Toggle(GriefCheats.nameSpam, " Random name 1.5s");

        UnityEngine.GUILayout.Space(8);
        UnityEngine.GUILayout.Label("=== HEAVY (蹴られやすい) ===");
        if (UnityEngine.GUILayout.Button("Kill everyone")) GriefCheats.KillEveryone();
        if (UnityEngine.GUILayout.Button("Kill all crewmates")) GriefCheats.KillTeam(AmongUs.GameOptions.RoleTeamTypes.Crewmate);
        if (UnityEngine.GUILayout.Button("Kill all impostors")) GriefCheats.KillTeam(AmongUs.GameOptions.RoleTeamTypes.Impostor);
        if (UnityEngine.GUILayout.Button("Fix all sabotages")) GriefCheats.FixAllSabotage();
        if (UnityEngine.GUILayout.Button("Break lights")) GriefCheats.BreakLights();
        if (UnityEngine.GUILayout.Button("Mushroom mixup")) GriefCheats.Mixup();
        if (UnityEngine.GUILayout.Button("Kick everyone from vents")) GriefCheats.KickVents();
        GriefCheats.doorSpam = UnityEngine.GUILayout.Toggle(GriefCheats.doorSpam, " Door spam");
        GriefCheats.meetingSpam = UnityEngine.GUILayout.Toggle(GriefCheats.meetingSpam, " Meeting spam");
        UnityEngine.GUILayout.Label($"interval {GriefCheats.spamInterval:0.0}s");
        GriefCheats.spamInterval = UnityEngine.GUILayout.HorizontalSlider(GriefCheats.spamInterval, 1f, 8f);
        UnityEngine.GUILayout.Label($"overload {GriefCheats.overloadStrength}");
        GriefCheats.overloadStrength = (int)UnityEngine.GUILayout.HorizontalSlider(GriefCheats.overloadStrength, 50f, 2000f);
        if (UnityEngine.GUILayout.Button("Fire overload")) GriefCheats.OverloadNow();

        UnityEngine.GUILayout.Space(8);
        UnityEngine.GUILayout.Label("=== PLAYERS ===");
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data) continue;
            UnityEngine.GUILayout.BeginHorizontal();
            UnityEngine.GUILayout.Label($"<color=#{UnityEngine.ColorUtility.ToHtmlStringRGB(p.Data.Color)}>{p.Data.PlayerName}</color>", UnityEngine.GUILayout.Width(110f));
            UnityEngine.GUILayout.Label(GriefCheats.showRoles ? GriefCheats.RoleText(p.Data) : "", UnityEngine.GUILayout.Width(70f));
            UnityEngine.GUILayout.Label(p.Data.IsDead ? "DEAD" : "alive", UnityEngine.GUILayout.Width(42f));
            if (UnityEngine.GUILayout.Button("K", UnityEngine.GUILayout.Width(24f))) { var t = p; GriefCheats.Queue(() => GriefCheats.KillOne(t)); }
            if (UnityEngine.GUILayout.Button("S", UnityEngine.GUILayout.Width(24f))) { var t = p; GriefCheats.Queue(() => GriefCheats.ProtectOne(t)); }
            if (UnityEngine.GUILayout.Button("T", UnityEngine.GUILayout.Width(24f))) { var t = p; GriefCheats.Queue(() => GriefCheats.TeleportTo(t)); }
            if (UnityEngine.GUILayout.Button("R", UnityEngine.GUILayout.Width(24f))) { var t = p; GriefCheats.ReportBody(t); }
            if (UnityEngine.GUILayout.Button("E", UnityEngine.GUILayout.Width(24f))) GriefCheats.Eject(p);
            UnityEngine.GUILayout.EndHorizontal();
        }

        UnityEngine.GUILayout.EndScrollView();
        UnityEngine.GUI.DragWindow();
    }
}
