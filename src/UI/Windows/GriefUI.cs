using UnityEngine;

namespace MalumMenu;

public class GriefUI : MonoBehaviour
{
    public static bool visible;
    private static Rect _rect = new(40f, 40f, 430f, 620f);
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
        GriefCheats.hostBypass = GUILayout.Toggle(GriefCheats.hostBypass, " Bypass host checks (MalumMenu's Host-Only too)");
        GUILayout.Label("ONにすると、この下と MalumMenu 側の Host-Only が全部通るようになります。");

        GUILayout.Space(10);
        GUILayout.Label("GUARDIAN ANGEL (alive / no role)");
        GriefCheats.protectEveryoneAlive = GUILayout.Toggle(GriefCheats.protectEveryoneAlive, " Keep everyone protected");
        GriefCheats.protectSelf = GUILayout.Toggle(GriefCheats.protectSelf, " Keep myself protected");
        if (GUILayout.Button("Protect everyone now")) GriefCheats.ProtectAll();
        if (GUILayout.Button("Clear all protection")) GriefCheats.ClearProtection();

        GUILayout.Space(10);
        GUILayout.Label("MEETINGS");
        if (GUILayout.Button("Skip meeting")) CheatToggles.skipMeeting = true;
        if (GUILayout.Button("Close meeting (local)")) CheatToggles.closeMeeting = true;
        if (GUILayout.Button("Eject random player")) GriefCheats.EjectRandom();
        GriefCheats.meetingSpam = GUILayout.Toggle(GriefCheats.meetingSpam, " Meeting spam");
        GUILayout.Label($"interval: {GriefCheats.spamInterval:0.0}s");
        GriefCheats.spamInterval = GUILayout.HorizontalSlider(GriefCheats.spamInterval, 0.1f, 3f);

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
        GUILayout.Label("OVERLOAD (lag bomb)");
        GUILayout.Label($"strength: {GriefCheats.overloadStrength}");
        GriefCheats.overloadStrength = (int)GUILayout.HorizontalSlider(GriefCheats.overloadStrength, 100f, 20000f);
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
            if (GUILayout.Button("Kill", GUILayout.Width(46f))) GriefCheats.KillOne(p);
            if (GUILayout.Button("Protect", GUILayout.Width(56f))) GriefCheats.ProtectOne(p);
            if (GUILayout.Button("TP", GUILayout.Width(38f))) GriefCheats.TeleportTo(p);
            if (GUILayout.Button("Eject", GUILayout.Width(50f))) GriefCheats.Eject(p);
            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();
        GUI.DragWindow();
    }
}
