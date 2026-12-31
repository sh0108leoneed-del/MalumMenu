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

    // ローカル系
    public static bool noclip;
    public static bool zoomEnabled;
    public static float zoom = 3f;
    public static bool freezeSelf;
    public static bool showRoles;
    public static float speed = 2.5f;
    public static float ghostSpeed = 4f;

    // RPC系
    public static bool onlyWhenDead;
    public static bool autoReprotect;
    public static bool meetingSpam;
    public static bool doorSpam;
    public static bool nameSpam;
    public static bool chatSpam;
    public static float spamInterval = 3f;
    public static int overloadStrength = 200;
    public static string customName = "";
    public static string chatMessage = "hello";
    public static string lastAction = "-";
    public static string kickReason = "-";

    private static readonly List<System.Action> _queue = new();
    private static float _nextDequeue, _nextSpam, _nextProtect, _nextName, _nextChat;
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

    public static void Panic()
    {
        ClearQueue();
        autoReprotect = meetingSpam = doorSpam = nameSpam = chatSpam = false;
        freezeSelf = noclip = zoomEnabled = false;
        speed = 2.5f;
        ghostSpeed = 3f;
        try { if (Camera.main) Camera.main.orthographicSize = 3f; } catch { }
        lastAction = "panic reset";
    }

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

        // ---- ローカル完結（RPCなし） ----
        try
        {
            var lp = PlayerControl.LocalPlayer;

            if (lp)
            {
                if (lp.MyPhysics)
                {
                    if (lp.Data && !lp.Data.IsDead) lp.MyPhysics.Speed = speed;
                    else lp.MyPhysics.GhostSpeed = ghostSpeed;
                }

                if (lp.Collider) lp.Collider.enabled = !(noclip || lp.onLadder);

                if (zoomEnabled && Camera.main) Camera.main.orthographicSize = zoom;

                if (freezeSelf) { lp.moveable = false; _wasFrozen = true; }
                else if (_wasFrozen) { lp.moveable = true; _wasFrozen = false; }
            }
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

        if (chatSpam && t >= _nextChat && Utils.isInGame)
        {
            _nextChat = t + spamInterval;
            Queue(() => SendChat(chatMessage));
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
                if (Camera.main)
                {
                    var cam = Camera.main.GetComponent<FollowerCamera>();
                    if (cam) cam.Locked = false;
                }
            }
        }
        catch { }
    }

    public static void ReviveSelf() => Queue(ReviveLocal);

    public static void ReviveSelfAndMeeting()
    {
        Queue(ReviveLocal);
        Queue(() => { lastAction = "meeting"; try { PlayerControl.LocalPlayer.CmdReportDeadBody(null); } catch { } });
    }

    // ---------- 守護天使 ----------
    public static void ProtectOne(PlayerControl p)
    {
        if (!p || !p.Data || !p.cosmetics) return;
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
            if (!p || !p.cosmetics) continue;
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
            if (!p || !p.Data || !p.Data.Role || p == PlayerControl.LocalPlayer) continue;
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

    // ---------- チャット ----------
    public static void SendChat(string msg)
    {
        if (string.IsNullOrWhiteSpace(msg)) return;
        lastAction = "chat";
        try { PlayerControl.LocalPlayer.RpcSendChat(msg); } catch { }
    }

    // ---------- 通報 ----------
    public static void ReportBody(PlayerControl p)
    {
        if (!p || !p.Data) return;
        lastAction = "report";
        Queue(() => { try { PlayerControl.LocalPlayer.CmdReportDeadBody(p.Data); } catch { } });
    }

    public static void ReportAnyBody()
    {
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (!p || !p.Data || !p.Data.IsDead) continue;
            ReportBody(p);
            return;
        }
        lastAction = "no body";
    }

    // ---------- タスク ----------
    public static void CompleteMyTasks()
    {
        var lp = PlayerControl.LocalPlayer;
        if (!lp || lp.myTasks == null) return;

        lastAction = "tasks";
        foreach (var task in lp.myTasks)
        {
            if (!task) continue;
            var id = task.Id;
            Queue(() => { try { lp.RpcCompleteTask(id); } catch { } });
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

    public static void Mixup()
    {
        if (!Utils.isShip) return;
        lastAction = "mixup";
        Queue(() => { try { ShipStatus.Instance.RpcUpdateSystem(SystemTypes.MushroomMixupSabotage, 1); } catch { } });
    }

    public static void KickVents()
    {
        if (!Utils.isShip) return;
        lastAction = "kick vents";
        Queue(() =>
        {
            try
            {
                if (ShipStatus.Instance.AllVents == null) return;
                foreach (var vent in ShipStatus.Instance.AllVents)
                    VentilationSystem.Update(VentilationSystem.Operation.BootImpostors, vent.Id);
            }
            catch { }
        });
    }

    // ---------- 会議 ----------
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

        var info = list[UnityEngine.Random.Range(0, list.Count)].Data;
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

    // ---------- 表示用 ----------
    public static string RoleText(NetworkedPlayerInfo d)
    {
        try
        {
            if (!d || !d.Role) return "?";
            return Utils.GetRoleName(d);
        }
        catch { return "?"; }
    }
}
