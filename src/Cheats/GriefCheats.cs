using System.Collections.Generic;
using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using UnityEngine;

namespace MalumMenu;

public static class GriefCheats
{
    public static bool hostBypass;
    public static bool safeMode = true;
    public static bool freezeSelf;
    public static bool autoReprotect;
    public static bool onlyWhenDead;
    public static bool meetingSpam;
    public static bool doorSpam;
    public static bool nameSpam;
    public static float speed = 2.5f;
    public static float ghostSpeed = 4f;
    public static int overloadStrength = 200;
    public static float spamInterval = 3f;
    public static string customName = "";
    public static string lastAction = "-";
    public static string kickReason = "-";

    private static readonly List<System.Action> _queue = new();
    private static float _nextDequeue, _nextSpam, _nextProtect, _nextName;
    private static string _appliedName = "";
    private static bool _wasFrozen;
    private static int _frame = -1;
    private static int _sentThisFrame;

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

        if (Time.frameCount != _frame)
        {
            _frame = Time.frameCount;
            _sentThisFrame = 0;
        }

        // 1フレームに送るのは最大8個まで（ACの詰め込み上限対策）
        if (_queue.Count > 0 && t >= _nextDequeue && _sentThisFrame < 8)
        {
            _nextDequeue = t + (safeMode ? 0.5f : 0.15f);
            var action = _queue[0];
            _queue.RemoveAt(0);
            _sentThisFrame++;
            try { action(); } catch { }
        }

        // ローカル完結（RPCなし）
        try
        {
            var lp = PlayerControl.LocalPlayer;
            if (lp && lp.MyPhysics)
            {
                if (lp.Data && !lp.Data.IsDead) lp.MyPhysics.Speed = speed;
                else lp.MyPhysics.GhostSpeed = ghostSpeed;
            }

            if (freezeSelf && lp) { lp.moveable = false; _wasFrozen = true; }
            else if (_wasFrozen && lp) { lp.moveable = true; _wasFrozen = false; }
        }
        catch { }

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
            _nextProtect = t + 4f;
            ProtectAll();
        }

        if (nameSpam && t >= _nextName)
        {
            _nextName = t + 1.5f;
            Queue(() => { lastAction = "name"; try { PlayerControl.LocalPlayer.RpcSetName(Utils.GetRandomName()); } catch { } });
        }
        else if (!nameSpam && !string.IsNullOrEmpty(customName) && customName != _appliedName)
        {
            _appliedName = customName;
            Queue(() => { lastAction = "name"; try { PlayerControl.LocalPlayer.RpcSetName(customName); } catch { } });
        }
    }

    // ---------- 復活（ローカルのみ） ----------
    public static void ReviveLocal()
    {
        try
        {
            var lp = PlayerControl.LocalPlayer;
            if (!lp || !lp.Data || !lp.Data.IsDead) return;

            lastAction = "revive(local)";
            lp.Revive();
            lp.Data.IsDead = false;
            lp.moveable = true;
            if (lp.Collider) lp.Collider.enabled = true;
            lp.NetTransform.Halt();
            lp.NetTransform.RpcSnapTo(lp.GetTruePosition());

            if (HudManager.Instance)
            {
                HudManager.Instance.SetHudActive(true);
                if (Camera.main) Camera.main.GetComponent<FollowerCamera>().Locked = false;
            }
        }
        catch { }
    }

    public static void ReviveSelf()
    {
        Queue(ReviveLocal);
    }

    public static void ReviveSelfAndMeeting()
    {
        Queue(ReviveLocal);
        Queue(() => { lastAction = "meeting"; try { PlayerControl.LocalPlayer.CmdReportDeadBody(null); } catch { } });
    }

    // ---------- 守護天使（本体と同じ経路・ローカル処理なし） ----------
    public static void ProtectOne(PlayerControl p)
    {
        if (!p || !p.Data) return;
        if (p.protectedByGuardianId != -1) return;
        if (onlyWhenDead && PlayerControl.LocalPlayer.Data && !PlayerControl.LocalPlayer.Data.IsDead) return;

        lastAction = "protect";

        try
        {
            if (RealHost) RpcProtectToAll(p);
            else PlayerControl.LocalPlayer.RpcProtectPlayer(p, PlayerControl.LocalPlayer.cosmetics.ColorId);
        }
        catch { }
    }

    private static void RpcProtectToAll(PlayerControl target)
    {
        foreach (var item in PlayerControl.AllPlayerControls)
        {
            var w = AmongUsClient.Instance.StartRpcImmediately(
                PlayerControl.LocalPlayer.NetId, (byte)RpcCalls.ProtectPlayer, SendOption.Reliable,
                AmongUsClient.Instance.GetClientIdFromCharacter(item));
            w.WriteNetObject(target);
            w.Write((byte)PlayerControl.LocalPlayer.cosmetics.ColorId);
            AmongUsClient.Instance.FinishRpcImmediately(w);
        }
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
            Queue(() =>
            {
                try { target.TurnOnProtection(false, target.cosmetics.ColorId, target.PlayerId); } catch { }
                try { target.protectedByGuardianId = -1; } catch { }
            });
        }
    }

    // ---------- キル ----------
    public static void KillOne(PlayerControl p)
    {
        if (!p || p == PlayerControl.LocalPlayer) return;
        lastAction = "kill";

        try
        {
            if (RealHost) Utils.MurderPlayer(p, MurderResultFlags.Succeeded);
            else PlayerControl.LocalPlayer.RpcMurderPlayer(p, true);
        }
        catch { }
    }

    public static void KillEveryone()
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data || p == PlayerControl.LocalPlayer) continue;
            var target = p;
            Queue(() => KillOne(target));
        }
    }

    public static void KillTeam(RoleTeamTypes team)
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data || p.Data.Role == null || p == PlayerControl.LocalPlayer) continue;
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

    // ---------- 会議（本体のRpcに任せる） ----------
    public static void Eject(PlayerControl p)
    {
        if (!Utils.isMeeting || !p || !p.Data) return;
        var info = p.Data;
        Queue(() => DoEject(info));
    }

    public static void EjectRandom()
    {
        if (!Utils.isMeeting) return;
        var list = new List<PlayerControl>();
        foreach (var p in PlayerControl.AllPlayerControls)
            if (p && p.Data && !p.Data.IsDead && !p.Data.Disconnected) list.Add(p);

        if (list.Count == 0) return;

        var victim = list[UnityEngine.Random.Range(0, list.Count)];
        var info = victim.Data;
        Queue(() => DoEject(info));
    }

    private static void DoEject(NetworkedPlayerInfo exiled)
    {
        lastAction = "eject";
        try
        {
            MeetingHud.Instance.RpcVotingComplete(
                new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<MeetingHud.VoterState>(0L),
                exiled, false, false, ushort.MinValue);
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
