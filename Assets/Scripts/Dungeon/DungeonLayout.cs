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
        public const int GridW = 30;
        public const int GridH = 30;
        public const float CellSize = 2f;
        public const float OriginX = -GridW * CellSize * 0.5f;
        public const float OriginZ = -GridH * CellSize * 0.5f;

        public const int MinRooms = 5;
        public const int MaxRooms = 7;
        public const int MinRoomSize = 4;
        public const int MaxRoomSize = 7;
        public const int RoomPadding = 2;
        public const int CorridorWidth = 2;

        public readonly int Seed;
        public readonly bool[,] Floor = new bool[GridW, GridH];
        public readonly List<DungeonRoom> Rooms = new List<DungeonRoom>();
        public readonly List<Vector2Int> CorridorCorners = new List<Vector2Int>();
        public readonly List<ChestSpot> Chests = new List<ChestSpot>();

        public int StartRoomIndex { get; private set; }
        public int DeepestRoomIndex { get; private set; }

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
            for (int attempt = 0; attempt < 64; attempt++)
            {
                DungeonLayout l = new DungeonLayout(seed);
                if (l.TryBuild(rng, false)) return l;
            }
            // 通常ここには来ない。固定配置の保険。
            DungeonLayout fb = new DungeonLayout(seed);
            fb.TryBuild(rng, true);
            return fb;
        }

        bool TryBuild(System.Random rng, bool fallback)
        {
            if (fallback) AddFallbackRooms();
            else if (!PlaceRooms(rng)) return false;

            // 部屋の床
            for (int i = 0; i < Rooms.Count; i++)
            {
                DungeonRoom r = Rooms[i];
                for (int x = r.X; x < r.X + r.W; x++)
                    for (int z = r.Z; z < r.Z + r.H; z++)
                        Floor[x, z] = true;
            }

            ConnectRooms(rng);

            StartRoomIndex = rng.Next(Rooms.Count);
            if (!ComputeDeepest()) return false;

            PlaceChests(rng);
            return true;
        }

        void AddFallbackRooms()
        {
            Rooms.Add(new DungeonRoom(3, 3, 6, 6));
            Rooms.Add(new DungeonRoom(21, 3, 6, 6));
            Rooms.Add(new DungeonRoom(3, 21, 6, 6));
            Rooms.Add(new DungeonRoom(21, 21, 6, 6));
            Rooms.Add(new DungeonRoom(12, 12, 6, 6));
        }

        bool PlaceRooms(System.Random rng)
        {
            int target = rng.Next(MinRooms, MaxRooms + 1);
            int tries = 0;
            while (Rooms.Count < target && tries < 600)
            {
                tries++;
                int w = rng.Next(MinRoomSize, MaxRoomSize + 1);
                int h = rng.Next(MinRoomSize, MaxRoomSize + 1);
                // 部屋は x=2..GridW-3 の範囲に収める（外周1セルは壁専用）
                int x = rng.Next(2, GridW - 2 - w + 1);
                int z = rng.Next(2, GridH - 2 - h + 1);
                DungeonRoom cand = new DungeonRoom(x, z, w, h);

                bool ok = true;
                for (int i = 0; i < Rooms.Count; i++)
                {
                    if (Rooms[i].TooClose(cand, RoomPadding)) { ok = false; break; }
                }
                if (ok) Rooms.Add(cand);
            }
            return Rooms.Count >= MinRooms;
        }

        // ---------------- 通路 ----------------

        void ConnectRooms(System.Random rng)
        {
            // Prim法: 接続済み集合から最も近い未接続の部屋を順に繋ぐ → 必ず全部屋が連結する
            List<int> connected = new List<int>();
            List<int> remaining = new List<int>();
            connected.Add(0);
            for (int i = 1; i < Rooms.Count; i++) remaining.Add(i);

            while (remaining.Count > 0)
            {
                int bestA = -1, bestB = -1, bestD = int.MaxValue;
                for (int ci = 0; ci < connected.Count; ci++)
                {
                    DungeonRoom a = Rooms[connected[ci]];
                    for (int ri = 0; ri < remaining.Count; ri++)
                    {
                        DungeonRoom b = Rooms[remaining[ri]];
                        int d = Mathf.Abs(a.CenterCellX - b.CenterCellX) + Mathf.Abs(a.CenterCellZ - b.CenterCellZ);
                        if (d < bestD) { bestD = d; bestA = connected[ci]; bestB = remaining[ri]; }
                    }
                }
                CarveBetween(bestA, bestB, rng);
                connected.Add(bestB);
                remaining.Remove(bestB);
            }

            // 回遊用の余分な通路を50%で1本追加
            if (Rooms.Count >= 4 && rng.Next(2) == 0)
            {
                int a = rng.Next(Rooms.Count);
                int b = rng.Next(Rooms.Count - 1);
                if (b >= a) b++;
                CarveBetween(a, b, rng);
            }
        }

        void CarveBetween(int ia, int ib, System.Random rng)
        {
            DungeonRoom a = Rooms[ia];
            DungeonRoom b = Rooms[ib];
            int ax = a.CenterCellX, az = a.CenterCellZ;
            int bx = b.CenterCellX, bz = b.CenterCellZ;

            if (rng.Next(2) == 0)
            {
                // 水平 → 垂直 のL字
                CarveH(ax, bx, az);
                CarveV(az, bz, bx);
                CarveSquare(bx, az);
                CorridorCorners.Add(new Vector2Int(bx, az));
            }
            else
            {
                // 垂直 → 水平 のL字
                CarveV(az, bz, ax);
                CarveH(ax, bx, bz);
                CarveSquare(ax, bz);
                CorridorCorners.Add(new Vector2Int(ax, bz));
            }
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

        void CarveSquare(int x, int z)
        {
            for (int dx = 0; dx < CorridorWidth; dx++)
                for (int dz = 0; dz < CorridorWidth; dz++)
                    SetFloor(x + dx, z + dz);
        }

        void SetFloor(int x, int z)
        {
            // 外周1セルは常に壁用に空けておく
            if (x < 1 || z < 1 || x > GridW - 2 || z > GridH - 2) return;
            Floor[x, z] = true;
        }

        // ---------------- 到達性・最深部 ----------------

        bool ComputeDeepest()
        {
            DungeonRoom sr = Rooms[StartRoomIndex];
            int sx = sr.CenterCellX, sz = sr.CenterCellZ;
            if (!Floor[sx, sz]) return false;

            int[,] dist = new int[GridW, GridH];
            for (int x = 0; x < GridW; x++)
                for (int z = 0; z < GridH; z++)
                    dist[x, z] = -1;

            Queue<int> q = new Queue<int>();
            dist[sx, sz] = 0;
            q.Enqueue(sz * GridW + sx);
            int[] dxs = { 1, -1, 0, 0 };
            int[] dzs = { 0, 0, 1, -1 };

            while (q.Count > 0)
            {
                int c = q.Dequeue();
                int cx = c % GridW, cz = c / GridW;
                for (int k = 0; k < 4; k++)
                {
                    int nx = cx + dxs[k], nz = cz + dzs[k];
                    if (!InBounds(nx, nz) || !Floor[nx, nz] || dist[nx, nz] >= 0) continue;
                    dist[nx, nz] = dist[cx, cz] + 1;
                    q.Enqueue(nz * GridW + nx);
                }
            }

            int best = -1, bestIdx = -1;
            for (int i = 0; i < Rooms.Count; i++)
            {
                int d = dist[Rooms[i].CenterCellX, Rooms[i].CenterCellZ];
                if (d < 0) return false; // 到達不能な部屋がある → 作り直し
                if (i != StartRoomIndex && d > best) { best = d; bestIdx = i; }
            }
            if (bestIdx < 0) return false;
            DeepestRoomIndex = bestIdx;
            return true;
        }

        // ---------------- 宝箱 ----------------

        void PlaceChests(System.Random rng)
        {
            // 開始部屋と最深部（後でボス部屋にする想定）は避ける。足りなければ最深部も許可。
            List<int> cands = new List<int>();
            for (int i = 0; i < Rooms.Count; i++)
                if (i != StartRoomIndex && i != DeepestRoomIndex) cands.Add(i);
            if (cands.Count < 2)
            {
                cands.Clear();
                for (int i = 0; i < Rooms.Count; i++)
                    if (i != StartRoomIndex) cands.Add(i);
            }
            Shuffle(cands, rng);

            int want = rng.Next(2, 4); // 2..3
            int n = Mathf.Min(want, cands.Count);

            for (int k = 0; k < n; k++)
            {
                int ri = cands[k];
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

        static void Shuffle<T>(IList<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
        }
    }
}
