// WeaponCompare.cs (Round 24) 装備中の武器との差分。計算(Build)と描画(Draw)。
using System.Collections.Generic;
using KazGame.Items;
using KazGame.Magic;
using UnityEngine;

namespace KazGame.UI
{
    public static class WeaponCompare
    {
        public struct Cell
        {
            public string Text;
            public int Sign; // +1 = 有利(緑) / -1 = 不利(赤) / 0 = 同値(白)
        }

        static readonly Color Better = new Color(0.45f, 0.95f, 0.50f);
        static readonly Color Worse = new Color(1.00f, 0.45f, 0.40f);

        /// <summary>左列4項目（攻撃力・与ダメ・★・耐久）。equipped が null なら初期の剣と比べる。</summary>
        public static List<Cell> BuildLeft(ItemData w, ItemData equipped)
        {
            var cells = new List<Cell>();
            int dmg = Mathf.RoundToInt(WeaponSpellResolver.DamageOf(w));
            if (equipped != null)
            {
                cells.Add(Diff(ItemSettings.T("攻撃力", "ATK"), equipped.Attack, w.Attack));
                cells.Add(Diff(ItemSettings.T("与ダメ", "DMG"), Mathf.RoundToInt(WeaponSpellResolver.DamageOf(equipped)), dmg));
                cells.Add(Diff("★", equipped.Rarity, w.Rarity));
                Cell d = Diff(ItemSettings.T("耐久", "DUR"), equipped.Durability, w.Durability);
                d.Text += ItemSettings.T("  最大", "  max ") + w.MaxDurability;
                cells.Add(d);
            }
            else
            {
                // 初期の剣には攻撃力・★・耐久が無いので、与ダメだけ差を出す
                cells.Add(Plain(ItemSettings.T("攻撃力 ", "ATK ") + w.Attack));
                cells.Add(Diff(ItemSettings.T("与ダメ", "DMG"), Mathf.RoundToInt(WeaponSpellResolver.UnarmedMeleeDamage), dmg));
                cells.Add(Plain("★ " + w.Rarity));
                cells.Add(Plain(ItemSettings.T("耐久 ", "DUR ") + w.Durability + " / " + w.MaxDurability));
            }
            return cells;
        }

        /// <summary>右列（付与魔法の数・消費MP倍率・回数制限魔法の残り回数）。</summary>
        public static List<Cell> BuildRight(ItemData w, ItemData equipped)
        {
            var cells = new List<Cell>();
            cells.Add(Diff(ItemSettings.T("魔法数", "Spells"),
                equipped != null ? equipped.AttachedSpells.Count : 0, w.AttachedSpells.Count));

            // 消費MPは少ないほど有利なので、色は逆（下がると緑）
            int before = Mathf.RoundToInt((equipped != null ? equipped.TotalMpCostMult : 1f) * 100f);
            int after = Mathf.RoundToInt(w.TotalMpCostMult * 100f);
            string mp = ItemSettings.T("消費MP x", "MP x") + (before / 100f).ToString("0.00") + " → " + (after / 100f).ToString("0.00");
            if (after != before) mp += " (" + (after > before ? "+" : "-") + (Mathf.Abs(after - before) / 100f).ToString("0.00") + ")";
            cells.Add(new Cell { Text = mp, Sign = after == before ? 0 : after < before ? 1 : -1 });

            foreach (SpellKind kind in new[] { SpellKind.Lightning, SpellKind.RockBullet })
            {
                string key = kind.ToString();
                bool mine = w.AttachedSpells.Contains(key);
                bool theirs = equipped != null && equipped.AttachedSpells.Contains(key);
                if (!mine && !theirs) continue;
                cells.Add(Diff(SpellName(kind) + ItemSettings.T(" 残り", " uses"),
                    theirs ? SpellUses.Left(equipped, key) : 0, mine ? SpellUses.Left(w, key) : 0));
            }
            return cells;
        }

        static Cell Diff(string label, int before, int after)
        {
            int d = after - before;
            string text = label + " " + before + " → " + after;
            if (d != 0) text += " (" + (d > 0 ? "+" : "") + d + ")";
            else text += " (±0)";
            return new Cell { Text = text, Sign = d > 0 ? 1 : d < 0 ? -1 : 0 };
        }

        static Cell Plain(string text) { return new Cell { Text = text }; }

        static string SpellName(SpellKind kind)
        {
            foreach (SpellDefinition s in SpellLibrary.All)
                if (s.Kind == kind) return ItemSettings.T(s.JapaneseName, s.EnglishName);
            return kind.ToString();
        }

        public static float Height(int fs) { return fs * 6.2f; }

        /// <summary>OnGUI の Repaint 内で呼ぶ。preview はマウス下の項目を表示している時。</summary>
        public static void Draw(Rect r, ItemData w, ItemData equipped, bool preview, int fs)
        {
            ItemGui.Fill(r, new Color(1f, 1f, 1f, 0.05f));
            ItemGui.Frame(r, Mathf.Max(1f, fs * 0.06f), new Color(0.45f, 0.45f, 0.62f, 1f));

            float x = r.x + fs * 0.4f;
            float width = r.width - fs * 0.8f;
            float line = fs * 1.15f;
            float y = r.y + fs * 0.2f;
            int small = Mathf.RoundToInt(fs * 0.85f);

            string title = preview ? w.DisplayName + ItemSettings.T("（カーソル下）", " (hover)") : w.DisplayName;
            string head = ItemSettings.T("比較: ", "Compare: ")
                + (equipped != null ? equipped.DisplayName : ItemSettings.T("初期の剣", "Starter Sword")) + " → " + title;
            Fit(new Rect(x, y, width, line), head, small, new Color(1f, 0.95f, 0.55f));
            y += line;

            if (w.MaterialOnly)
            {
                Fit(new Rect(x, y, width, line), ItemSettings.T("素材専用武器は比較対象外です（装備不可）",
                    "Material-only weapon: not comparable"), small, Color.white);
                return;
            }
            if (w == equipped)
            {
                Fit(new Rect(x, y, width, line), ItemSettings.T("装備中", "Equipped"), small, Color.white);
                return;
            }

            float col = width * 0.5f;
            DrawColumn(BuildLeft(w, equipped), x, y, col - fs * 0.3f, line, small);
            DrawColumn(BuildRight(w, equipped), x + col, y, col, line, small);
        }

        static void DrawColumn(List<Cell> cells, float x, float y, float w, float line, int size)
        {
            for (int i = 0; i < cells.Count; i++)
                Fit(new Rect(x, y + i * line, w, line), cells[i].Text, size,
                    cells[i].Sign > 0 ? Better : cells[i].Sign < 0 ? Worse : Color.white);
        }

        /// <summary>幅に収まらなければ文字を縮める。</summary>
        static void Fit(Rect r, string text, int size, Color color)
        {
            float width = ItemGui.Measure(text, size).x;
            if (width > r.width) size = Mathf.Max(8, Mathf.FloorToInt(size * r.width / width));
            ItemGui.Text(r, text, size, color, TextAnchor.UpperLeft);
        }
    }
}
