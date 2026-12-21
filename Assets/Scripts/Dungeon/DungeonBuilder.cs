using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Dungeon
{
    /// <summary>ビルド結果。Owned は再生成時に破棄するメッシュ/マテリアル/テクスチャ。</summary>
    internal sealed class DungeonBuildResult
    {
        public GameObject Root;
        public readonly List<Object> Owned = new List<Object>();
    }

    /// <summary>DungeonLayout から床・壁・照明のGameObjectを生成する。</summary>
    internal static class DungeonBuilder
    {
        public const float WallHeight = 6f;
        const float FloorThickness = 1f;
        const float FloorTileMeters = 2f;   // 床テクスチャ1枚が何mに相当するか
        const float BrickTileMeters = 2f;   // レンガテクスチャ1枚が何mに相当するか

        struct CellRect
        {
            public readonly int X, Z, W, H;
            public CellRect(int x, int z, int w, int h) { X = x; Z = z; W = w; H = h; }
        }

        public static DungeonBuildResult Build(DungeonLayout layout)
        {
            DungeonBuildResult result = new DungeonBuildResult();
            GameObject root = new GameObject("DungeonRoot");
            result.Root = root;

            BuildFloor(layout, root.transform, result);
            BuildWalls(layout, root.transform, result);
            BuildLights(layout, root.transform);
            return result;
        }

        // ---------------- 床 ----------------

        static void BuildFloor(DungeonLayout L, Transform parent, DungeonBuildResult result)
        {
            GameObject go = new GameObject("Floor");
            go.transform.SetParent(parent, false);

            const float inv = 1f / FloorTileMeters;
            float cs = DungeonLayout.CellSize;
            DungeonMeshSet set = new DungeonMeshSet();

            for (int x = 0; x < DungeonLayout.GridW; x++)
            {
                for (int z = 0; z < DungeonLayout.GridH; z++)
                {
                    if (!L.Floor[x, z]) continue;
                    float x0 = DungeonLayout.CellMinX(x), z0 = DungeonLayout.CellMinZ(z);
                    float x1 = x0 + cs, z1 = z0 + cs;
                    set.ForCell(x, z).AddQuad(
                        new Vector3(x0, 0f, z0), new Vector3(x0, 0f, z1),
                        new Vector3(x1, 0f, z1), new Vector3(x1, 0f, z0),
                        Vector3.up,
                        new Vector2(x0 * inv, z0 * inv), new Vector2(x0 * inv, z1 * inv),
                        new Vector2(x1 * inv, z1 * inv), new Vector2(x1 * inv, z0 * inv));
                }
            }

            // 既存の床マテリアルは書き換えず、コピーを使う
            Material src = DungeonMaterials.GetFloorSource();
            Material mat = new Material(src);
            mat.name = "DungeonFloor";
            DungeonMaterials.ResetTiling(mat);
            result.Owned.Add(mat);

            AddChunkObjects(go.transform, "FloorChunk", set, mat, false, result);

            // 床コライダー: 矩形にマージして数を減らす。上面が y=0、厚み1mで下へ。
            List<CellRect> rects = MergeRects(L.Floor, DungeonLayout.GridW, DungeonLayout.GridH);
            for (int i = 0; i < rects.Count; i++)
            {
                CellRect r = rects[i];
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(
                    DungeonLayout.OriginX + (r.X + r.W * 0.5f) * cs,
                    -FloorThickness * 0.5f,
                    DungeonLayout.OriginZ + (r.Z + r.H * 0.5f) * cs);
                bc.size = new Vector3(r.W * cs, FloorThickness, r.H * cs);
            }
        }

        // ---------------- 壁 ----------------

        static void BuildWalls(DungeonLayout L, Transform parent, DungeonBuildResult result)
        {
            GameObject go = new GameObject("Walls");
            go.transform.SetParent(parent, false);

            int gw = DungeonLayout.GridW, gh = DungeonLayout.GridH;
            float cs = DungeonLayout.CellSize;

            // 壁セル = 床でなく、8近傍のどこかに床があるセル（斜めの隙間からも外が見えない）
            bool[,] wall = new bool[gw, gh];
            for (int x = 0; x < gw; x++)
                for (int z = 0; z < gh; z++)
                    if (!L.Floor[x, z]) wall[x, z] = HasFloorNeighbor8(L, x, z);

            DungeonMeshSet set = new DungeonMeshSet();
            for (int x = 0; x < gw; x++)
            {
                for (int z = 0; z < gh; z++)
                {
                    if (!wall[x, z]) continue;
                    float x0 = DungeonLayout.CellMinX(x), z0 = DungeonLayout.CellMinZ(z);
                    float x1 = x0 + cs, z1 = z0 + cs;
                    DungeonMeshData d = set.ForCell(x, z);

                    // 床に面した側だけ面を作る（法線は床側＝部屋の内側）
                    if (L.IsFloor(x + 1, z)) AddWallFace(d, false, x1, z0, z1, Vector3.right);
                    if (L.IsFloor(x - 1, z)) AddWallFace(d, false, x0, z0, z1, Vector3.left);
                    if (L.IsFloor(x, z + 1)) AddWallFace(d, true, z1, x0, x1, Vector3.forward);
                    if (L.IsFloor(x, z - 1)) AddWallFace(d, true, z0, x0, x1, Vector3.back);
                }
            }

            Texture brick = DungeonMaterials.CreateBrickTexture(result.Owned);
            Material mat = DungeonMaterials.CreateTextured(brick, "DungeonWall", 0f);
            result.Owned.Add(mat);

            AddChunkObjects(go.transform, "WallChunk", set, mat, true, result);

            // 壁コライダー: 矩形にマージ。高さ6m。
            List<CellRect> rects = MergeRects(wall, gw, gh);
            for (int i = 0; i < rects.Count; i++)
            {
                CellRect r = rects[i];
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(
                    DungeonLayout.OriginX + (r.X + r.W * 0.5f) * cs,
                    WallHeight * 0.5f,
                    DungeonLayout.OriginZ + (r.Z + r.H * 0.5f) * cs);
                bc.size = new Vector3(r.W * cs, WallHeight, r.H * cs);
            }
        }

        static bool HasFloorNeighbor8(DungeonLayout L, int x, int z)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    if (L.IsFloor(x + dx, z + dz)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 壁面を1枚追加。alongX=true: 面は z=fixedCoord の平面で x 方向に a0..a1。
        /// alongX=false: 面は x=fixedCoord の平面で z 方向に a0..a1。
        /// </summary>
        static void AddWallFace(DungeonMeshData d, bool alongX, float fixedCoord, float a0, float a1, Vector3 normal)
        {
            const float inv = 1f / BrickTileMeters;
            float v1 = WallHeight * inv;
            Vector3 p0, p1, p2, p3;
            if (alongX)
            {
                p0 = new Vector3(a0, 0f, fixedCoord);
                p1 = new Vector3(a0, WallHeight, fixedCoord);
                p2 = new Vector3(a1, WallHeight, fixedCoord);
                p3 = new Vector3(a1, 0f, fixedCoord);
            }
            else
            {
                p0 = new Vector3(fixedCoord, 0f, a0);
                p1 = new Vector3(fixedCoord, WallHeight, a0);
                p2 = new Vector3(fixedCoord, WallHeight, a1);
                p3 = new Vector3(fixedCoord, 0f, a1);
            }
            d.AddQuad(p0, p1, p2, p3, normal,
                new Vector2(a0 * inv, 0f), new Vector2(a0 * inv, v1),
                new Vector2(a1 * inv, v1), new Vector2(a1 * inv, 0f));
        }

        // ---------------- 照明 ----------------

        static void BuildLights(DungeonLayout L, Transform parent)
        {
            GameObject go = new GameObject("Lights");
            go.transform.SetParent(parent, false);
            float cs = DungeonLayout.CellSize;

            // 部屋ごとの弱いPoint Light（影なし）
            for (int i = 0; i < L.Rooms.Count; i++)
            {
                DungeonRoom r = L.Rooms[i];
                Vector3 c = L.RoomCenterWorld(i);
                float range = Mathf.Max(r.W, r.H) * cs * 0.75f + 4f;
                CreatePointLight(go.transform, "RoomLight_" + i,
                    new Vector3(c.x, 4.2f, c.z), new Color(1f, 0.92f, 0.78f), 2.2f, range);
            }

            // 通路の曲がり角（暗くなりやすいので少しだけ）
            for (int i = 0; i < L.CorridorCorners.Count; i++)
            {
                Vector2Int cc = L.CorridorCorners[i];
                Vector3 c = DungeonLayout.CellCenterWorld(cc.x, cc.y);
                CreatePointLight(go.transform, "CorridorLight_" + i,
                    new Vector3(c.x + cs * 0.5f, 3.5f, c.z + cs * 0.5f), new Color(1f, 0.88f, 0.7f), 1.4f, 9f);
            }
        }

        static void CreatePointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            GameObject lg = new GameObject(name);
            lg.transform.SetParent(parent, false);
            lg.transform.position = pos;
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        // ---------------- 共通 ----------------

        static void AddChunkObjects(Transform parent, string prefix, DungeonMeshSet set, Material mat,
                                    bool castShadows, DungeonBuildResult result)
        {
            foreach (KeyValuePair<int, DungeonMeshData> kv in set.All)
            {
                GameObject c = new GameObject(prefix + "_" + kv.Key);
                c.transform.SetParent(parent, false);
                Mesh mesh = kv.Value.ToMesh(prefix + "_" + kv.Key);
                result.Owned.Add(mesh);

                MeshFilter mf = c.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                MeshRenderer mr = c.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = castShadows
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
        }

        /// <summary>true のセルを貪欲に矩形へまとめる（コライダー数削減用）。</summary>
        static List<CellRect> MergeRects(bool[,] grid, int w, int h)
        {
            bool[,] used = new bool[w, h];
            List<CellRect> list = new List<CellRect>();

            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!grid[x, z] || used[x, z]) continue;

                    int rw = 1;
                    while (x + rw < w && grid[x + rw, z] && !used[x + rw, z]) rw++;

                    int rh = 1;
                    while (z + rh < h)
                    {
                        bool rowOk = true;
                        for (int i = 0; i < rw; i++)
                        {
                            if (!grid[x + i, z + rh] || used[x + i, z + rh]) { rowOk = false; break; }
                        }
                        if (!rowOk) break;
                        rh++;
                    }

                    for (int i = 0; i < rw; i++)
                        for (int j = 0; j < rh; j++)
                            used[x + i, z + j] = true;

                    list.Add(new CellRect(x, z, rw, rh));
                }
            }
            return list;
        }
    }
}
