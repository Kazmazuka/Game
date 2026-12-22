using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using KazGame.Items;

namespace KazGame.Dungeon
{
    /// <summary>
    /// 宝箱。見た目（箱＋蓋＋錠前）はコードで生成。Open() で蓋が回転し、
    /// 蓋が開き始めてから数フレーム後に中身（武器/素材 2〜4個）をDropSystem.SpawnItemで出す。
    /// 近接判定とEキー入力は ChestInteractor 側が行う。
    /// </summary>
    public sealed class TreasureChest : MonoBehaviour
    {
        /// <summary>現在アクティブな宝箱の一覧（ChestInteractorが参照）。</summary>
        public static readonly List<TreasureChest> All = new List<TreasureChest>();

        const float OpenAngle = 110f;
        const float OpenDuration = 0.55f;
        const float SpawnDelay = 0.35f;   // 蓋が開き始めてから中身を出すまでの秒数（同フレームでは絶対に出さない）
        const float DropRadius = 1.2f;

        static Mesh s_cube;

        public bool IsOpened { get; private set; }

        Transform _lidPivot;
        int _contentSeed;

        public static TreasureChest Create(Transform parent, Vector3 position, float yawDegrees, int contentSeed)
        {
            GameObject go = new GameObject("TreasureChest");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

            TreasureChest chest = go.AddComponent<TreasureChest>();
            chest._contentSeed = contentSeed;
            chest.BuildVisual();
            KazGame.Enemies.MimicDisguise.Roll(chest, contentSeed);
            return chest;
        }

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDisable()
        {
            All.Remove(this);
        }

        // ---------------- 見た目 ----------------

        void BuildVisual()
        {
            Mesh cube = GetCubeMesh();
            Material wood = ChestTextureData.GetWoodMaterial();
            Material gold = ChestTextureData.GetLockMaterial();

            // 箱本体 1.2 x 0.5 x 0.8（前面が +Z）。中身は空洞: 底板＋四方の壁板で作り、内側は暗い内張り
            Material inner = ChestTextureData.GetInnerMaterial();
            const float t = 0.08f; // 板厚
            MakePart("Bottom", transform, cube, wood, new Vector3(0f, t * 0.5f, 0f), new Vector3(1.2f, t, 0.8f));
            MakePart("WallFront", transform, cube, wood, new Vector3(0f, 0.25f, 0.4f - t * 0.5f), new Vector3(1.2f, 0.5f, t));
            MakePart("WallBack", transform, cube, wood, new Vector3(0f, 0.25f, -0.4f + t * 0.5f), new Vector3(1.2f, 0.5f, t));
            MakePart("WallLeft", transform, cube, wood, new Vector3(-0.6f + t * 0.5f, 0.25f, 0f), new Vector3(t, 0.5f, 0.8f - t * 2f));
            MakePart("WallRight", transform, cube, wood, new Vector3(0.6f - t * 0.5f, 0.25f, 0f), new Vector3(t, 0.5f, 0.8f - t * 2f));
            // 空洞の底（暗くして深さを見せる）
            MakePart("InnerBottom", transform, cube, inner, new Vector3(0f, t + 0.01f, 0f), new Vector3(1.2f - t * 2f, 0.02f, 0.8f - t * 2f));

            // 蓋は背面上辺をヒンジにして回転
            GameObject pivotGo = new GameObject("LidPivot");
            _lidPivot = pivotGo.transform;
            _lidPivot.SetParent(transform, false);
            _lidPivot.localPosition = new Vector3(0f, 0.5f, -0.4f);

            // 蓋も中空（天板＋縁）にして、開いた時に裏側が空洞に見えるようにする
            MakePart("LidTop", _lidPivot, cube, wood, new Vector3(0f, 0.25f - t * 0.5f, 0.4f), new Vector3(1.2f, t, 0.8f));
            MakePart("LidFront", _lidPivot, cube, wood, new Vector3(0f, 0.125f, 0.8f - t * 0.5f), new Vector3(1.2f, 0.25f, t));
            MakePart("LidBack", _lidPivot, cube, wood, new Vector3(0f, 0.125f, t * 0.5f), new Vector3(1.2f, 0.25f, t));
            MakePart("LidLeft", _lidPivot, cube, wood, new Vector3(-0.6f + t * 0.5f, 0.125f, 0.4f), new Vector3(t, 0.25f, 0.8f - t * 2f));
            MakePart("LidRight", _lidPivot, cube, wood, new Vector3(0.6f - t * 0.5f, 0.125f, 0.4f), new Vector3(t, 0.25f, 0.8f - t * 2f));
            MakePart("Lock", _lidPivot, cube, gold, new Vector3(0f, 0.02f, 0.83f), new Vector3(0.2f, 0.26f, 0.06f));

            // すり抜け防止の当たり判定は親に1つだけ
            BoxCollider bc = gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.375f, 0f);
            bc.size = new Vector3(1.2f, 0.75f, 0.8f);
        }

        static void MakePart(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Vector3 localScale)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = localScale;
            MeshFilter mf = g.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
        }

        static Mesh GetCubeMesh()
        {
            if (s_cube == null)
            {
                GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s_cube = tmp.GetComponent<MeshFilter>().sharedMesh;
                DestroyImmediate(tmp); // 一時コライダーを残さないため即時破棄
            }
            return s_cube;
        }

        // ---------------- 開封 ----------------

        public void Open()
        {
            if (IsOpened) return;
            var mimic = GetComponent<KazGame.Enemies.MimicDisguise>();
            if (mimic != null && mimic.TryReveal()) return;
            IsOpened = true;
            StartCoroutine(OpenRoutine());
            KazGame.Achievements.AchievementData.AddChest();
        }

        IEnumerator OpenRoutine()
        {
            // 最初のフレームは必ず待つ（Eキー押下と同フレームで中身を出さない）
            yield return null;

            float t = 0f;
            bool spawned = false;
            while (t < OpenDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / OpenDuration);
                float e = 1f - (1f - k) * (1f - k);
                _lidPivot.localRotation = Quaternion.Euler(-OpenAngle * e, 0f, 0f);

                if (!spawned && t >= SpawnDelay)
                {
                    spawned = true;
                    SpawnContents();
                }
                yield return null;
            }

            _lidPivot.localRotation = Quaternion.Euler(-OpenAngle, 0f, 0f);
            if (!spawned) SpawnContents();
        }

        void SpawnContents()
        {
            System.Random rng = new System.Random(_contentSeed);
            // 素材は出ない。コインは確定、武器30%、ポーション35%
            CoinDrop.Spawn(transform.position + transform.forward * 1.2f, rng.Next(15, 31));
            if (rng.NextDouble() < 0.35 * DungeonTheme.RewardFactor * FrozenTheme.Reward) LootPouch.Potions[rng.Next(10) < 6 ? 0 : rng.Next(4) < 3 ? 1 : 2]++;
            if (rng.NextDouble() < 0.30 * DungeonTheme.RewardFactor * FrozenTheme.Reward)
            {
                Vector3 front = transform.forward; front.y = 0f;
                var w = ItemDatabase.RollWeapon();
                if (w != null) DropSystem.SpawnItem(w, transform.position + front.normalized * DropRadius + Vector3.up * 0.7f);
            }
        }
    }
}
