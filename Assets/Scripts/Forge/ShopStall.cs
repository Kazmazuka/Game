using System.Collections.Generic;
using KazGame.Dungeon;
using KazGame.Magic;
using KazGame.Player;
using KazGame.Weapons;
using UnityEngine.InputSystem;
using KazGame.Core;
using KazGame.Items;
using KazGame.UI;
using UnityEngine;
using DungeonBootstrap = KazGame.Dungeon.DungeonBootstrap;

namespace KazGame.Forge
{
    /// <summary>キャンプの屋台。近くで見て右クリックすると店を開く。</summary>
    public class ShopStall : MonoBehaviour
    {
        static readonly Vector3 Position = new Vector3(-4.5f, 0f, -17f);
        GameObject stall;
        bool aiming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("ShopSystem").AddComponent<ShopStall>(); }

        void Start()
        {
            stall = new GameObject("ShopStall");
            stall.transform.position = Position;
            Color wood = new Color(0.4f, 0.24f, 0.1f), red = new Color(0.75f, 0.1f, 0.1f);
            Box(wood, 0f, 0.5f, 0f, 2f, 1f, 0.7f);
            Box(wood, -0.95f, 1.4f, 0f, 0.12f, 1.9f, 0.12f);
            Box(wood, 0.95f, 1.4f, 0f, 0.12f, 1.9f, 0.12f);
            for (int i = 0; i < 7; i++) Box(i % 2 == 0 ? red : Color.white, -0.9f + i * 0.3f, 2.4f, 0f, 0.3f, 0.12f, 1.1f);
            // 店番
            Box(new Color(0.2f, 0.35f, 0.6f), 0f, 1.2f, -0.55f, 0.55f, 0.8f, 0.3f);
            Box(new Color(0.9f, 0.7f, 0.55f), 0f, 1.8f, -0.55f, 0.38f, 0.38f, 0.35f);
            for (int i = 0; i < 3; i++) Box(i == 0 ? red : i == 1 ? Color.green : Color.yellow, -0.6f + i * 0.35f, 1.12f, 0.1f, 0.16f, 0.24f, 0.16f);
        }

        void Box(Color c, float x, float y, float z, float sx, float sy, float sz)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.transform.SetParent(stall.transform, false);
            g.transform.localPosition = new Vector3(x, y, z);
            g.transform.localScale = new Vector3(sx, sy, sz);
            var m = new Material(KazGame.Dungeon.ChestTextureData.GetWoodMaterial()) { mainTexture = null, color = c };
            g.GetComponent<Renderer>().sharedMaterial = m;
        }

        void Update()
        {
            if (stall == null) return;
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            if (stall.activeSelf == dungeon) stall.SetActive(!dungeon);
            Camera cam = Camera.main;
            aiming = false;
            if (dungeon || cam == null || ForgeUI.IsOpen || InventoryUI.IsOpen || !CursorLockController.IsLocked) return;
            Vector3 to = Position + Vector3.up - cam.transform.position;
            aiming = to.magnitude < 3.2f && Vector3.Angle(cam.transform.forward, to) < 35f;
            if (!aiming || !InteractClick.TapThisFrame || InteractClick.ConsumedThisFrame) return;
            var ui = FindAnyObjectByType<ForgeUI>();
            if (ui == null) return;
            InteractClick.Consume();
            ui.OpenShop();
        }

        void OnGUI()
        {
            if (!aiming || ForgeUI.IsOpen) return;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            GUI.Label(new Rect(Screen.width * 0.5f - 150f, Screen.height * 0.5f + 30f, 300f, 34f), "[右クリック] 店", style);
        }
    }
}
