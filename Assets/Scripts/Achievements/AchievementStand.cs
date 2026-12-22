using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Forge;
using KazGame.GameLoop;
using KazGame.UI;
using UnityEngine;

namespace KazGame.Achievements
{
    /// <summary>キャンプの実績ボード（当たり判定なし）。見て右クリックで開く。</summary>
    public class AchievementStand : MonoBehaviour
    {
        // 鍛冶の東側。他の施設を移動・追加した場合はここだけ調整する
        static readonly Vector3 Position = new Vector3(7f, 0f, -14.5f);
        GameObject root;
        bool aiming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("AchievementStand").AddComponent<AchievementStand>(); }

        void Start()
        {
            root = new GameObject("AchievementBoardModel");
            root.transform.position = Position;
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // 正面（ローカル-Z）をキャンプ中央(-X)へ
            Color wood = new Color(0.32f, 0.18f, 0.08f), dark = new Color(0.14f, 0.1f, 0.09f);
            Color gold = new Color(1f, 0.76f, 0.2f), red = new Color(0.6f, 0.1f, 0.12f);

            Box(wood, -0.62f, 0.95f, 0f, 0.12f, 1.9f, 0.12f);
            Box(wood, 0.62f, 0.95f, 0f, 0.12f, 1.9f, 0.12f);
            Box(dark, 0f, 1.3f, 0f, 1.2f, 0.9f, 0.08f);
            Box(wood, 0f, 1.8f, 0f, 1.4f, 0.1f, 0.14f);
            // 盾形のメダルを3列×2段
            for (int i = 0; i < 6; i++)
            {
                float x = -0.36f + (i % 3) * 0.36f, y = 1.5f - (i / 3) * 0.38f;
                Box(red, x - 0.04f, y + 0.08f, -0.05f, 0.05f, 0.12f, 0.02f);
                Box(red, x + 0.04f, y + 0.08f, -0.05f, 0.05f, 0.12f, 0.02f);
                Box(gold, x, y - 0.05f, -0.06f, 0.16f, 0.16f, 0.03f);
            }
        }

        void Box(Color c, float x, float y, float z, float sx, float sy, float sz)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root.transform, false);
            g.transform.localPosition = new Vector3(x, y, z);
            g.transform.localScale = new Vector3(sx, sy, sz);
            g.GetComponent<Renderer>().sharedMaterial = new Material(ChestTextureData.GetWoodMaterial()) { mainTexture = null, color = c };
        }

        void Update()
        {
            if (root == null) return;
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            if (root.activeSelf == dungeon) root.SetActive(!dungeon);
            aiming = false;
            Camera cam = Camera.main;
            if (dungeon || cam == null || ForgeUI.IsOpen || InventoryUI.IsOpen || DungeonSelectMenu.IsOpen || !CursorLockController.IsLocked) return;
            Vector3 to = Position + Vector3.up * 1.3f - cam.transform.position;
            aiming = to.magnitude < 3f && Vector3.Angle(cam.transform.forward, to) < 30f;
            if (!aiming || !InteractClick.TapThisFrame || InteractClick.ConsumedThisFrame) return;
            ForgeUI ui = FindAnyObjectByType<ForgeUI>();
            if (ui == null) return;
            InteractClick.Consume();
            ui.OpenAchievements();
        }

        void OnGUI()
        {
            if (!aiming || ForgeUI.IsOpen) return;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            GUI.Label(new Rect(Screen.width * 0.5f - 150f, Screen.height * 0.5f + 30f, 300f, 34f), "[右クリック] 実績ボード", style);
        }
    }
}
