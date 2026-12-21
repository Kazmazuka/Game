using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Items
{
    /// <summary>
    /// 床に落ちているドロップ品。ドット絵アイコンを厚み付きメッシュで表示し、ゆっくり回転＋上下に浮遊する。
    /// 照準判定用にトリガーのSphereColliderを持つ（魔法・移動の判定には影響しない）。
    /// </summary>
    public class DroppedItem : MonoBehaviour
    {
        private const float PopDuration = 0.45f;
        private const float PopHeight = 0.7f;

        public static readonly List<DroppedItem> All = new List<DroppedItem>();

        public ItemData Item { get; private set; }

        private Transform visual;
        private Vector3 startPos;
        private Vector3 landPos;
        private float age;
        private float phase;
        private float rescueTimer;

        public static void ResetStatics()
        {
            All.Clear();
        }

        /// <summary>ラベルを出す基準点（アイコンの少し上）。</summary>
        public Vector3 LabelWorldPosition
        {
            get { return transform.position + Vector3.up * (ItemSettings.HoverHeight + 0.42f); }
        }

        public void Init(ItemData item, Vector3 start, Vector3 land)
        {
            Item = item;
            startPos = start;
            landPos = land;
            phase = Random.value * Mathf.PI * 2f;
            transform.position = start;

            GameObject visualObject = new GameObject("Visual");
            visual = visualObject.transform;
            visual.SetParent(transform, false);
            visual.localPosition = new Vector3(0f, ItemSettings.HoverHeight, 0f);
            visual.localRotation = Quaternion.Euler(0f, Random.value * 360f, 0f);

            Mesh mesh = ItemIconFactory.GetMesh(item);
            Material material = ItemIconFactory.GetMaterial();
            if (mesh != null && material != null)
            {
                visualObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = visualObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, ItemSettings.HoverHeight, 0f);
            col.radius = 0.5f;
        }

        private void OnEnable()
        {
            All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;

            // 出現時: 倒れた場所から着地点へ小さく弾む
            if (age < PopDuration)
            {
                float t = age / PopDuration;
                Vector3 p = Vector3.Lerp(startPos, landPos, t);
                p.y += Mathf.Sin(t * Mathf.PI) * PopHeight;
                transform.position = p;
            }
            else
            {
                transform.position = landPos;

                // 万一壁に埋まっていたら、開けた床へ救出する（拾えない事故防止）
                rescueTimer -= dt;
                if (rescueTimer <= 0f)
                {
                    rescueTimer = 0.5f;
                    Vector3 hover = landPos + Vector3.up * ItemSettings.HoverHeight;
                    if (!DropSystem.IsClear(hover))
                    {
                        landPos = DropSystem.FindClearLand(landPos, landPos);
                        transform.position = landPos;
                    }
                }
            }

            if (visual != null)
            {
                visual.Rotate(0f, ItemSettings.SpinSpeed * dt, 0f, Space.World);
                float bob = Mathf.Sin(Time.time * ItemSettings.BobSpeed + phase) * ItemSettings.BobAmplitude;
                visual.localPosition = new Vector3(0f, ItemSettings.HoverHeight + bob, 0f);
            }
        }
    }
}
