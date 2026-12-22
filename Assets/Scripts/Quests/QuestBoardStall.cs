using KazGame.Core;
using KazGame.Forge;
using KazGame.UI;
using UnityEngine;
using DungeonBootstrap = KazGame.Dungeon.DungeonBootstrap;

namespace KazGame.Quests
{
    /// <summary>キャンプの依頼板。木の板と柱（当たり判定なし）。見て右クリックで開く。</summary>
    public class QuestBoardStall : MonoBehaviour
    {
        static readonly Vector3 Position = new Vector3(4.5f, 0f, -17.5f);
        GameObject root;
        bool aiming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("QuestBoardStall").AddComponent<QuestBoardStall>(); }

        void Start()
        {
            root = new GameObject("QuestBoardModel");
            root.transform.position = Position;
            Color wood = new Color(0.4f, 0.24f, 0.1f), paper = new Color(0.9f, 0.85f, 0.65f);
            Box(wood, -0.9f, 1.1f, 0f, 0.15f, 2.2f, 0.15f);
            Box(wood, 0.9f, 1.1f, 0f, 0.15f, 2.2f, 0.15f);
            Box(wood, 0f, 1.7f, 0f, 2f, 1.2f, 0.12f);
            Box(wood, 0f, 2.4f, 0f, 2.2f, 0.12f, 0.3f);
            for (int i = 0; i < 3; i++) Box(paper, -0.6f + i * 0.6f, 1.7f + (i % 2) * 0.1f, -0.08f, 0.4f, 0.55f, 0.02f);
        }

        void Box(Color c, float x, float y, float z, float sx, float sy, float sz)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root.transform, false);
            g.transform.localPosition = new Vector3(x, y, z);
            g.transform.localScale = new Vector3(sx, sy, sz);
            g.GetComponent<Renderer>().sharedMaterial = new Material(KazGame.Dungeon.ChestTextureData.GetWoodMaterial()) { mainTexture = null, color = c };
        }

        void Update()
        {
            if (root == null) return;
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            if (root.activeSelf == dungeon) root.SetActive(!dungeon);
            Camera cam = Camera.main;
            ForgeUI ui = FindAnyObjectByType<ForgeUI>();
            if (ui != null && !ForgeUI.IsOpen) ui.EndBoard();
            aiming = false;
            if (dungeon || cam == null || ui == null || ForgeUI.IsOpen || InventoryUI.IsOpen || !CursorLockController.IsLocked) return;
            Vector3 to = Position + Vector3.up * 1.7f - cam.transform.position;
            aiming = to.magnitude < 3.4f && Vector3.Angle(cam.transform.forward, to) < 35f;
            if (!aiming || !InteractClick.TapThisFrame || InteractClick.ConsumedThisFrame) return;
            InteractClick.Consume();
            ui.OpenBoard();
        }

        void OnGUI()
        {
            if (!aiming || ForgeUI.IsOpen) return;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            GUI.Label(new Rect(Screen.width * 0.5f - 150f, Screen.height * 0.5f + 30f, 300f, 34f), "[右クリック] 依頼板", style);
        }
    }
}
