using KazGame.Achievements;
using UnityEngine;

namespace KazGame.Forge
{
    /// <summary>実績一覧と称号の選択。ForgeUI のカーソル解放・他UIとの排他をそのまま使う。</summary>
    public partial class ForgeUI
    {
        private bool achievementMode; // Open() で false に戻る

        public void OpenAchievements()
        {
            if (IsOpen) return;
            Open();
            achievementMode = IsOpen;
            shopMode = false;
            boardMode = false;
            storageMode = false;
            rushMode = false;
        }

        private void DrawAchievements()
        {
            string title = AchievementData.EquippedTitle;
            GUI.Label(new Rect(20f, 12f, 780f, 28f), "実績　" + AchievementData.UnlockedCount + "/" + AchievementData.All.Length
                + "　　装備中の称号: " + (title ?? "なし"));
            if (GUI.Button(new Rect(840f, 10f, 100f, 30f), "閉じる")) Close();

            int rows = (AchievementData.All.Length + 1) / 2;
            for (int i = 0; i < AchievementData.All.Length; i++)
            {
                Achievement a = AchievementData.All[i];
                bool got = AchievementData.IsUnlocked(a);
                float x = i < rows ? 20f : 485f, y = 52f + (i % rows) * 54f;
                Fill(new Rect(x, y, 455f, 50f), got ? new Color(0.24f, 0.2f, 0.1f) : new Color(0.16f, 0.15f, 0.18f));
                Color old = GUI.color;
                GUI.color = got ? new Color(1f, 0.87f, 0.45f) : new Color(0.75f, 0.75f, 0.8f);
                GUI.Label(new Rect(x + 12f, y + 3f, 340f, 22f), (got ? "★ " : "") + a.Name + "　〔" + a.Title + "〕");
                GUI.color = old;
                GUI.Label(new Rect(x + 12f, y + 25f, 340f, 22f), a.Condition + "　" + (got ? "達成" : Mathf.Min(a.Progress(), a.Target) + "/" + a.Target));
                if (got && GUI.Button(new Rect(x + 355f, y + 10f, 90f, 30f), AchievementData.IsEquipped(a) ? "外す" : "装備"))
                    AchievementData.ToggleTitle(a);
            }
        }
    }
}
