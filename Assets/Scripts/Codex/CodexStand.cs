using KazGame.Core;
using KazGame.Forge;
using KazGame.GameLoop;
using KazGame.UI;
using UnityEngine;
using DungeonBootstrap = KazGame.Dungeon.DungeonBootstrap;

namespace KazGame.Codex
{
    /// <summary>キャンプの図鑑台。台に本を置いた簡易モデル（当たり判定なし）。見て右クリックで開く。</summary>
    public class CodexStand : MonoBehaviour
    {
        // 泉(-3,-14)・店(-4.5,-17) からそれぞれ約3.5m離した西側
        static readonly Vector3 Position = new Vector3(-6.5f, 0f, -14f);
        GameObject root;
        bool aiming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("CodexStand").AddComponent<CodexStand>(); }

        void Start()
        {
            root = new GameObject("CodexStandModel");
            root.transform.position = Position;
            root.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // 正面をキャンプ中央(+X)へ
            Color wood = new Color(0.38f, 0.22f, 0.1f), dark = new Color(0.22f, 0.13f, 0.06f);
            Color cover = new Color(0.45f, 0.08f, 0.12f), paper = new Color(0.92f, 0.88f, 0.72f);

            Box(dark, 0f, 0.06f, 0f, 0.7f, 0.12f, 0.55f, 0f);
            Box(wood, 0f, 0.5f, 0f, 0.22f, 0.8f, 0.22f, 0f);
            // 手前が低くなるように傾けた天板と、開いた本
            var top = new GameObject("Top").transform;
            top.SetParent(root.transform, false);
            top.localPosition = new Vector3(0f, 0.98f, 0f);
            top.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            Box(wood, 0f, 0f, 0f, 0.95f, 0.1f, 0.65f, 0f, top);
            Box(cover, 0f, 0.075f, 0f, 0.8f, 0.05f, 0.52f, 0f, top);
            Box(paper, -0.19f, 0.125f, 0f, 0.36f, 0.05f, 0.46f, -4f, top);
            Box(paper, 0.19f, 0.125f, 0f, 0.36f, 0.05f, 0.46f, 4f, top);
            for (int i = 0; i < 4; i++)
            {
                Box(dark, -0.19f, 0.155f, 0.14f - i * 0.09f, 0.26f, 0.008f, 0.018f, -4f, top);
                Box(dark, 0.19f, 0.155f, 0.14f - i * 0.09f, 0.26f, 0.008f, 0.018f, 4f, top);
            }
        }

        void Box(Color c, float x, float y, float z, float sx, float sy, float sz, float roll, Transform parent = null)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent != null ? parent : root.transform, false);
            g.transform.localPosition = new Vector3(x, y, z);
            g.transform.localRotation = Quaternion.Euler(0f, 0f, roll);
            g.transform.localScale = new Vector3(sx, sy, sz);
            g.GetComponent<Renderer>().sharedMaterial = new Material(KazGame.Dungeon.ChestTextureData.GetWoodMaterial()) { mainTexture = null, color = c };
        }

        void Update()
        {
            if (root == null) return;
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            if (root.activeSelf == dungeon) root.SetActive(!dungeon);
            aiming = false;
            Camera cam = Camera.main;
            if (dungeon || cam == null || ForgeUI.IsOpen || InventoryUI.IsOpen || DungeonSelectMenu.IsOpen || !CursorLockController.IsLocked) return;
            Vector3 to = Position + Vector3.up - cam.transform.position;
            aiming = to.magnitude < 2.8f && Vector3.Angle(cam.transform.forward, to) < 30f;
            if (!aiming || !InteractClick.TapThisFrame || InteractClick.ConsumedThisFrame) return;
            ForgeUI ui = FindAnyObjectByType<ForgeUI>();
            if (ui == null) return;
            InteractClick.Consume();
            ui.OpenCodex();
        }

        void OnGUI()
        {
            if (!aiming || ForgeUI.IsOpen) return;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            GUI.Label(new Rect(Screen.width * 0.5f - 150f, Screen.height * 0.5f + 30f, 300f, 34f), "[右クリック] 図鑑", style);
        }
    }
}
