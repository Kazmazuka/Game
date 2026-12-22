using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Dungeon
{
    /// <summary>グリッド上の矩形の部屋（セル座標）。</summary>
    public sealed class DungeonRoom
    {
        public readonly int X, Z, W, H;

        public DungeonRoom(int x, int z, int w, int h)
        {
            X = x; Z = z; W = w; H = h;
        }

        public int CenterCellX { get { return X + W / 2; } }
        public int CenterCellZ { get { return Z + H / 2; } }

        public bool Contains(int cx, int cz)
        {
            return cx >= X && cx < X + W && cz >= Z && cz < Z + H;
        }

        /// <summary>pad セル未満しか離れていなければ true。</summary>
        public bool TooClose(DungeonRoom o, int pad)
        {
            return X < o.X + o.W + pad && o.X < X + W + pad
                && Z < o.Z + o.H + pad && o.Z < Z + H + pad;
        }
    }

    /// <summary>宝箱の配置情報。</summary>
    public struct ChestSpot
    {
        public int RoomIndex;
        public Vector3 Position;
        public float YawDegrees;
    }

    /// <summary>
    /// シードから決定論的に作られるダンジョンのレイアウト（Unityオブジェクトは作らない純データ）。
    /// 同じシードなら必ず同じ結果になる（System.Random(seed) のみ使用）。
    /// </summary>
    public sealed class DungeonLayout
    {
        public const int GridW = 40;
        public const int GridH = 40;
        public const float CellSize = 2f;
        public const float OriginX = -GridW * CellSize * 0.5f;
        public const float OriginZ = -GridH * CellSize * 0.5f;

        public const int CorridorWidth = 2;
        // 30x30 を 9セル角の 3x3 スロットに分け、隣り合うスロットだけを直線通路で結ぶ（交差もループも起きない）
        const int Slots = 3;
        const int SlotSize = 13;
        const int BossRoomSize = 11;

        public readonly int Seed;
        public readonly bool[,] Floor = new bool[GridW, GridH];
        public readonly List<DungeonRoom> Rooms = new List<DungeonRoom>();
        public readonly List<Vector2Int> CorridorCorners = new List<Vector2Int>();
        public readonly List<ChestSpot> Chests = new List<ChestSpot>();

        public int StartRoomIndex { get; private set; }
        public int DeepestRoomIndex { get; private set; }
        /// <summary>Rooms[0..MainPathCount-1] が開始→ボスの本道順。以降は分かれ道の小部屋。</summary>
        public int MainPathCount { get; private set; }

        DungeonLayout(int seed)
        {
            Seed = seed;
        }

        // ---------------- 座標ヘルパ ----------------

        public static float CellMinX(int cx) { return OriginX + cx * CellSize; }
        public static float CellMinZ(int cz) { return OriginZ + cz * CellSize; }

        public static Vector3 CellCenterWorld(int cx, int cz)
        {
            return new Vector3(OriginX + (cx + 0.5f) * CellSize, 0f, OriginZ + (cz + 0.5f) * CellSize);
        }

        public Vector3 RoomCenterWorld(int roomIndex)
        {
            DungeonRoom r = Rooms[roomIndex];
            return new Vector3(
                OriginX + (r.X + r.W * 0.5f) * CellSize,
                0f,
                OriginZ + (r.Z + r.H * 0.5f) * CellSize);
        }

        public static bool InBounds(int cx, int cz)
        {
            return cx >= 0 && cz >= 0 && cx < GridW && cz < GridH;
        }

        public bool IsFloor(int cx, int cz)
        {
            return InBounds(cx, cz) && Floor[cx, cz];
        }

        // ---------------- 生成 ----------------

        public static DungeonLayout Generate(int seed)
        {
            System.Random rng = new System.Random(seed);
            List<int> path = new List<int>();
            List<int> branchSlots = new List<int>();
            List<int> branchParents = new List<int>();

            bool ok = false;
            for (int attempt = 0; attempt < 200 && !ok; attempt++)
                ok = PlanTree(rng, path, branchSlots, branchParents);
            if (!ok)
            {
                // 通常ここには来ない。固定配置の保険（スロット番号 = z*3+x）
                path.Clear(); path.AddRange(new[] { 0, 3, 4, 5, 8 });
                branchSlots.Clear(); branchSlots.AddRange(new[] { 1, 7, 6 });
                branchParents.Clear(); branchParents.AddRange(new[] { 2, 2, 1 });
            }

            DungeonLayout l = new DungeonLayout(seed);
            l.Build(rng, path, branchSlots, branchParents);
            return l;
        }

        /// <summary>本道（自己回避歩行 5〜6部屋）と、途中の部屋から出る行き止まり 2〜3 本を決める。</summary>
        static bool PlanTree(System.Random rng, List<int> path, List<int> branchSlots, List<int> branchParents)
        {
            path.Clear(); branchSlots.Clear(); branchParents.Clear();
            bool[] used = new bool[Slots * Slots];
            int length = KazGame.GameLoop.DungeonCatalog.SelectedId == 1 ? rng.Next(2, 4) : KazGame.Floors.FloorRunManager.CurrentFloor == 1 ? rng.Next(4, 6) : rng.Next(5, 7);
            int current = rng.Next(Slots * Slots);
            path.Add(current);
            used[current] = true;

            List<int> next = new List<int>();
            while (path.Count < length)
            {
                FreeNeighbors(current, used, next);
                if (next.Count == 0) return false;
                current = next[rng.Next(next.Count)];
                path.Add(current);
                used[current] = true;
            }

            int want = rng.Next(2, 4); // 2..3
            while (branchSlots.Count < want)
            {
                List<int> slots = new List<int>();
                List<int> parents = new List<int>();
                for (int i = 1; i < path.Count - 1; i++) // 開始部屋・ボス部屋からは枝を出さない
                {
                    FreeNeighbors(path[i], used, next);
                    for (int k = 0; k < next.Count; k++) { slots.Add(next[k]); parents.Add(i); }
                }
                if (slots.Count == 0) break;
                int pick = rng.Next(slots.Count);
                branchSlots.Add(slots[pick]);
                branchParents.Add(parents[pick]);
                used[slots[pick]] = true;
            }
            return branchSlots.Count >= 2;
        }

        static void FreeNeighbors(int slot, bool[] used, List<int> result)
        {
            result.Clear();
            int x = slot % Slots, z = slot / Slots;
            if (x > 0 && !used[slot - 1]) result.Add(slot - 1);
            if (x < Slots - 1 && !used[slot + 1]) result.Add(slot + 1);
            if (z > 0 && !used[slot - Slots]) result.Add(slot - Slots);
            if (z < Slots - 1 && !used[slot + Slots]) result.Add(slot + Slots);
        }

        static int SlotMinX(int slot) { return 1 + (slot % Slots) * SlotSize; }
        static int SlotMinZ(int slot) { return 1 + (slot / Slots) * SlotSize; }

        void Build(System.Random rng, List<int> path, List<int> branchSlots, List<int> branchParents)
        {
            MainPathCount = path.Count;
            for (int i = 0; i < path.Count; i++)
            {
                if (i == path.Count - 1) AddRoom(rng, path[i], BossRoomSize, BossRoomSize);
                else if (i == 0) AddRoom(rng, path[i], 6, 6);
                else AddRoom(rng, path[i], rng.Next(5, 8), rng.Next(5, 8));
            }
            for (int i = 0; i < branchSlots.Count; i++)
                AddRoom(rng, branchSlots[i], rng.Next(4, 6), rng.Next(4, 6));

            for (int i = 1; i < path.Count; i++) CarveSlots(path[i - 1], path[i]);
            for (int i = 0; i < branchSlots.Count; i++) CarveSlots(path[branchParents[i]], branchSlots[i]);

            StartRoomIndex = 0;
            DeepestRoomIndex = path.Count - 1;
            PlaceChests(rng);
        }

        /// <summary>通路はスロット内の 4,5 列目を通るので、部屋は必ずその2列を含み、縁から1セル以上空ける。</summary>
        void AddRoom(System.Random rng, int slot, int w, int h)
        {
            int ox = rng.Next(Mathf.Max(1, 6 - w), Mathf.Min(4, SlotSize - 1 - w) + 1);
            int oz = rng.Next(Mathf.Max(1, 6 - h), Mathf.Min(4, SlotSize - 1 - h) + 1);
            DungeonRoom r = new DungeonRoom(SlotMinX(slot) + ox, SlotMinZ(slot) + oz, w, h);
            Rooms.Add(r);
            for (int x = r.X; x < r.X + r.W; x++)
                for (int z = r.Z; z < r.Z + r.H; z++)
                    Floor[x, z] = true;
        }

        void CarveSlots(int a, int b)
        {
            int ax = SlotMinX(a) + 4, az = SlotMinZ(a) + 4;
            int bx = SlotMinX(b) + 4, bz = SlotMinZ(b) + 4;
            if (az == bz) CarveH(ax, bx, az);
            else CarveV(az, bz, ax);
            CorridorCorners.Add(new Vector2Int((ax + bx) / 2, (az + bz) / 2)); // 通路中央の照明
        }

        void CarveH(int x0, int x1, int z)
        {
            int lo = Mathf.Min(x0, x1), hi = Mathf.Max(x0, x1);
            for (int x = lo; x <= hi; x++)
                for (int k = 0; k < CorridorWidth; k++)
                    SetFloor(x, z + k);
        }

        void CarveV(int z0, int z1, int x)
        {
            int lo = Mathf.Min(z0, z1), hi = Mathf.Max(z0, z1);
            for (int z = lo; z <= hi; z++)
                for (int k = 0; k < CorridorWidth; k++)
                    SetFloor(x + k, z);
        }

        void SetFloor(int x, int z)
        {
            // 外周1セルは常に壁用に空けておく
            if (x < 1 || z < 1 || x > GridW - 2 || z > GridH - 2) return;
            Floor[x, z] = true;
        }

        // ---------------- 宝箱 ----------------

        void PlaceChests(System.Random rng)
        {
            // 宝箱は分かれ道の先の小部屋に1個ずつ
            for (int ri = MainPathCount; ri < Rooms.Count; ri++)
            {
                DungeonRoom room = Rooms[ri];
                int[] cxs = { room.X, room.X + room.W - 1, room.X, room.X + room.W - 1 };
                int[] czs = { room.Z, room.Z, room.Z + room.H - 1, room.Z + room.H - 1 };

                int first = rng.Next(4);
                int pick = -1;
                for (int j = 0; j < 4; j++)
                {
                    int idx = (first + j) % 4;
                    if (IsCornerClear(room, cxs[idx], czs[idx])) { pick = idx; break; }
                }
                if (pick < 0) pick = first;

                Vector3 pos = CellCenterWorld(cxs[pick], czs[pick]);
                Vector3 toCenter = RoomCenterWorld(ri) - pos;
                float yaw = Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg;

                ChestSpot spot = new ChestSpot();
                spot.RoomIndex = ri;
                spot.Position = pos;
                spot.YawDegrees = yaw;
                Chests.Add(spot);
            }
        }

        /// <summary>部屋の隅セルの外側3x3に通路の床が食い込んでいなければ true。</summary>
        bool IsCornerClear(DungeonRoom room, int cx, int cz)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    int nx = cx + dx, nz = cz + dz;
                    if (room.Contains(nx, nz)) continue;
                    if (IsFloor(nx, nz)) return false;
                }
            }
            return true;
        }
    }
}
