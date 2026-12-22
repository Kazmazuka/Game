using System.Collections.Generic;
using KazGame.Core;
using KazGame.Difficulty;
using KazGame.Dungeon;
using KazGame.Floors;
using KazGame.Food;
using KazGame.Forge;
using KazGame.GameLoop;
using KazGame.Magic;
using KazGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.UI
{
    /// <summary>
    /// ダンジョン内の霧式ミニマップ（右上）と拡大マップ（M）。DungeonBootstrap.CurrentLayout を読むだけで、
    /// ゲーム側の状態は変えない。探索状態はレイアウトが作り直されるたびに消える。セーブしない。
    /// </summary>
    public class DungeonMinimap : MonoBehaviour
    {
        const int W = DungeonLayout.GridW, H = DungeonLayout.GridH;

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 RoomColor = new Color32(170, 168, 185, 235);
        static readonly Color32 CorridorColor = new Color32(125, 122, 140, 235);
        static readonly Color32 WallColor = new Color32(235, 230, 210, 255);
        static readonly Color BossColor = new Color(0.85f, 0.15f, 0.15f, 1f);
        static readonly Color StairColor = new Color(0.15f, 0.7f, 0.3f, 1f);

        DungeonLayout layout;
        readonly bool[,] explored = new bool[W, H];
        Texture2D map, arrow;
        bool big, dirty;
        FloorPortal portal;
        float portalPoll;
        CursorLockController lockController;
        bool lockDisabled;
        GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { DontDestroyOnLoad(new GameObject("DungeonMinimap").AddComponent<DungeonMinimap>().gameObject); }

        void Awake()
        {
            map = NewTexture(W, H);
            arrow = BuildArrow();
        }

        void OnDestroy()
        {
            RestoreLockController();
            if (map != null) Destroy(map);
            if (arrow != null) Destroy(arrow);
        }

        /// <summary>地図を閉じる（隠すのではなく終了する）べき画面。</summary>
        static bool MenuOpen
        {
            get
            {
                return InventoryUI.IsOpen || ForgeUI.IsOpen || FoodCraftPanel.IsOpen
                    || DungeonSelectMenu.IsOpen || DifficultyController.IsOpen;
            }
        }

        static bool Visible
        {
            get { return DungeonBootstrap.IsDungeonActive && !PlayerHealth.IsDead && !MenuOpen && !SpellWheel.IsOpen; }
        }

        void Update()
        {
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            if (DungeonBootstrap.CurrentLayout != layout) ResetExploration(DungeonBootstrap.CurrentLayout);

            if (big && (!dungeon || PlayerHealth.IsDead || MenuOpen)) big = false;
            if (!dungeon || layout == null) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (big && (kb.mKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) big = false;
                else if (!big && kb.mKey.wasPressedThisFrame && Visible && CursorLockController.IsLocked) OpenBig();
            }

            // 拡大中はカーソル管理を止めているので、ロックが外れた場合はここで取り直す
            Mouse mouse = Mouse.current;
            if (big && !CursorLockController.IsLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                CursorLockController.Lock();

            Explore();

            portalPoll -= Time.unscaledDeltaTime;
            if (portalPoll <= 0f)
            {
                portalPoll = 0.25f;
                portal = FindAnyObjectByType<FloorPortal>();
            }
        }

        void LateUpdate()
        {
            // 全 Update の後に戻すので、閉じた Esc を CursorLockController が拾わない。
            // 他の画面が開いている間は、その画面が閉じるまで戻さない。
            if (!big && lockDisabled && !MenuOpen) RestoreLockController();
        }

        void OpenBig()
        {
            // Esc で閉じてもカーソルロックが外れないよう、開いている間だけ止める（他のUIと同方式）
            if (lockController == null) lockController = FindAnyObjectByType<CursorLockController>();
            if (lockController != null && lockController.enabled)
            {
                lockController.enabled = false;
                lockDisabled = true;
            }
            big = true;
        }

        void RestoreLockController()
        {
            if (lockDisabled && lockController != null) lockController.enabled = true;
            lockDisabled = false;
        }

        // ---------------- 探索 ----------------

        void ResetExploration(DungeonLayout next)
        {
            layout = next;
            System.Array.Clear(explored, 0, explored.Length);
            portal = null;
            portalPoll = 0f;
            big = false;
            dirty = true;
        }

        DungeonRoom RoomAt(int x, int z)
        {
            foreach (DungeonRoom r in layout.Rooms)
                if (r.Contains(x, z)) return r;
            return null;
        }

        void Explore()
        {
            Transform p = DungeonBootstrap.PlayerTransform;
            if (p == null) return;
            int cx = Mathf.FloorToInt((p.position.x - DungeonLayout.OriginX) / DungeonLayout.CellSize);
            int cz = Mathf.FloorToInt((p.position.z - DungeonLayout.OriginZ) / DungeonLayout.CellSize);
            if (!layout.IsFloor(cx, cz) || explored[cx, cz]) return;

            DungeonRoom room = RoomAt(cx, cz);
            if (room != null)
            {
                for (int x = room.X; x < room.X + room.W; x++)
                    for (int z = room.Z; z < room.Z + room.H; z++)
                        explored[x, z] = true;
            }
            else RevealCorridor(cx, cz);
            dirty = true;
        }

        /// <summary>部屋に属さない床を辿り、今いる通路1本ぶんを開く。</summary>
        void RevealCorridor(int startX, int startZ)
        {
            var open = new Stack<Vector2Int>();
            open.Push(new Vector2Int(startX, startZ));
            while (open.Count > 0)
            {
                Vector2Int c = open.Pop();
                if (!layout.IsFloor(c.x, c.y) || explored[c.x, c.y] || RoomAt(c.x, c.y) != null) continue;
                explored[c.x, c.y] = true;
                open.Push(new Vector2Int(c.x + 1, c.y));
                open.Push(new Vector2Int(c.x - 1, c.y));
                open.Push(new Vector2Int(c.x, c.y + 1));
                open.Push(new Vector2Int(c.x, c.y - 1));
            }
        }

        bool Explored(int x, int z) { return DungeonLayout.InBounds(x, z) && explored[x, z]; }

        bool NextToExplored(int x, int z)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                    if (Explored(x + dx, z + dz)) return true;
            return false;
        }

        void RebuildTexture()
        {
            var px = new Color32[W * H];
            for (int x = 0; x < W; x++)
                for (int z = 0; z < H; z++)
                {
                    Color32 c = Clear;
                    if (explored[x, z]) c = RoomAt(x, z) != null ? RoomColor : CorridorColor;
                    else if (!layout.IsFloor(x, z) && NextToExplored(x, z)) c = WallColor;
                    px[z * W + x] = c; // 画面の上 = ワールドの +Z
                }
            map.SetPixels32(px);
            map.Apply();
            dirty = false;
        }

        // ---------------- 描画 ----------------

        /// <summary>小さいミニマップの画面上の矩形（場所・依頼表示をその下に置くため共有）。</summary>
        public static Rect SmallMapRect
        {
            get
            {
                int cell = Mathf.Max(2, Mathf.FloorToInt(Screen.height * 0.24f / H));
                float size = cell * W;
                return new Rect(Screen.width - size - 10f, 48f, size, size);
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || layout == null || !Visible) return;
            if (dirty) RebuildTexture();
            GUI.depth = 20; // クロスヘアや通知より奥

            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

            // 1マスを整数pxにする
            int cell = Mathf.Max(2, Mathf.FloorToInt(Screen.height * (big ? 0.8f : 0.24f) / H));
            float size = cell * W;
            Rect r = big
                ? new Rect(Mathf.Round((Screen.width - size) * 0.5f), Mathf.Round((Screen.height - size) * 0.5f), size, size)
                : SmallMapRect; // 上の48pxは seed 表示の分

            Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(0.02f, 0.02f, 0.04f, big ? 0.8f : 0.55f));
            GUI.DrawTexture(r, map);
            DrawMarks(r, cell);
            DrawArrow(r, cell);

            if (big)
                Label(new Rect(r.x, r.yMax - cell * 3f, r.width, cell * 3f),
                    "地下" + FloorRunManager.CurrentFloor + "階　　M / Esc: 閉じる", cell * 1.4f);
        }

        void DrawMarks(Rect r, int cell)
        {
            Vector3 boss = DungeonBootstrap.DeepestRoomCenter;
            int bx = Mathf.FloorToInt((boss.x - DungeonLayout.OriginX) / DungeonLayout.CellSize);
            int bz = Mathf.FloorToInt((boss.z - DungeonLayout.OriginZ) / DungeonLayout.CellSize);
            if (!Explored(bx, bz)) return;

            // ポータル（下り階段／脱出口）が出るまではボス部屋の印
            if (portal != null)
                Mark(r, cell, portal.transform.position, StairColor, FloorRunManager.IsFinalFloor ? "出" : "階");
            else
                Mark(r, cell, boss, BossColor, "ボ");
        }

        static Vector2 MapPoint(Rect r, Vector3 world)
        {
            float u = (world.x - DungeonLayout.OriginX) / (W * DungeonLayout.CellSize);
            float v = (world.z - DungeonLayout.OriginZ) / (H * DungeonLayout.CellSize);
            return new Vector2(r.x + u * r.width, r.y + (1f - v) * r.height);
        }

        void Mark(Rect r, int cell, Vector3 world, Color color, string text)
        {
            Vector2 c = MapPoint(r, world);
            float s = Mathf.Max(12f, cell * 3f);
            var box = new Rect(c.x - s * 0.5f, c.y - s * 0.5f, s, s);
            Fill(box, color);
            Label(new Rect(box.x - 4f, box.y - 4f, box.width + 8f, box.height + 8f), text, s * 0.7f);
        }

        void DrawArrow(Rect r, int cell)
        {
            Transform p = DungeonBootstrap.PlayerTransform;
            if (p == null) return;
            Camera cam = Camera.main;
            Vector3 f = cam != null ? cam.transform.forward : p.forward;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;

            Vector2 c = MapPoint(r, p.position);
            float s = Mathf.Max(11f, cell * 2.6f);
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(yaw, c);
            GUI.DrawTexture(new Rect(c.x - s * 0.5f, c.y - s * 0.5f, s, s), arrow);
            GUI.matrix = old;
        }

        void Label(Rect rect, string text, float size)
        {
            style.fontSize = Mathf.RoundToInt(size);
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, style);
            style.normal.textColor = Color.white;
            GUI.Label(rect, text, style);
        }

        static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static Texture2D NewTexture(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        }

        /// <summary>上向きの矢印（黄、黒ふち）。</summary>
        static Texture2D BuildArrow()
        {
            const int n = 11;
            var px = new Color32[n * n];
            for (int y = 1; y < n - 1; y++)
            {
                int half = (n - 2 - y) / 2; // 上ほど細い
                for (int x = n / 2 - half; x <= n / 2 + half; x++)
                {
                    if (y <= 3 && Mathf.Abs(x - n / 2) < 3 - y + 1) continue; // 下側の切れ込み
                    px[y * n + x] = new Color32(255, 220, 40, 255);
                }
            }
            var edge = (Color32[])px.Clone();
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (px[y * n + x].a != 0) continue;
                    if ((x > 0 && px[y * n + x - 1].a != 0) || (x < n - 1 && px[y * n + x + 1].a != 0)
                        || (y > 0 && px[(y - 1) * n + x].a != 0) || (y < n - 1 && px[(y + 1) * n + x].a != 0))
                        edge[y * n + x] = new Color32(0, 0, 0, 255);
                }
            Texture2D t = NewTexture(n, n);
            t.SetPixels32(edge);
            t.Apply();
            return t;
        }
    }
}
