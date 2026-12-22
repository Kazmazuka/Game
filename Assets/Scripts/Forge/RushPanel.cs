using KazGame.Rush;
using UnityEngine;

namespace KazGame.Forge
{
    /// <summary>ボスラッシュの開始確認画面（ForgeUI 方式。カーソル解放・他UIとの排他を共用）。</summary>
    public partial class ForgeUI
    {
        private bool rushMode;

        public void OpenRush()
        {
            if (IsOpen) return;
            Open();
            rushMode = IsOpen;
            shopMode = false; boardMode = false; storageMode = false;
        }

        public void EndRush() { rushMode = false; }

        private void DrawRush()
        {
            GUI.Label(new Rect(20f, 12f, 600f, 28f), "ボスラッシュ");
            if (GUI.Button(new Rect(840f, 10f, 100f, 30f), "閉じる")) Close();
            GUI.Label(new Rect(20f, 60f, 920f, 400f),
                "4体の守護者に連戦します: 石 → 水没 → 溶岩 → 氷結\n\n" +
                "・1体倒すごとに " + (int)BossRush.RestSeconds + " 秒の休憩（ポーション使用可）。その後、次のボスの部屋へ運ばれます\n" +
                "・全員倒すと " + BossRush.RewardCoins + " コインとクリア表示。ボスの通常のドロップも出ます\n" +
                "・途中で力尽きたら拠点へ戻ります（素材は失いません）\n" +
                "・ダンジョンのクリア回数・解放条件には影響しません\n" +
                "・雑魚は出ません。ボスは各ダンジョンの地下1階相当の強さです");
            if (!BossRush.Unlocked)
            {
                GUI.Label(new Rect(20f, 480f, 920f, 30f), "石の地下迷宮を1回クリアすると挑戦できます。");
                return;
            }
            if (GUI.Button(new Rect(20f, 500f, 300f, 44f), "挑戦する"))
            {
                Close();
                BossRush.TryStart();
            }
        }
    }
}
