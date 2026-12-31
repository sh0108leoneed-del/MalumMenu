using System.Linq;
using System.Reflection;
using UnityEngine;

namespace MalumMenu;

public static class KickLogPatch
{
    // 引数ゼロの Prefix。Show() のシグネチャが何であっても失敗しない
    public static void Prefix()
    {
        try
        {
            GriefCheats.kickReason = ReadText() ?? "(disconnect popup shown)";
            GriefPlugin.Log2?.LogWarning("[KICK] " + GriefCheats.kickReason);
        }
        catch { }
    }

    // ポップアップの本文を総当たりで読む
    private static string ReadText()
    {
        try
        {
            var inst = Object.FindObjectOfType<DisconnectPopup>();
            if (!inst) return null;

            var fields = inst.GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(f => f.FieldType.Name.Contains("TMP_Text") || f.FieldType.Name.Contains("TextMeshPro"));

            foreach (var f in fields)
            {
                var v = f.GetValue(inst);
                if (v == null) continue;

                var p = v.GetType().GetProperty("text");
                if (p == null) continue;

                var s = p.GetValue(v) as string;
                if (!string.IsNullOrEmpty(s)) return s;
            }
        }
        catch { }
        return null;
    }
}
