using System.Collections.Generic;
using AmongUs.GameOptions;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace MalumMenu;

public static class GriefCheats
{
    public static bool hostBypass;
    public static bool safeMode = true;
    public static bool localShieldVisual;
    public static bool autoReprotect;
    public static bool meetingSpam;
    public static bool doorSpam;
    public static int overloadStrength = 200;
    public static float spamInterval = 3.0f;
    public static string customName = "";
    public static string lastAction = "-";

    private static readonly List<System.Action> _queue = new();
    private static float _nextDequeue;
    private static float _nextSpam;
    private static float _nextProtect;
    private static string _appliedName = "";

    public static int QueueCount => _queue.Count;

    public static void Queue(System.Action action)
    {
        if (_queue.Count >= 40) return;
        _queue.Add(action);
    }

    public static void Tick()
    {
        if (!Utils.isClient) return;
        var t = Time.unscaledTime;

        if (_queue.Count > 0 && t >= _nextDequeue)
        {
            _nextDequeue = t + (safeMode ? 0.3f : 0.1f);
            var action = _queue[0];
            _queue.RemoveAt(0);
            try { action(); } catch { }
        }

        if (meetingSpam && t >= _nextSpam && !Utils.isMeeting && Utils.isInGame)
        {
            _nextSpam = t + spamInterval;
            Queue(() => { lastAction = "meeting"; try { PlayerControl.LocalPlayer.CmdReportDeadBody(null); } catch { } });
        }

        if (doorSpam && t >= _nextSpam && Utils.isShip && !Utils.isLobby)
        {
            _nextSpam = t + spamInterval;
            Queue(() => { lastAction = "doors"; try { DoorsHandler.CloseAllDoors(); } catch { } });
        }

        if (autoReprotect && Utils.isInGame && t >= _nextProtect)
        {
            _nextProtect = t + 3f;
            ProtectAll();
        }

        if (!string.IsNullOrEmpty(customName) && customName != _appliedName)
        {
            _appliedName = customName;
            Queue(() => { lastAction = "name"; try { PlayerControl.LocalPlayer.RpcSetName(customName); } catch { } });
        }
    }

    // --- 保護：ホスト宛に1発だけ ---
    public static void ProtectOne(PlayerControl p)
    {
        if (!p || !p.Data) return;
        if (p.protectedByGuardianId != -1) return;

        var color = p.cosmetics.ColorId;
        var guardianId = PlayerControl.LocalPlayer.PlayerId;

        if (Utils.isHost)
        {
            try { PlayerControl.LocalPlayer.RpcProtectPlayer(p, color); } catch { }
            return;
        }

        // 見た目だけ先に付けたい場合のみ（RPCは飛ばさない）
        if (localShieldVisual && p == PlayerControl.LocalPlayer)
        {
            try { PlayerControl.LocalPlayer.TurnOnProtection(true, color, guardianId); } catch { }
        }

        try
        {
            var w = AmongUsClient.Instance.StartRpcImmediately(
                PlayerControl.LocalPlayer.NetId, (byte)RpcCalls.ProtectPlayer,
                SendOption.Reliable, AmongUsClient.Instance.HostId);
             w.WritePacked(p.NetId);
            w.Write(color);
            AmongUsClient.Instance.FinishRpcImmediately(w);
        }
        catch { }
    }

    public static void ProtectAll()
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data || p.Data.Disconnected) continue;
            if (p.protectedByGuardianId != -1) continue;
            var target = p;
            Queue(() => { lastAction = "protect"; ProtectOne(target); });
        }
    }

    public static void ClearProtection()
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p) continue;
            var target = p;
            Queue(() => { try { target.protectedByGuardianId = -1; } catch { } });
        }
    }

    // --- キル：RpcMurderPlayer 1発 ---
    public static void KillOne(PlayerControl p)
    {
        if (!p || p == PlayerControl.LocalPlayer) return;

        lastAction = "kill";

        if (Utils.isHost)
        {
            try { Utils.MurderPlayer(p, MurderResultFlags.Succeeded); } catch { }
            return;
        }

        try { PlayerControl.LocalPlayer.RpcMurderPlayer(p, true); } catch { }
    }

    public static void KillEveryone()
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data) continue;
            var target = p;
            Queue(() => KillOne(target));
        }
    }

    public static void KillTeam(RoleTeamTypes team)
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data || p.Data.Role == null) continue;
            if (p.Data.Role.TeamType != team) continue;
            var target = p;
            Queue(() => KillOne(target));
        }
    }

    // --- 移動 ---
    public static void TeleportTo(PlayerControl p)
    {
        if (!p || !p.NetTransform) return;
        lastAction = "tp";
        try { PlayerControl.LocalPlayer.NetTransform.RpcSnapTo(p.GetTruePosition()); } catch { }
    }

    public static void TeleportAllToMe()
    {
        if (!Utils.isInGame) return;
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || p == PlayerControl.LocalPlayer) continue;
            var target = p;
            Queue(() => TeleportTo(target));
        }
    }

    // --- 妨害 ---
    public static void FixAllSabotage()
    {
        if (!Utils.isShip) return;
        lastAction = "fix";
        Queue(() => { try { ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Reactor, (byte)16); } catch { } });
        Queue(() => { try { ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Laboratory, (byte)16); } catch { } });
        Queue(() => { try { ShipStatus.Instance.RpcUpdateSystem(SystemTypes.LifeSupp, (byte)16); } catch { } });
        Queue(() => { try { ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Comms, (byte)16); } catch { } });
        for (byte i = 0; i < 5; i++)
        {
            var sw = i;
            Queue(() => { try { ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Electrical, sw); } catch { } });
        }
    }

    public static void BreakLights()
    {
        if (!Utils.isShip) return;
        lastAction = "lights";
        Queue(() => { try { ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Electrical, 69); } catch { } });
    }

    // --- 会議 ---
    public static void Eject(PlayerControl p)
    {
        if (!Utils.isMeeting || !p) return;
        var id = p.PlayerId;
        Queue(() => SendVotingComplete(id));
    }

    public static void EjectRandom()
    {
        if (!Utils.isMeeting) return;
        var list = new List<PlayerControl>();
        foreach (var p in PlayerControl.AllPlayerControls)
            if (p && p.Data && !p.Data.IsDead && !p.Data.Disconnected) list.Add(p);
        if (list.Count == 0) return;
        var victim = list[UnityEngine.Random.Range(0, list.Count)];
        Queue(() => SendVotingComplete(victim.PlayerId));
    }

    public static void SendVotingComplete(byte exiledId)
    {
        lastAction = "eject";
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
        if (Utils.GetPing() > 400) { lastAction = "overload skipped (ping)"; return; }
        lastAction = "overload";
        try { Utils.Overload(-1, overloadStrength); } catch { }
    }
}
