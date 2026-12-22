using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using DungeonBootstrap = KazGame.Dungeon.DungeonBootstrap;

namespace KazGame.Dungeon
{
    /// <summary>天井・松明・柱・石像・水路。当たり判定なし。階が変わると作り直す。</summary>
    public class DungeonDecor : MonoBehaviour
    {
        const float H = DungeonBuilder.WallHeight, CS = DungeonLayout.CellSize;
        DungeonLayout built; GameObject root; Material stone, dark, red, water, flame, ceil, flameMid, flameTip;
        readonly List<Transform> flames = new List<Transform>();
        readonly List<Light> lights = new List<Light>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("DungeonDecor").AddComponent<DungeonDecor>(); }

        static Material Mat(Color c)
        {
            var m = new Material(ChestTextureData.GetWoodMaterial());
            var t = new Texture2D(8, 8) { filterMode = FilterMode.Point };
            for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++)
                t.SetPixel(x, y, c * (0.85f + 0.05f * ((x * 5 + y * 3) % 4)) + Color.black);
            t.Apply(); m.mainTexture = t; m.color = Color.white;
            return m;
        }

        /// <summary>石ブロック風のドット絵（16x16、目地つき）。柱・天井用。</summary>
        static Material PixelStone(Color c)
        {
            var m = new Material(ChestTextureData.GetWoodMaterial());
            var t = new Texture2D(16, 16) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    int row = y / 4, off = (row & 1) * 4;
                    bool mortar = y % 4 == 0 || (x + off) % 8 == 0;
                    float n = ((x * 7 + y * 13 + row * 5) % 5) * 0.035f;
                    t.SetPixel(x, y, c * (mortar ? 0.6f : 0.95f + n) + Color.black);
                }
            t.Apply(); m.mainTexture = t; m.color = Color.white;
            return m;
        }

        static bool NearCorridor(DungeonLayout L, DungeonRoom r, bool right, bool bottom)
        {
            int cx = right ? r.X + r.W - 1 : r.X, cz = bottom ? r.Z + r.H - 1 : r.Z;
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    int nx = cx + dx, nz = cz + dz;
                    if (nx < 0 || nz < 0 || nx >= DungeonLayout.GridW || nz >= DungeonLayout.GridH) continue;
                    bool inside = nx >= r.X && nx < r.X + r.W && nz >= r.Z && nz < r.Z + r.H;
                    if (!inside && L.Floor[nx, nz]) return true;
                }
            return false;
        }

        static Vector3 At(float x, float y, float z) { return new Vector3(DungeonLayout.OriginX + x * CS, y, DungeonLayout.OriginZ + z * CS); }

        GameObject Box(Vector3 p, Vector3 s, Material m, PrimitiveType type = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root.transform, false);
            g.transform.position = p; g.transform.localScale = s;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        void Build(DungeonLayout L)
        {
            root = new GameObject("Decor");
            DecorTheme.ApplyWater(water);
            var torches = new List<Vector3>();
            var torchDirs = new List<Vector3>();
            flames.Clear();
            for (int x = 0; x < DungeonLayout.GridW; x++)
                for (int z = 0; z < DungeonLayout.GridH; z++)
                {
                    if (!L.Floor[x, z]) continue;
                    Box(At(x + 0.5f, H + 0.1f, z + 0.5f), new Vector3(CS, 0.2f, CS), ceil);
                    for (int d = 0; d < 4; d++)
                    {
                        int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dz = d == 2 ? 1 : d == 3 ? -1 : 0;
                        int nx = x + dx, nz = z + dz;
                        if (nx >= 0 && nz >= 0 && nx < DungeonLayout.GridW && nz < DungeonLayout.GridH && L.Floor[nx, nz]) continue;
                        Vector3 p = At(x + 0.5f + dx * 0.38f, 2.4f, z + 0.5f + dz * 0.38f);
                        if (torches.Count < 48 && torches.TrueForAll(q => (q - p).sqrMagnitude > 49f)) { torches.Add(p); torchDirs.Add(new Vector3(dx, 0f, dz)); }
                    }
                }
            for (int k = 0; k < torches.Count; k++)
            {
                Vector3 p = torches[k], wall = torchDirs[k];
                Box(p + wall * 0.16f, new Vector3(Mathf.Abs(wall.x) > 0f ? 0.3f : 0.1f, 0.08f, Mathf.Abs(wall.z) > 0f ? 0.3f : 0.1f), dark); // 壁付けの腕
                Box(p, new Vector3(0.1f, 0.55f, 0.1f), dark);                                                                          // 柄
                Box(p + Vector3.up * 0.32f, new Vector3(0.18f, 0.08f, 0.18f), stone);                                                  // 受け皿
                var f = Box(p + Vector3.up * 0.46f, new Vector3(0.16f, 0.16f, 0.16f), flame);
                var mid = Box(p + Vector3.up * 0.6f, new Vector3(0.11f, 0.16f, 0.11f), flameMid);
                var tip = Box(p + Vector3.up * 0.74f, new Vector3(0.06f, 0.12f, 0.06f), flameTip);
                flames.Add(mid.transform); flames.Add(tip.transform);
                var l = f.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(1f, 0.65f, 0.3f); l.range = 11f;
                lights.Add(l);
            }
            for (int i = 0; i < L.Rooms.Count; i++)
            {
                var r = L.Rooms[i];
                bool boss = i == L.DeepestRoomIndex;
                if (r.W >= 6 || boss)
                    for (int c = 0; c < 4; c++)
                    {
                        if (NearCorridor(L, r, c % 2 == 1, c >= 2)) continue; // 通路・入口の近くには置かない
                        float x = c % 2 == 0 ? r.X + 0.4f : r.X + r.W - 0.4f, z = c < 2 ? r.Z + 0.4f : r.Z + r.H - 0.4f;
                        Box(At(x, H * 0.5f, z), new Vector3(0.9f, H, 0.9f), stone);
                        Box(At(x, 0.2f, z), new Vector3(1.2f, 0.4f, 1.2f), stone);
                    }
                if (boss)
                {
                    AddBossEntrance(L, r);
                    Box(At(r.X + r.W * 0.5f, 0.07f, r.Z + r.H * 0.5f), new Vector3(3f, 0.02f, r.H * CS - 2f), red);
                    for (int k = 2; k < r.H - 1; k += 3)
                        for (int side = 0; side < 2; side++)
                        {
                            float x = side == 0 ? r.X + 0.35f : r.X + r.W - 0.35f;
                            Box(At(x, 0.4f, r.Z + k), new Vector3(1.1f, 0.8f, 1.1f), dark);
                            Box(At(x, 1.6f, r.Z + k), new Vector3(0.7f, 1.6f, 0.5f), stone);
                            Box(At(x, 2.65f, r.Z + k), new Vector3(0.5f, 0.5f, 0.5f), stone);
                        }
                }
                else if ((L.Seed + i) % 2 == 0 && WallClear(L, r))
                {
                    Box(At(r.X + 0.25f, 0.08f, r.Z + r.H * 0.5f), new Vector3(0.8f, 0.02f, (r.H - 2) * CS), water);
                    Box(At(r.X + 0.14f, 1.3f, r.Z + r.H * 0.5f), new Vector3(0.06f, 2.6f, 0.7f), water);
                }
            }
        }

        /// <summary>滝の壁面（部屋の西側）が全て壁で、通路が接していること。</summary>
        /// <summary>ボス部屋の入口に面した通路に、赤い敷物・旗・まぐさ・赤い灯りを置く。通行を塞がない（壁際の薄い物と高い所のみ）。</summary>
        void AddBossEntrance(DungeonLayout L, DungeonRoom r)
        {
            int[] ox = { 1, -1, 0, 0 }, oz = { 0, 0, 1, -1 };
            for (int x = r.X; x < r.X + r.W; x++)
                for (int z = r.Z; z < r.Z + r.H; z++)
                {
                    if (x != r.X && x != r.X + r.W - 1 && z != r.Z && z != r.Z + r.H - 1) continue;
                    for (int d = 0; d < 4; d++)
                    {
                        int dx = x + ox[d], dz = z + oz[d];
                        bool outside = dx < r.X || dx >= r.X + r.W || dz < r.Z || dz >= r.Z + r.H;
                        if (!outside || dx < 0 || dz < 0 || dx >= DungeonLayout.GridW || dz >= DungeonLayout.GridH || !L.Floor[dx, dz]) continue;
                        BuildEntrance(L, dx, dz, -ox[d], -oz[d]);
                        return;
                    }
                }
        }

        // (cx,cz) = 入口の外側の通路セル、(ex,ez) = 部屋へ向かう方向
        void BuildEntrance(DungeonLayout L, int cx, int cz, int ex, int ez)
        {
            int px = -ez, pz = ex, min = 0, max = 0;
            for (int j = -3; j <= 3; j++)
            {
                int nx = cx + px * j, nz = cz + pz * j;
                if (nx < 0 || nz < 0 || nx >= DungeonLayout.GridW || nz >= DungeonLayout.GridH || !L.Floor[nx, nz]) continue;
                min = Mathf.Min(min, j); max = Mathf.Max(max, j);
            }
            float width = (max - min + 1) * CS, mid = (min + max) * 0.5f;
            float bx = cx + 0.5f + px * mid, bz = cz + 0.5f + pz * mid;
            Vector3 along = new Vector3(Mathf.Abs(ex), 0f, Mathf.Abs(ez));   // 通路の向き
            Vector3 across = new Vector3(Mathf.Abs(px), 0f, Mathf.Abs(pz));
            System.Func<float, float, float, Vector3> size = (a, c, h) => along * a + across * c + Vector3.up * h;

            // 赤い敷物: 入口から通路へ3セル（床すれすれ、当たり判定なし）
            Box(At(bx - ex * 1.0f, 0.075f, bz - ez * 1.0f), size(3f * CS, Mathf.Min(width * 0.6f, 3f), 0.02f), red);
            // 旗: 入口の手前2セル目、両側の壁際に薄い板（壁から0.2m以内）
            for (int s = -1; s <= 1; s += 2)
            {
                float wx = bx - ex * 1.5f + px * s * (width * 0.5f - 0.18f) / CS, wz = bz - ez * 1.5f + pz * s * (width * 0.5f - 0.18f) / CS;
                Box(At(wx, 3.3f, wz), size(0.9f, 0.1f, 2.4f), red);
                Box(At(wx, 4.6f, wz), size(1.1f, 0.14f, 0.12f), dark);
            }
            // まぐさ: 入口の上（頭上4.6m以上）に黒石の梁。通行の邪魔にならない
            Box(At(bx + ex * 0.0f, 5.0f, bz + ez * 0.0f), size(0.7f, width + 0.4f, 0.8f), dark);
            // 赤い灯り（通路の奥からも赤く見える）。近い光源だけ点灯する既存方式に参加
            var lg = new GameObject("BossDoorLight");
            lg.transform.SetParent(root.transform, false);
            lg.transform.position = At(bx - ex * 0.5f, 3.2f, bz - ez * 0.5f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.2f, 0.1f); l.range = 10f;
            lights.Add(l);
        }

        static bool WallClear(DungeonLayout L, DungeonRoom r)
        {
            int wx = r.X - 1;
            if (wx < 0) return false;
            for (int z = r.Z - 1; z <= r.Z + r.H; z++)
                if (z >= 0 && z < DungeonLayout.GridH && L.Floor[wx, z]) return false;
            return true;
        }

        void Update()
        {
            foreach (var f in flames)
                if (f != null)
                {
                    float n = Mathf.PerlinNoise(Time.time * 9f, f.position.x + f.position.z);
                    f.localScale = new Vector3(f.localScale.x, Mathf.Lerp(0.07f, 0.2f, n), f.localScale.z);
                    f.localPosition += Vector3.zero;
                }
            var L = DungeonBootstrap.IsDungeonActive ? DungeonBootstrap.CurrentLayout : null;
            if (L != built)
            {
                if (root != null) Destroy(root);
                lights.Clear(); built = L;
                if (L != null)
                {
                    if (stone == null)
                    {
                        stone = PixelStone(new Color(0.55f, 0.55f, 0.58f)); ceil = PixelStone(new Color(0.36f, 0.33f, 0.32f));
                        flameMid = Mat(new Color(1f, 0.55f, 0.1f)); flameTip = Mat(new Color(1f, 0.9f, 0.4f)); dark = Mat(new Color(0.24f, 0.22f, 0.22f));
                        red = Mat(new Color(0.55f, 0.08f, 0.08f)); water = Mat(new Color(0.2f, 0.5f, 0.85f));
                        flame = Mat(new Color(1f, 0.75f, 0.2f));
                    }
                    Build(L);
                }
            }
            if (water != null) water.mainTextureOffset = new Vector2(0f, Time.time * 0.6f);
            var cam = Camera.main;
            if (cam == null || lights.Count == 0) return;
            Vector3 eye = cam.transform.position;
            lights.Sort((a, b) => (a.transform.position - eye).sqrMagnitude.CompareTo((b.transform.position - eye).sqrMagnitude));
            for (int i = 0; i < lights.Count; i++)
            {
                lights[i].enabled = i < 10;
                lights[i].intensity = 6f + Mathf.PerlinNoise(Time.time * 6f, lights[i].transform.position.x) * 2f;
            }
        }
    }
}
