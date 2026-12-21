using System.Collections.Generic;
using KazGame.Items;
using UnityEngine;

namespace KazGame.Food
{
    public sealed class FoodIngredient
    {
        public readonly string Id;
        public readonly string NameJa;
        public readonly int Count;

        public FoodIngredient(string id, string nameJa, int count)
        {
            Id = id;
            NameJa = nameJa;
            Count = count;
        }
    }

    public sealed class FoodRecipe
    {
        public readonly string NameJa;
        public readonly float Mp;
        public readonly FoodIngredient[] Ingredients;

        public FoodRecipe(string nameJa, float mp, params FoodIngredient[] ingredients)
        {
            NameJa = nameJa;
            Mp = mp;
            Ingredients = ingredients;
        }
    }

    /// <summary>食べ物のレシピと所持数。素材インベントリとは別管理。</summary>
    public static class FoodPouch
    {
        public const int MaxTotal = 5;

        // 回復量の小さい順に並べること(TryTakeSmallestがこの順に食べる)
        public static readonly FoodRecipe[] Recipes =
        {
            new FoodRecipe("ゼリー菓子", 25f,
                new FoodIngredient("slime_jelly", "スライムゼリー", 2)),
            new FoodRecipe("魔力キャンディ", 60f,
                new FoodIngredient("mana_crystal", "魔力結晶", 1),
                new FoodIngredient("slime_jelly", "スライムゼリー", 1)),
            new FoodRecipe("コアステーキ", 120f,
                new FoodIngredient("slime_core", "スライムコア", 1)),
        };

        static readonly int[] counts = new int[Recipes.Length];

        public static int Total
        {
            get
            {
                int total = 0;
                foreach (int c in counts) total += c;
                return total;
            }
        }

        public static int CountOf(int index)
        {
            return counts[index];
        }

        public static bool CanCraft(int index)
        {
            PlayerInventory inventory = PlayerInventory.Instance;
            if (inventory == null || Total >= MaxTotal) return false;
            foreach (FoodIngredient ing in Recipes[index].Ingredients)
                if (inventory.CountMaterial(ing.Id) < ing.Count) return false;
            return true;
        }

        public static bool TryCraft(int index)
        {
            // 全素材が足りることを先に確認してから消費する(片方だけ減るのを防ぐ)
            if (!CanCraft(index)) return false;
            foreach (FoodIngredient ing in Recipes[index].Ingredients)
                if (!PlayerInventory.Instance.ConsumeMaterial(ing.Id, ing.Count)) return false;
            counts[index]++;
            return true;
        }

        public static bool TryTakeSmallest(out FoodRecipe recipe)
        {
            for (int i = 0; i < Recipes.Length; i++)
            {
                if (counts[i] <= 0) continue;
                counts[i]--;
                recipe = Recipes[i];
                return true;
            }
            recipe = null;
            return false;
        }

        // Domain Reload無効の設定でも前回の所持数が残らないようにする
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            System.Array.Clear(counts, 0, counts.Length);
        }
    }
}
