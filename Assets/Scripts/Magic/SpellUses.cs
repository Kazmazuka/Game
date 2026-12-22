using System.Collections.Generic;
using KazGame.Items;

namespace KazGame.Magic
{
    /// <summary>回数制限魔法。雷=20回、岩弾=30回（付与1個につき）。他は無制限。</summary>
    public static class SpellUses
    {
        public static int Max(string kind)
        {
            if (kind == SpellKind.Lightning.ToString()) return 20;
            if (kind == SpellKind.RockBullet.ToString()) return 30;
            if (kind == SpellKind.ShadowBolt.ToString()) return 25;
            return 0; // 無制限
        }

        public static int Left(ItemData w, string kind)
        {
            int left;
            if (w.Uses.TryGetValue(kind, out left)) return left;
            int count = 0;
            foreach (string k in w.AttachedSpells) if (k == kind) count++;
            return Max(kind) * count;
        }

        /// <summary>AttachedSpells に追加する直前に呼ぶ。</summary>
        public static void Add(ItemData w, string kind, int uses)
        {
            if (Max(kind) > 0) w.Uses[kind] = Left(w, kind) + uses;
        }

        public static string Label(ItemData w, string kind)
        {
            return Max(kind) > 0 ? "(" + Left(w, kind) + ")" : "";
        }

        public static void Consume(ItemData w, List<SpellDefinition> cast)
        {
            if (w == null) return;
            var done = new HashSet<string>();
            foreach (SpellDefinition spell in cast)
            {
                string kind = spell.Kind.ToString();
                if (Max(kind) <= 0 || !done.Add(kind) || !w.AttachedSpells.Contains(kind)) continue;
                int left = Left(w, kind) - 1;
                if (left > 0) { w.Uses[kind] = left; continue; }
                w.Uses.Remove(kind);
                w.AttachedSpells.RemoveAll(k => k == kind);
            }
        }
    }
}
