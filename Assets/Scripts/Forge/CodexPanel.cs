using KazGame.Codex;
using KazGame.Items;
using UnityEngine;

namespace KazGame.Forge
{
    /// <summary>図鑑の画面。ForgeUI のカーソル解放・他UIとの排他をそのまま使う（店・依頼板・倉庫と同方式）。</summary>
    public partial class ForgeUI
    {
        private const string Unknown = "？？？";
        private bool codexMode; // Open() で false に戻る

        public void OpenCodex()
        {
            if (IsOpen) return;
            Open();
            codexMode = IsOpen;
            shopMode = false;
            boardMode = false;
            storageMode = false;
        }

        private void DrawCodex()
        {
            int found = CodexData.Found, total = CodexData.Total;
            GUI.Label(new Rect(20f, 12f, 600f, 28f), "図鑑　　達成率 " + (found * 100 / total) + "%（" + found + "/" + total + "）");
            if (GUI.Button(new Rect(840f, 10f, 100f, 30f), "閉じる")) Close();

            GUI.Label(new Rect(20f, 52f, 440f, 24f), "魔物（討伐数）");
            for (int i = 0; i < CodexData.EnemyNames.Length; i++)
                KillRow(80f + i * 34f, CodexData.EnemyNames[i], CodexData.EnemyKillCount(i));

            GUI.Label(new Rect(20f, 324f, 440f, 24f), "ボス（討伐数）");
            for (int i = 0; i < CodexData.BossNames.Length; i++)
                KillRow(350f + i * 34f, CodexData.BossNames[i], CodexData.BossKillCount(i));

            GUI.Label(new Rect(490f, 52f, 450f, 24f), "武器（入手した中の最高★）");
            for (int i = 0; i < CodexData.WeaponNames.Length; i++)
            {
                float y = 80f + i * 34f;
                int star = CodexData.BestStar(i);
                Fill(new Rect(490f, y, 450f, 30f), new Color(0.16f, 0.15f, 0.18f));
                Color old = GUI.color;
                if (star > 0) GUI.color = ItemData.RarityColor(star);
                GUI.Label(new Rect(502f, y + 4f, 280f, 22f), star > 0 ? CodexData.WeaponNames[i] : Unknown);
                GUI.Label(new Rect(790f, y + 4f, 140f, 22f), star > 0 ? new string('★', star) : "未入手");
                GUI.color = old;
            }
        }

        private static void KillRow(float y, string name, int kills)
        {
            Fill(new Rect(20f, y, 450f, 30f), new Color(0.16f, 0.15f, 0.18f));
            GUI.Label(new Rect(32f, y + 4f, 280f, 22f), kills > 0 ? name : Unknown);
            GUI.Label(new Rect(340f, y + 4f, 120f, 22f), kills > 0 ? kills + " 体" : "未討伐");
        }
    }
}
