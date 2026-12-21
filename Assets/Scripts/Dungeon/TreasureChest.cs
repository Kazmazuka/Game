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

            // 箱本体 1.2 x 0.5 x 0.8（前面が +Z）
            MakePart("Body", transform, cube, wood, new Vector3(0f, 0.25f, 0f), new Vector3(1.2f, 0.5f, 0.8f));

            // 蓋は背面上辺をヒンジにして回転
            GameObject pivotGo = new GameObject("LidPivot");
            _lidPivot = pivotGo.transform;
            _lidPivot.SetParent(transform, false);
            _lidPivot.localPosition = new Vector3(0f, 0.5f, -0.4f);

            MakePart("Lid", _lidPivot, cube, wood, new Vector3(0f, 0.125f, 0.4f), new Vector3(1.2f, 0.25f, 0.8f));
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
            IsOpened = true;
            StartCoroutine(OpenRoutine());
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
            int count = rng.Next(2, 5); // 2..4個
            Vector3 front = transform.forward;
            front.y = 0f;
            if (front.sqrMagnitude < 0.0001f) front = Vector3.forward;
            front.Normalize();

            for (int i = 0; i < count; i++)
            {
                // 素材が基本。1個目は必ず素材、2個目以降は35%で武器。
                bool weapon = i > 0 && rng.NextDouble() < 0.35;

                float angle = (count == 1) ? 0f : Mathf.Lerp(-65f, 65f, i / (float)(count - 1));
                Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * front;
                Vector3 pos = transform.position + dir * DropRadius + Vector3.up * 0.7f;

                try
                {
                    if (weapon)
                    {
                        var w = ItemDatabase.RollWeapon();
                        if ((object)w != null) DropSystem.SpawnItem(w, pos);
                    }
                    else
                    {
                        var m = ItemDatabase.RollMaterial();
                        if ((object)m != null) DropSystem.SpawnItem(m, pos);
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("[Dungeon] 宝箱のドロップ生成に失敗: " + ex.Message);
                }
            }
        }
    }
}
