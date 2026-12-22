using KazGame.Items;
using KazGame.Quests;
using UnityEngine;

namespace KazGame.Forge
{
    /// <summary>依頼板の画面。ForgeUI のカーソル解放・他UIとの排他をそのまま使う（店と同方式）。</summary>
    public partial class ForgeUI
    {
        private bool boardMode;

        public void OpenBoard()
        {
            if (IsOpen) return;
            Open();
            boardMode = IsOpen;
            shopMode = false;
        }

        public void EndBoard() { boardMode = false; }

        private void DrawBoard(PlayerInventory inv)
        {
            GUI.Label(new Rect(20f, 12f, 500f, 28f), "依頼板　　所持コイン: " + LootPouch.Coins);
            if (GUI.Button(new Rect(840f, 10f, 100f, 30f), "閉じる")) Close();

            Quest active = QuestBoard.Active;
            GUI.Label(new Rect(20f, 50f, 920f, 24f), "受注中の依頼");
            if (active == null) GUI.Label(new Rect(20f, 76f, 920f, 24f), "なし（同時に受けられるのは1件です）");
            else
            {
                GUI.Label(new Rect(20f, 76f, 600f, 24f), active.Title + "　" + active.Progress + "/" + active.Target + "　報酬 " + active.Reward + "コイン");
                bool was = GUI.enabled;
                GUI.enabled = active.Done;
                if (GUI.Button(new Rect(630f, 74f, 150f, 28f), active.Done ? "報告して受け取る" : "未達成"))
                    message = QuestBoard.Claim() + " コインを受け取りました。";
                GUI.enabled = was;
                if (GUI.Button(new Rect(790f, 74f, 150f, 28f), "放棄する")) { QuestBoard.Abandon(); message = "依頼を放棄しました（報酬なし）。"; }
            }

            GUI.Label(new Rect(20f, 120f, 920f, 24f), "依頼一覧（討伐はダンジョン内のみカウント）");
            for (int i = 0; i < QuestBoard.Offers.Count; i++)
            {
                Quest q = QuestBoard.Offers[i];
                float y = 150f + i * 90f;
                Fill(new Rect(20f, y, 920f, 80f), new Color(0.16f, 0.15f, 0.18f));
                GUI.Label(new Rect(34f, y + 8f, 600f, 24f), q.Title);
                GUI.Label(new Rect(34f, y + 38f, 600f, 24f), "報酬 " + q.Reward + " コイン");
                bool was = GUI.enabled;
                GUI.enabled = QuestBoard.Active == null;
                if (GUI.Button(new Rect(760f, y + 22f, 160f, 36f), QuestBoard.Active == null ? "受注する" : "受注中あり"))
                {
                    QuestBoard.Accept(q);
                    message = "依頼を受けました。";
                    break;
                }
                GUI.enabled = was;
            }
            GUI.Label(new Rect(20f, 562f, 920f, 24f), message);
        }
    }
}
