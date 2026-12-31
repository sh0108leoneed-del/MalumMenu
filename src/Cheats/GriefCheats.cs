using System.Collections.Generic;
using AmongUs.GameOptions;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace MalumMenu;

public static class GriefCheats
{
    public static bool hostBypass;
    public static bool protectEveryoneAlive;
    public static bool protectSelf;
    public static bool meetingSpam;
    public static bool doorSpam;
    public static int overloadStrength = 500;
    public static float spamInterval = 0.5f;
    public static string customName = "";

    private static float _nextSpam;
    private static float _nextProtect;
    private static string _appliedName = "";

    public static void Tick()
    {
        if (!Utils.isClient) return;
        var t = Time.unscaledTime;

        if (meetingSpam && t >= _nextSpam && !Utils.isMeeting && Utils.isInGame)
        {
            _nextSpam = t + spamInterval;
            try { PlayerControl.LocalPlayer.CmdReportDeadBody(null); } catch { }
        }

        if (doorSpam && t >= _nextSpam && Utils.isShip && !Utils.isLobby)
        {
            _nextSpam = t + spamInterval;
            try { DoorsHandler.CloseAllDoors(); } catch { }
        }

        if ((protectEveryoneAlive || protectSelf) && Utils.isInGame && t >= _nextProtect)
        {
            _nextProtect = t + 1f;
            if (protectSelf) ProtectOne(PlayerControl.LocalPlayer);
            if (protectEveryoneAlive) ProtectAll();
        }

        if (!string.IsNullOrEmpty(customName) && customName != _appliedName)
        {
            _appliedName = customName;
            try { PlayerControl.LocalPlayer.RpcSetName(customName); } catch { }
        }
    }

    // --- 保護（生きていても、守護天使じゃなくても） ---
    public static void ProtectOne(PlayerControl p)
    {
        if (!p || !p.Data || p.protectedByGuardianId != -1) return;
        try
        {
            PlayerControl.LocalPlayer.TurnOnProtection(true, p.cosmetics.ColorId, p.PlayerId);
            PlayerControl.LocalPlayer.RpcProtectPlayer(p, p.cosmetics.ColorId);
        }
        catch { }
    }

    public static void ProtectAll()
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data || p.Data.Disconnected) continue;
            ProtectOne(p);
        }
    }

    public static void ClearProtection()
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p) continue;
            try { p.protectedByGuardianId = -1; } catch { }
        }
    }

    // --- キル ---
    public static void KillOne(PlayerControl p)
    {
        if (!p || p == PlayerControl.LocalPlayer) return;
        try { Utils.MurderPlayer(p, MurderResultFlags.Succeeded); } catch { }
    }

    public static void KillEveryone()
    {
        foreach (var p in PlayerControl.AllPlayerControls)
            if (p && p.Data) KillOne(p);
    }

    public static void KillTeam(RoleTeamTypes team)
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data || p.Data.Role == null) continue;
            if (p.Data.Role.TeamType != team) continue;
            KillOne(p);
        }
    }

    // --- 移動 ---
    public static void TeleportTo(PlayerControl p)
    {
        if (!p || !p.NetTransform) return;
        try { PlayerControl.LocalPlayer.NetTransform.RpcSnapTo(p.GetTruePosition()); } catch { }
    }

    public static void TeleportAllToMe()
    {
        if (!Utils.isInGame) return;
        var pos = PlayerControl.LocalPlayer.GetTruePosition();
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || p == PlayerControl.LocalPlayer) continue;
            try { p.NetTransform.RpcSnapTo(pos); } catch { }
        }
    }

    // --- 妨害 ---
    public static void FixAllSabotage()
    {
        if (!Utils.isShip) return;
        try
        {
            ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Reactor, (byte)16);
            ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Laboratory, (byte)16);
            ShipStatus.Instance.RpcUpdateSystem(SystemTypes.HeliSabotage, (byte)16);
            ShipStatus.Instance.RpcUpdateSystem(SystemTypes.HeliSabotage, (byte)17);
            ShipStatus.Instance.RpcUpdateSystem(SystemTypes.LifeSupp, (byte)16);
            ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Comms, (byte)16);
            for (byte i = 0; i < 5; i++)
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Electrical, i);
        }
        catch { }
    }

    public static void BreakLights()
    {
        if (!Utils.isShip) return;
        try { ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Electrical, 69); } catch { }
    }

    // --- 会議 ---
    public static void Eject(PlayerControl p)
    {
        if (!Utils.isMeeting || !p) return;
        SendVotingComplete(p.PlayerId);
    }

    public static void EjectRandom()
    {
        if (!Utils.isMeeting) return;
        var list = new List<PlayerControl>();
        foreach (var p in PlayerControl.AllPlayerControls)
            if (p && p.Data && !p.Data.IsDead && !p.Data.Disconnected) list.Add(p);
        if (list.Count == 0) return;
        SendVotingComplete(list[UnityEngine.Random.Range(0, list.Count)].PlayerId);
    }

    public static void SendVotingComplete(byte exiledId)
    {
        try
        {
            if (Utils.isHost)
            {
                MeetingHud.Instance.RpcVotingComplete(
                    new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<MeetingHud.VoterState>(0L),
                    null, false, false, ushort.MinValue);
                return;
            }

            var w = AmongUsClient.Instance.StartRpcImmediately(
                MeetingHud.Instance.NetId, (byte)RpcCalls.VotingComplete,
                SendOption.Reliable, AmongUsClient.Instance.HostId);
            w.WritePacked(0);
            w.Write(exiledId);
            w.Write(false);
            AmongUsClient.Instance.FinishRpcImmediately(w);
        }
        catch { }
    }

    public static void OverloadNow()
    {
        try { Utils.Overload(-1, overloadStrength); } catch { }
    }
}
