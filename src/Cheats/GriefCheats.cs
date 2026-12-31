using System.Collections.Generic;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

namespace MalumMenu;

public static class GriefCheats
{
    public static bool hostBypass;
    public static bool safeMode = true;
    public static bool onlyWhenDead;
    public static bool invincibleSelf;
    public static bool freezeSelf;
    public static bool autoReprotect;
    public static bool meetingSpam;
    public static bool doorSpam;
    public static bool nameSpam;
    public static float speed = 2.5f;
    public static int overloadStrength = 200;
    public static float spamInterval = 3.0f;
    public static string customName = "";
    public static string lastAction = "-";
    public static string kickReason = "-";

    private static readonly List<System.Action> _queue = new();
    private static float _nextDequeue;
    private static float _nextSpam;
    private static float _nextProtect;
    private static float _nextName;
    private static string _appliedName = "";

    public static int QueueCount => _queue.Count;
    public static bool RealHost => AmongUsClient.Instance && AmongUsClient.Instance.AmHost;

    public static void Queue(System.Action action)
    {
        if (_queue.Count >= 40) return;
        _queue.Add(action);
    }

    public static void ClearQueue() => _queue.Clear();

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

        // 速度
        try
        {
            if (PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.MyPhysics)
            {
                if (PlayerControl.LocalPlayer.Data && !PlayerControl.LocalPlayer.Data.IsDead)
                    PlayerControl.LocalPlayer.MyPhysics.Speed = speed;
                else
                    PlayerControl.LocalPlayer.MyPhysics.GhostSpeed = speed;
            }
        }
        catch { }

        // 固定
        try { if (PlayerControl.LocalPlayer && freezeSelf) PlayerControl.LocalPlayer.moveable = false; } catch { }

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

        if (invincibleSelf && Utils.isInGame)
            ShieldSelfLocal();

        if (nameSpam && t >= _nextName)
        {
            _nextName = t + 1f;
            Queue(() => { lastAction = "name"; try { PlayerControl.LocalPlayer.RpcSetName(Utils.GetRandomName()); } catch { } });
        }
        else if (!nameSpam && !string.IsNullOrEmpty(customName) && customName != _appliedName)
        {
            _appliedName = customName;
            Queue(() => { lastAction = "name"; try { PlayerControl.LocalPlayer.RpcSetName(customName); } catch { } });
        }
    }

    // ---------- 復活 ----------
    public static void ReviveOne(PlayerControl p)
    {
        if (!p || !p.Data || !p.Data.IsDead) return;
        lastAction = "revive";
        try
        {
            p.Revive();
            p.Data.IsDead = false;
            p.moveable = true;
            p.Collider.enabled = true;
            p.NetTransform.Halt();
            p.NetTransform.RpcSnapTo(p.GetTruePosition());

            if (p == PlayerControl.LocalPlayer)
            {
                HudManager.Instance.SetHudActive(true);
                HudManager.Instance.StartCoroutine(
                    HudManager.Instance.CoFadeFullScreen(Color.black, Color.clear, 0.2f, false));
                Camera.main.GetComponent<FollowerCamera>().Locked = false;
            }
        }
        catch { }
    }

    public static void ReviveSelf()
    {
        Queue(() => ReviveOne(PlayerControl.LocalPlayer));
    }

    public static void ReviveAll()
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data || !p.Data.IsDead) continue;
            var target = p;
            Queue(() => ReviveOne(target));
        }
    }

    public static void ReviveAndMeeting()
    {
        ReviveSelf();
        Queue(() => { try { PlayerControl.LocalPlayer.CmdReportDeadBody(null); } catch { } });
    }

    // ---------- 守護天使 ----------
    // ローカル表示のみ（RPCなし＝絶対に落ちない）
    public static void ShieldSelfLocal()
    {
        try
        {
            var p = PlayerControl.LocalPlayer;
            if (!p || !p.Data || p.Data.IsDead) return;
            if (p.protectedByGuardianId != -1) return;
            p.TurnOnProtection(true, p.cosmetics.ColorId, p.PlayerId);
        }
        catch { }
    }

    // ホスト宛1発（本物の保護）
    public static void ProtectOne(PlayerControl p)
    {
        if (!p || !p.Data) return;
        if (p.protectedByGuardianId != -1) return;
        if (onlyWhenDead && PlayerControl.LocalPlayer.Data && !PlayerControl.LocalPlayer.Data.IsDead) return;

        lastAction = "protect";

        if (RealHost)
        {
            try { PlayerControl.LocalPlayer.RpcProtectPlayer(p, p.cosmetics.ColorId); } catch { }
            return;
        }

        try
        {
            var w = AmongUsClient.Instance.StartRpcImmediately(
                PlayerControl.LocalPlayer.NetId, (byte)RpcCalls.ProtectPlayer,
                SendOption.Reliable, AmongUsClient.Instance.HostId);
            w.WritePacked(p.NetId);
            w.Write(p.cosmetics.ColorId);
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
            Queue(() => ProtectOne(target));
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

    // ---------- キル ----------
    public static void KillOne(PlayerControl p)
    {
        if (!p || p == PlayerControl.LocalPlayer) return;
        lastAction = "kill";

        if (RealHost)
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

    // ---------- 移動 ----------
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

    public static void SnapToCursor()
    {
        if (!Camera.main) return;
        lastAction = "cursor tp";
        try { PlayerControl.LocalPlayer.NetTransform.RpcSnapTo(Camera.main.ScreenToWorldPoint(Input.mousePosition)); } catch { }
    }

    // ---------- タスク ----------
    public static void CompleteMyTasks()
    {
        lastAction = "tasks";
        foreach (var task in PlayerControl.LocalPlayer.myTasks)
        {
            if (!task) continue;
            var id = task.Id;
            Queue(() => { try { PlayerControl.LocalPlayer.RpcCompleteTask(id); } catch { } });
        }
    }

    // ---------- 妨害 ----------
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

    // ---------- 会議 ----------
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
            if (RealHost)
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
        if (Utils.GetPing() > 400) { lastAction = "overload skipped"; return; }
        lastAction = "overload";
        try { Utils.Overload(-1, overloadStrength); } catch { }
    }
}
