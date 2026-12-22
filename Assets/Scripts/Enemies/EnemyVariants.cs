// =============================================================================
//  EnemyVariants.cs  (Round 23 / 新規)
//  新種の抽選（通常配置の一部を差し替える）と、流用モデルの色替え。
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Floors;

namespace KazGame.Enemies
{
    public static class EnemyVariants
    {
        /// <summary>敵全体（配置枠＋生存スライム）に占める目標割合。</summary>
        public const float ArcherRatio = 0.15f;
        public const float ChargerRatio = 0.15f;

        static VoxelMaterialFactory materials;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { materials = null; }

        public static bool ArcherAllowed
        {
            get { return FloorRunManager.CurrentFloor >= 2 || DungeonTheme.IsSecond || DungeonTheme.IsThird; }
        }

        /// <summary>
        /// EnemySpawner が配置し終えた直後に呼ぶ。root の子（スケルトン・ゴブリン・コウモリ）の一部を新種に置き換える。
        /// 乱数は別系統なので、配置位置と差し替えられなかった敵は従来と同じになる。
        /// </summary>
        public static void Apply(Transform root, int seed)
        {
            var slots = new List<Transform>();
            foreach (Transform t in root) slots.Add(t);
            if (slots.Count == 0) return;

            var rng = new System.Random(seed ^ 0x23C0DE);
            int total = slots.Count + Object.FindObjectsByType<EnemySlime>().Length;
            int archers = ArcherAllowed ? Quota(total * ArcherRatio, rng) : 0;
            int chargers = Quota(total * ChargerRatio, rng);

            // 種類ごとの残り数。各種の最後の1体はなるべく残す（全種が出る挙動を保つ）
            var left = new Dictionary<string, int>();
            foreach (Transform t in slots)
            {
                int n;
                left.TryGetValue(t.name, out n);
                left[t.name] = n + 1;
            }

            for (int i = slots.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                Transform t = slots[i]; slots[i] = slots[j]; slots[j] = t;
            }

            for (int i = 0; i < archers; i++) Replace(slots, left, true);
            for (int i = 0; i < chargers; i++) Replace(slots, left, false);
            EnemyDarkMage.ReplaceSome(slots, left, total, rng);
        }

        /// <summary>端数を確率にして丸める（期待値が expected に一致する）。</summary>
        static int Quota(float expected, System.Random rng)
        {
            int n = Mathf.FloorToInt(expected);
            if (rng.NextDouble() < expected - n) n++;
            return n;
        }

        static void Replace(List<Transform> slots, Dictionary<string, int> left, bool archer)
        {
            if (slots.Count == 0) return;
            int pick = 0;
            for (int i = 0; i < slots.Count; i++)
                if (left[slots[i].name] > 1) { pick = i; break; }

            Transform old = slots[pick];
            slots.RemoveAt(pick);
            left[old.name]--;

            Vector3 pos = old.position;
            if (old.GetComponent<EnemyBat>() != null) pos.y -= EnemyBat.HoverHeight; // 飛行分を戻す

            var go = new GameObject(archer ? "SkeletonArcher" : "ChargerGoblin");
            go.transform.SetParent(old.parent, false);
            go.transform.position = pos; // Awake が home を記録するので先に置く
            go.transform.rotation = old.rotation;

            old.gameObject.SetActive(false); // EnemyBase.All とイベント購読から即座に外す
            Object.Destroy(old.gameObject);

            if (archer) go.AddComponent<EnemySkeletonArcher>();
            else go.AddComponent<EnemyGoblinCharger>();
        }

        /// <summary>組み立て済みのボクセルモデルを target 色へ寄せる。発光部と暗い穴はそのまま。</summary>
        public static void Tint(Transform root, Color target, float amount)
        {
            if (materials == null) materials = new VoxelMaterialFactory();
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
            {
                Material m = r.sharedMaterial;
                if (m == null || m.IsKeywordEnabled("_EMISSION")) continue;
                Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                if (c.maxColorComponent < 0.15f) continue;
                r.sharedMaterial = materials.Get(Color.Lerp(c, target, amount));
            }
        }
    }
}
