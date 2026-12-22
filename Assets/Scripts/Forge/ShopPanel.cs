using KazGame.Items;
using UnityEngine;

namespace KazGame.Forge
{
    /// <summary>店の画面。ForgeUI のカーソル解放・他UIとの排他をそのまま使う。</summary>
    public partial class ForgeUI
    {
        private static readonly string[] PotionNames = { "回復ポーション", "大回復ポーション", "全回復ポーション" };
        private static readonly int[] PotionPrices = { 30, 80, 200 };
        private static readonly string[] GoodsIds = { "slime_jelly", "slime_goo", "old_gear", "mana_crystal", "slime_core", "royal_core", "wind_feather", "earth_crystal" };
        private static readonly int[] GoodsPrices = { 8, 8, 15, 40, 80, 200, 35, 70 };
        private Vector2 sellScroll;
        private ItemData confirmSell;

        private static int SellPrice(ItemData i)
        {
            int r = Mathf.Clamp(i.Rarity, 1, 5) - 1;
            if (!i.IsWeapon) return new[] { 2, 4, 10, 20, 50 }[r];
            int price = new[] { 10, 30, 70, 150, 300 }[r];
            if (i.MaterialOnly) price /= 2;
            return price + 5 * i.AttachedSpells.Count;
        }

        private bool Pay(int price)
        {
            if (LootPouch.Coins < price) { message = "コインが足りません（必要 " + price + " / 所持 " + LootPouch.Coins + "）"; return false; }
            LootPouch.Coins -= price;
            return true;
        }

        private void DrawShop(PlayerInventory inv)
        {
            GUI.Label(new Rect(20f, 12f, 500f, 28f), "店　　所持コイン: " + LootPouch.Coins);
            if (GUI.Button(new Rect(840f, 10f, 100f, 30f), "閉じる")) Close();

            float y = 50f;
            for (int i = 0; i < PotionNames.Length; i++, y += 36f)
                if (GUI.Button(new Rect(20f, y, 430f, 32f), "買う " + PotionNames[i] + "  " + PotionPrices[i] + "コイン（所持 " + LootPouch.Potions[i] + "）") && Pay(PotionPrices[i]))
                {
                    LootPouch.Potions[i]++;
                    message = PotionNames[i] + " を買いました。";
                }
            y += 10f;
            for (int i = 0; i < GoodsIds.Length; i++, y += 36f)
            {
                ItemData goods = ItemDatabase.CreateMaterial(GoodsIds[i]);
                if (goods == null || !GUI.Button(new Rect(20f, y, 430f, 32f), "買う " + goods.DisplayName + "  " + GoodsPrices[i] + "コイン（所持 " + inv.CountMaterial(GoodsIds[i]) + "）")) continue;
                if (LootPouch.Coins < GoodsPrices[i]) Pay(GoodsPrices[i]);
                else if (inv.Add(goods)) { Pay(GoodsPrices[i]); message = goods.DisplayName + " を買いました。"; }
                else message = "持ち物がいっぱいです。";
            }

            GUI.Label(new Rect(490f, 50f, 450f, 24f), "売る（食べ物の素材も上の素材です）");
            sellScroll = GUI.BeginScrollView(new Rect(490f, 76f, 450f, 440f), sellScroll, new Rect(0f, 0f, 430f, inv.Items.Count * 36f));
            ItemData sold = null;
            for (int i = 0; i < inv.Items.Count; i++)
            {
                ItemData item = inv.Items[i];
                bool equipped = inv.IsEquipped(item);
                string label = item.DisplayName + (item.IsWeapon ? " ★" + item.Rarity : " x" + item.Count)
                    + (equipped ? "［装備中は売れません］" : confirmSell == item ? "　もう一度押すと売却" : "") + "　" + SellPrice(item) + "コイン";
                GUI.enabled = !equipped;
                if (GUI.Button(new Rect(0f, i * 36f, 430f, 32f), label))
                {
                    if (item.IsWeapon && confirmSell != item) confirmSell = item;
                    else sold = item;
                }
                GUI.enabled = true;
            }
            GUI.EndScrollView();

            if (sold != null)
            {
                int price = SellPrice(sold);
                bool ok = sold.IsWeapon ? inv.Remove(sold) : inv.ConsumeMaterial(sold.Id, 1);
                if (ok) { LootPouch.Coins += price; KazGame.Achievements.AchievementData.AddCoins(price); message = sold.DisplayName + " を " + price + " コインで売りました。"; }
                confirmSell = null;
            }
            GUI.Label(new Rect(20f, 562f, 920f, 24f), message);
        }
    }
}
