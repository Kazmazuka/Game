using System.Collections.Generic;
using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Floors;
using KazGame.Food;
using KazGame.Forge;
using KazGame.Items;
using KazGame.Magic;
using KazGame.Player;
using KazGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Blessing
{
    /// <summary>祝福の祭壇の配置・見た目・選択メニュー・現在のバフ表示。</summary>
    [DefaultExecutionOrder(-900)] // 足元のドロップ拾いより先に右クリックを受ける
    public class BlessingAltar : MonoBehaviour
    {
        public const float Chance = 0.5f;
        public const int Price = 50;

        /// <summary>選択メニューを開いているか。</summary>
        public static bool IsOpen { get; private set; }

        GameObject altar;
        Transform crystal;
        Material stone, glow;
        Texture2D stoneTexture;
        bool pending, used, aiming, reenableLock;
        int openedFrame;
        float previousTimeScale = 1f;
        CursorLockController lockController;
        GUIStyle label;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { IsOpen = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { DontDestroyOnLoad(new GameObject("BlessingAltar").AddComponent<BlessingAltar>().gameObject); }

        void OnEnable() { DungeonBootstrap.DungeonGenerated += OnGenerated; }

        void OnDisable()
        {
            DungeonBootstrap.DungeonGenerated -= OnGenerated;
            Close();
            RestoreLock();
        }

        void Start()
        {
            if (DungeonBootstrap.IsDungeonActive && altar == null) OnGenerated();
        }

        void OnGenerated()
        {
            Close();
            if (altar != null) { altar.SetActive(false); Destroy(altar); altar = null; }
            used = false;
            pending = true; // 階の値が確定する次の Update で配置する
        }

        // ---------------- 配置 ----------------

        void Place()
        {
            DungeonLayout layout = DungeonBootstrap.CurrentLayout;
            if (layout == null || FloorRunManager.CurrentFloor < 2) return;
            var rng = new System.Random(DungeonBootstrap.CurrentSeed ^ 0x0A17A5);
            if (rng.NextDouble() >= Chance) return;

            // 本道の途中の部屋だけ（0=開始、MainPathCount-1=ボス、それ以降=枝の先）
            var rooms = new List<int>();
            for (int i = 1; i < layout.MainPathCount - 1; i++) rooms.Add(i);
            Physics.SyncTransforms();
            while (rooms.Count > 0)
            {
                int pick = rng.Next(rooms.Count);
                DungeonRoom room = layout.Rooms[rooms[pick]];
                Vector3 center = layout.RoomCenterWorld(rooms[pick]);
                rooms.RemoveAt(pick);

                int first = rng.Next(4);
                for (int j = 0; j < 4; j++)
                {
                    int c = (first + j) % 4;
                    int x = c % 2 == 0 ? room.X : room.X + room.W - 1;
                    int z = c / 2 == 0 ? room.Z : room.Z + room.H - 1;
                    if (!AwayFromCorridor(layout, room, x, z)) continue;
                    Vector3 p = DungeonLayout.CellCenterWorld(x, z);
                    if (Physics.CheckSphere(p + Vector3.up * 0.8f, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    Build(p, center - p);
                    return;
                }
            }
        }

        static bool AwayFromCorridor(DungeonLayout layout, DungeonRoom room, int cx, int cz)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                    if (!room.Contains(cx + dx, cz + dz) && layout.IsFloor(cx + dx, cz + dz)) return false;
            return true;
        }

        // ---------------- 見た目 ----------------

        void Build(Vector3 position, Vector3 toCenter)
        {
            if (stone == null) CreateMaterials();
            altar = new GameObject("BlessingAltarModel");
            altar.transform.position = position;
            altar.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg, 0f);

            Box(altar.transform, stone, 0f, 0.1f, 0f, 1.2f, 0.2f, 1.2f);
            Box(altar.transform, stone, 0f, 0.45f, 0f, 0.6f, 0.5f, 0.6f);
            Box(altar.transform, stone, 0f, 0.77f, 0f, 0.95f, 0.14f, 0.95f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Box(altar.transform, stone, sx * 0.48f, 0.35f, sz * 0.48f, 0.18f, 0.5f, 0.18f);

            crystal = new GameObject("Crystal").transform;
            crystal.SetParent(altar.transform, false);
            crystal.localPosition = new Vector3(0f, 1.35f, 0f);
            Box(crystal, glow, 0f, 0f, 0f, 0.22f, 0.22f, 0.22f).localRotation = Quaternion.Euler(45f, 0f, 45f);
            Box(crystal, glow, 0f, 0.2f, 0f, 0.1f, 0.1f, 0.1f).localRotation = Quaternion.Euler(45f, 45f, 0f);
            Box(crystal, glow, 0f, -0.2f, 0f, 0.1f, 0.1f, 0.1f).localRotation = Quaternion.Euler(45f, 45f, 0f);
            Light light = crystal.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.6f, 0.9f, 1f);
            light.range = 5f;
            light.intensity = 2f;
        }

        void CreateMaterials()
        {
            stoneTexture = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var rng = new System.Random(43);
            for (int x = 0; x < 16; x++)
                for (int y = 0; y < 16; y++)
                {
                    float v = 0.48f + (float)rng.NextDouble() * 0.14f;
                    if (y % 8 == 0 || (x + (y / 8) * 4) % 8 == 0) v *= 0.6f; // 目地
                    stoneTexture.SetPixel(x, y, new Color(v, v, v * 1.08f));
                }
            stoneTexture.Apply();
            stone = new Material(ChestTextureData.GetWoodMaterial()) { mainTexture = stoneTexture, color = Color.white };
            Color c = new Color(0.55f, 0.9f, 1f);
            glow = new Material(ChestTextureData.GetWoodMaterial()) { mainTexture = null, color = c };
            glow.EnableKeyword("_EMISSION");
            if (glow.HasProperty("_EmissionColor")) glow.SetColor("_EmissionColor", c * 2f);
        }

        static Transform Box(Transform parent, Material m, float x, float y, float z, float w, float h, float d)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>()); // 動線を塞がない
            g.transform.SetParent(parent, false);
            g.transform.localPosition = new Vector3(x, y, z);
            g.transform.localScale = new Vector3(w, h, d);
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g.transform;
        }

        // ---------------- 操作 ----------------

        static bool OtherUiOpen
        {
            get { return InventoryUI.IsOpen || ForgeUI.IsOpen || FoodCraftPanel.IsOpen || SpellWheel.IsOpen || PlayerHealth.IsDead; }
        }

        void Update()
        {
            aiming = false;
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            if (altar != null && altar.activeSelf != dungeon) altar.SetActive(dungeon);
            if (pending && dungeon) { pending = false; Place(); }

            if (IsOpen)
            {
                Keyboard kb = Keyboard.current;
                Mouse mouse = Mouse.current;
                bool cancel = Time.frameCount != openedFrame
                    && ((kb != null && kb.escapeKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame));
                if (cancel || !dungeon || OtherUiOpen) Close();
                return;
            }

            if (!dungeon || altar == null) return;
            if (crystal != null && crystal.gameObject.activeSelf)
            {
                crystal.localPosition = new Vector3(0f, 1.35f + Mathf.Sin(Time.time * 2f) * 0.08f, 0f);
                crystal.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
            }

            Camera cam = Camera.main;
            if (cam == null || OtherUiOpen || !CursorLockController.IsLocked) return;
            Vector3 to = altar.transform.position + Vector3.up * 0.9f - cam.transform.position;
            aiming = to.magnitude < 3f && Vector3.Angle(cam.transform.forward, to) < 30f
                && EnemyLineClear(cam.transform.position, altar.transform.position + Vector3.up * 0.9f);
            if (!aiming || used || !InteractClick.TapThisFrame || InteractClick.ConsumedThisFrame) return;
            InteractClick.Consume();
            Open();
        }

        static bool EnemyLineClear(Vector3 from, Vector3 to) { return KazGame.Enemies.EnemyBase.LineClear(from, to); }

        void Open()
        {
            IsOpen = true;
            openedFrame = Time.frameCount;
            // 選んでいる間は一時停止し、カーソル管理を止める（インベントリと同方式）
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (!reenableLock)
            {
                lockController = FindAnyObjectByType<CursorLockController>();
                if (lockController != null && lockController.enabled) lockController.enabled = false;
                else lockController = null;
            }
            reenableLock = false;
            CursorLockController.Unlock();
        }

        void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            // 別の画面に切り替わった場合、一時停止とカーソルはその画面に任せる
            if (!InventoryUI.IsOpen) Time.timeScale = previousTimeScale;
            if (!InventoryUI.IsOpen && !ForgeUI.IsOpen && !FoodCraftPanel.IsOpen) CursorLockController.Lock();
            reenableLock = true;
        }

        void LateUpdate()
        {
            if (!IsOpen && reenableLock && !InventoryUI.IsOpen && !ForgeUI.IsOpen && !FoodCraftPanel.IsOpen) RestoreLock();
        }

        void RestoreLock()
        {
            if (lockController != null) lockController.enabled = true;
            reenableLock = false;
        }

        void Choose(BlessingKind kind)
        {
            if (used || LootPouch.Coins < Price) return;
            LootPouch.Coins -= Price;
            BlessingBuffs.Add(kind);
            used = true;
            if (crystal != null) crystal.gameObject.SetActive(false);
            Close();
        }

        // ---------------- 描画 ----------------

        void OnGUI()
        {
            if (!DungeonBootstrap.IsDungeonActive) return;
            float k = Mathf.Max(0.75f, Screen.height / 1080f);
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };

            if (IsOpen) { DrawMenu(k); return; }
            if (OtherUiOpen) return;

            if (BlessingBuffs.Any)
            {
                // ミニマップ（右上、48px下・高さの約24%）のすぐ下
                float map = Mathf.Max(2, Mathf.FloorToInt(Screen.height * 0.24f / 40f)) * 40f;
                Text(new Rect(Screen.width - 260f * k - 10f, 58f + map, 260f * k, 110f * k), BlessingBuffs.Summary(), 17f * k, TextAnchor.UpperRight);
            }
            if (aiming)
                Text(new Rect(0f, Screen.height * 0.5f + 30f, Screen.width, 36f * k),
                    used ? "祝福の祭壇（使用済み）" : "[右クリック] 祝福の祭壇", 22f * k, TextAnchor.MiddleCenter);
        }

        void DrawMenu(float k)
        {
            GUI.depth = -900;
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            var panel = new Rect((Screen.width - 520f * k) * 0.5f, (Screen.height - 380f * k) * 0.5f, 520f * k, 380f * k);
            GUI.color = new Color(0.07f, 0.1f, 0.15f, 0.97f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = old;

            bool enough = LootPouch.Coins >= Price;
            Text(new Rect(panel.x, panel.y + 14f * k, panel.width, 36f * k), "祝福の祭壇", 28f * k, TextAnchor.MiddleCenter);
            Text(new Rect(panel.x, panel.y + 56f * k, panel.width, 28f * k),
                Price + " コインで1つ選ぶ（所持 " + LootPouch.Coins + "）" + (enough ? "" : "　コインが足りない"), 18f * k, TextAnchor.MiddleCenter);

            var button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(20f * k) };
            bool was = GUI.enabled;
            GUI.enabled = enough;
            float x = panel.x + 60f * k, w = panel.width - 120f * k, h = 52f * k, y = panel.y + 100f * k;
            if (GUI.Button(new Rect(x, y, w, h), "攻撃力 +20%（この周回中）", button)) Choose(BlessingKind.Attack);
            if (GUI.Button(new Rect(x, y + 62f * k, w, h), "最大HP +20（この周回中）", button)) Choose(BlessingKind.MaxHp);
            if (GUI.Button(new Rect(x, y + 124f * k, w, h), "移動速度 +10%（この周回中）", button)) Choose(BlessingKind.Speed);
            GUI.enabled = was;
            if (GUI.Button(new Rect(panel.x + 160f * k, panel.yMax - 70f * k, panel.width - 320f * k, 44f * k), "閉じる（Esc）", button)) Close();
        }

        void Text(Rect r, string text, float size, TextAnchor anchor)
        {
            label.fontSize = Mathf.RoundToInt(size);
            label.alignment = anchor;
            label.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, label);
            label.normal.textColor = new Color(0.82f, 0.95f, 1f);
            GUI.Label(r, text, label);
        }

        void OnDestroy()
        {
            if (stone != null) Destroy(stone);
            if (glow != null) Destroy(glow);
            if (stoneTexture != null) Destroy(stoneTexture);
        }
    }
}
