using System.Collections.Generic;
using UnityEngine;
using KazGame.Core;

namespace KazGame.Dungeon
{
    /// <summary>ビルド結果。Owned は再生成時に破棄するメッシュ/マテリアル/テクスチャ。</summary>
    internal sealed class DungeonBuildResult
    {
        public GameObject Root;
        public readonly List<Object> Owned = new List<Object>();
    }

    /// <summary>
    /// DungeonLayout から床・壁・照明のGameObjectを生成する。
    ///
    /// 見た目はテスト部屋で承認済みの形に合わせる（勝手に戻さないこと）:
    /// ・壁: BrickTextureData の固定合成テクスチャ（256x64、ひび・穴あり、3x3ブロックなし）を
    ///   承認された実寸（WallTextureMetersX/Y参照）で貼り、ReliefTileMesh で黒い目地を幾何学的に溝にする。
    ///   旧32x32タイルを2mで繰り返す平面クアッドには戻さない（一定パターン＋凸凹なしになる）。
    /// ・床: 床テクスチャ（32x32）を4mで1周させ、同じく ReliefTileMesh で目地を溝にする。
    /// ・凸凹のパラメータは BrickWallPanels / TestRoomBootstrap の承認値と同じ。
    /// </summary>
    internal static class DungeonBuilder
    {
        public const float WallHeight = 6f;
        const float FloorThickness = 1f;

        // 壁タイルの実寸。注意: BrickWallPanels.tileWorldSize=9 は「繰り返し回数」の目安で、
        // CreateComposite が回数を無視して固定テクスチャ1枚を返すため、承認されたテスト部屋の
        // 実寸は「40mの壁一面に256px、6mの高さに64px」＝レンガ約1.25m×0.375m。
        // ここを9mにするとレンガ幅0.28mになり、旧ダンジョン（0.5m）より小さくなってしまう。
        // そのため横36m（レンガ約1.1m幅）・縦6m（壁高でちょうど1周、レンガ高0.375m）にする。
        const float WallTextureMetersX = 54f;
        const float WallTextureMetersY = 9f;
        // 凸凹メッシュの解像度。1=原寸256x64（ピクセル約0.14m、承認時の約0.16mと同等）。
        // 重い場合は2にすると2x2最暗ピクセルで128x32になる（目地・ひび・穴は残る）。
        const int WallReliefDownsample = 1;
        const float WallReliefDepth = 0.07f;   // BrickWallPanels.reliefDepth（承認値）
        const float WallBaseHeight = 0.01f;
        const int WallHeightLevels = 2;
        const float WallGrooveThreshold = 0.45f;

        // 床: テクスチャ32px = 4m（テスト部屋の床と同じ密度。ピクセル=0.125m）。
        const float FloorTextureMeters = 4f;
        const float FloorReliefDepth = 0.12f;  // TestRoomBootstrap の床凸凹と同じ
        const float FloorBaseHeight = 0.01f;
        const int FloorHeightLevels = 3;
        const float FloorGrooveThreshold = 0.3f;

        struct CellRect
        {
            public readonly int X, Z, W, H;
            public CellRect(int x, int z, int w, int h) { X = x; Z = z; W = w; H = h; }
        }

        /// <summary>まっすぐ連続した壁面1枚分。AlongX=true は z=Fixed の面で x が A0..A1。</summary>
        struct WallRun
        {
            public bool AlongX;
            public float Fixed;
            public float A0;
            public float A1;
            public Vector3 Normal; // 部屋の内側（床側）を向く
        }

        public static DungeonBuildResult Build(DungeonLayout layout)
        {
            DungeonBuildResult result = new DungeonBuildResult();
            GameObject root = new GameObject("DungeonRoot");
            result.Root = root;

            // 壁・床とも頂点カラーの凸凹メッシュなので、マテリアルは1つを共有する
            Material reliefMat = DungeonMaterials.CreateReliefMaterial("DungeonRelief");
            result.Owned.Add(reliefMat);

            int floorRects = BuildFloor(layout, root.transform, result, reliefMat);
            BuildCeiling(layout, root.transform, result, reliefMat);
            int wallRuns = BuildWalls(layout, root.transform, result, reliefMat);
            BuildLights(layout, root.transform);
            Debug.Log("[DungeonBuilder] 凸凹メッシュ生成: 床" + floorRects + "枚 / 壁" + wallRuns +
                      "枚（壁タイル横" + WallTextureMetersX + "m・凸凹" + WallReliefDepth + "m）");
            return result;
        }

        // ---------------- 床 ----------------

        static int BuildFloor(DungeonLayout L, Transform parent, DungeonBuildResult result, Material reliefMat)
        {
            GameObject go = new GameObject("Floor");
            go.transform.SetParent(parent, false);
            float cs = DungeonLayout.CellSize;

            // 床セルを矩形にマージし、矩形ごとに凸凹メッシュ1枚（コライダーも同じ矩形）
            List<CellRect> rects = MergeRects(L.Floor, DungeonLayout.GridW, DungeonLayout.GridH);

            Texture2D floorTex = FloorTextureData.CreateTexture();
            Color32[] src = floorTex.GetPixels32();
            int sw = floorTex.width;
            int sh = floorTex.height;
            Object.Destroy(floorTex);

            float pixelsPerMeter = sw / FloorTextureMeters; // 32px / 4m = 8px/m
            for (int i = 0; i < rects.Count; i++)
            {
                CellRect r = rects[i];
                float x0 = DungeonLayout.OriginX + r.X * cs;
                float z0 = DungeonLayout.OriginZ + r.Z * cs;
                float w = r.W * cs;
                float h = r.H * cs;

                // ワールド座標基準でサンプルするので、矩形をまたいでも模様が連続する
                Texture2D tex = MakeFloorTexture(src, sw, sh, x0, z0, w, h, pixelsPerMeter);
                Mesh mesh = ReliefTileMesh.Build(tex, w, h,
                    FloorReliefDepth, FloorBaseHeight, FloorHeightLevels, FloorGrooveThreshold, false);
                Object.Destroy(tex);
                if (mesh == null) continue;
                result.Owned.Add(mesh);

                GameObject chunk = new GameObject("FloorRelief_" + i);
                chunk.transform.SetParent(go.transform, false);
                // ReliefTileMesh は XY平面で -Z へ盛り上がる。Euler(90,0,0) で
                // ローカルX→ワールドX、ローカルY→ワールドZ、凸→上(+Y) になる。
                chunk.transform.SetPositionAndRotation(
                    new Vector3(x0, 0f, z0), Quaternion.Euler(90f, 0f, 0f));
                AddReliefRenderer(chunk, mesh, reliefMat);
            }

            // 床コライダー: 上面が y=0、厚み1mで下へ（従来どおり）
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
            return rects.Count;
        }

        // ---------------- 天井（前の床と同じレンガ＋凸凹） ----------------

        static void BuildCeiling(DungeonLayout L, Transform parent, DungeonBuildResult result, Material reliefMat)
        {
            GameObject go = new GameObject("Ceiling");
            go.transform.SetParent(parent, false);
            float cs = DungeonLayout.CellSize;
            List<CellRect> rects = MergeRects(L.Floor, DungeonLayout.GridW, DungeonLayout.GridH);
            Texture2D floorTex = FloorTextureData.CreateTexture();
            Color32[] src = floorTex.GetPixels32();
            int sw = floorTex.width, sh = floorTex.height;
            Object.Destroy(floorTex);
            float pixelsPerMeter = sw / FloorTextureMeters;
            for (int i = 0; i < rects.Count; i++)
            {
                CellRect r = rects[i];
                float x0 = DungeonLayout.OriginX + r.X * cs;
                float z0 = DungeonLayout.OriginZ + r.Z * cs;
                float w = r.W * cs, h = r.H * cs;
                Texture2D tex = MakeFloorTexture(src, sw, sh, x0, z0, w, h, pixelsPerMeter);
                Mesh mesh = ReliefTileMesh.Build(tex, w, h,
                    FloorReliefDepth, FloorBaseHeight, FloorHeightLevels, FloorGrooveThreshold, false);
                Object.Destroy(tex);
                if (mesh == null) continue;
                result.Owned.Add(mesh);
                GameObject chunk = new GameObject("CeilingRelief_" + i);
                chunk.transform.SetParent(go.transform, false);
                // 床と逆向き: Euler(-90,0,0) で凸が下(-Y)へ、ローカルYはワールド-Z向きになるのでz0+hから張る
                chunk.transform.SetPositionAndRotation(
                    new Vector3(x0, WallHeight, z0 + h), Quaternion.Euler(-90f, 0f, 0f));
                AddReliefRenderer(chunk, mesh, reliefMat);
            }
        }

        static Texture2D MakeFloorTexture(Color32[] src, int sw, int sh,
                                          float x0, float z0, float w, float h, float pixelsPerMeter)
        {
            int wPx = Mathf.Max(1, Mathf.RoundToInt(w * pixelsPerMeter));
            int hPx = Mathf.Max(1, Mathf.RoundToInt(h * pixelsPerMeter));
            int offsetX = Mathf.RoundToInt(x0 * pixelsPerMeter);
            int offsetZ = Mathf.RoundToInt(z0 * pixelsPerMeter);
            Color32[] px = new Color32[wPx * hPx];
            for (int y = 0; y < hPx; y++)
            {
                int sy = PositiveMod(offsetZ + y, sh);
                for (int x = 0; x < wPx; x++)
                {
                    int sx = PositiveMod(offsetX + x, sw);
                    px[y * wPx + x] = src[sy * sw + sx];
                }
            }
            return MakeTexture(px, wPx, hPx);
        }

        // ---------------- 壁 ----------------

        static int BuildWalls(DungeonLayout L, Transform parent, DungeonBuildResult result, Material reliefMat)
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

            // 承認済み固定テクスチャ（必要なら最暗ピクセルで縮小し、目地・ひび・穴を残す）
            Texture2D wallTex = BrickTextureData.Create();
            Color32[] srcFull = wallTex.GetPixels32();
            int fullW = wallTex.width;
            int fullH = wallTex.height;
            Object.Destroy(wallTex);
            int sw, sh;
            Color32[] src = DownsampleDarkest(srcFull, fullW, fullH, WallReliefDownsample, out sw, out sh);

            List<WallRun> runs = CollectWallRuns(L, wall);
            for (int i = 0; i < runs.Count; i++)
            {
                WallRun run = runs[i];
                float length = run.A1 - run.A0;
                if (length <= 0f) continue;

                // ReliefTileMesh は XY平面・左下原点・-Zへ凸。BrickWallPanels と同じ向き付け:
                // 法線-Z: yaw0 原点は左端 / 法線+Z: yaw180 原点は右端 /
                // 法線+X: yaw270 原点は手前端 / 法線-X: yaw90 原点は奥端。
                Vector3 origin;
                float yaw;
                float startAlong; // 原点のワールド座標（模様の連続用）
                float dirSign;    // ローカル+X がワールド座標を増やす向きか
                if (run.AlongX && run.Normal.z < 0f)
                {
                    origin = new Vector3(run.A0, 0f, run.Fixed); yaw = 0f;
                    startAlong = run.A0; dirSign = 1f;
                }
                else if (run.AlongX)
                {
                    origin = new Vector3(run.A1, 0f, run.Fixed); yaw = 180f;
                    startAlong = run.A1; dirSign = -1f;
                }
                else if (run.Normal.x > 0f)
                {
                    origin = new Vector3(run.Fixed, 0f, run.A0); yaw = 270f;
                    startAlong = run.A0; dirSign = 1f;
                }
                else
                {
                    origin = new Vector3(run.Fixed, 0f, run.A1); yaw = 90f;
                    startAlong = run.A1; dirSign = -1f;
                }

                Texture2D tex = MakeWallTexture(src, sw, sh, length, startAlong, dirSign);
                Mesh mesh = ReliefTileMesh.Build(tex, length, WallHeight,
                    WallReliefDepth, WallBaseHeight, WallHeightLevels, WallGrooveThreshold, false);
                Object.Destroy(tex);
                if (mesh == null) continue;
                result.Owned.Add(mesh);

                GameObject chunk = new GameObject("WallRelief_" + i);
                chunk.transform.SetParent(go.transform, false);
                chunk.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, yaw, 0f));
                AddReliefRenderer(chunk, mesh, reliefMat);
            }

            // 壁コライダー: 矩形にマージ。高さ6m（従来どおり。凸凹は見た目だけ）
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
            return runs.Count;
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

        /// <summary>床に面した壁面を、まっすぐ連続する分だけ1枚のランにまとめる。</summary>
        static List<WallRun> CollectWallRuns(DungeonLayout L, bool[,] wall)
        {
            List<WallRun> runs = new List<WallRun>();
            int gw = DungeonLayout.GridW, gh = DungeonLayout.GridH;
            float cs = DungeonLayout.CellSize;

            // z=一定の面（法線±Z）: 行ごとに x 方向の連続をまとめる
            for (int z = 0; z < gh; z++)
            {
                for (int s = 0; s < 2; s++)
                {
                    int dz = s == 0 ? -1 : 1; // 床がある側
                    int x = 0;
                    while (x < gw)
                    {
                        if (!(wall[x, z] && L.IsFloor(x, z + dz))) { x++; continue; }
                        int start = x;
                        while (x < gw && wall[x, z] && L.IsFloor(x, z + dz)) x++;
                        WallRun run;
                        run.AlongX = true;
                        run.Fixed = DungeonLayout.CellMinZ(z) + (dz > 0 ? cs : 0f);
                        run.A0 = DungeonLayout.CellMinX(start);
                        run.A1 = DungeonLayout.CellMinX(x - 1) + cs;
                        run.Normal = dz > 0 ? Vector3.forward : Vector3.back;
                        runs.Add(run);
                    }
                }
            }

            // x=一定の面（法線±X）: 列ごとに z 方向の連続をまとめる
            for (int x = 0; x < gw; x++)
            {
                for (int s = 0; s < 2; s++)
                {
                    int dx = s == 0 ? -1 : 1; // 床がある側
                    int z = 0;
                    while (z < gh)
                    {
                        if (!(wall[x, z] && L.IsFloor(x + dx, z))) { z++; continue; }
                        int start = z;
                        while (z < gh && wall[x, z] && L.IsFloor(x + dx, z)) z++;
                        WallRun run;
                        run.AlongX = false;
                        run.Fixed = DungeonLayout.CellMinX(x) + (dx > 0 ? cs : 0f);
                        run.A0 = DungeonLayout.CellMinZ(start);
                        run.A1 = DungeonLayout.CellMinZ(z - 1) + cs;
                        run.Normal = dx > 0 ? Vector3.right : Vector3.left;
                        runs.Add(run);
                    }
                }
            }
            return runs;
        }

        /// <summary>
        /// 壁ラン1枚分のテクスチャ。横は WallTextureMetersX(54m) で1周、縦は
        /// WallTextureMetersY(9m) で1周。ワールド座標基準なのでランをまたいでも
        /// 模様が連続し、同じ一定パターンの繰り返しに見えない。
        /// </summary>
        static Texture2D MakeWallTexture(Color32[] src, int sw, int sh,
                                         float length, float startAlong, float dirSign)
        {
            float pixelsPerMeterX = sw / WallTextureMetersX;          // 256px / 54m ≒ 4.7px/m
            float pixelsPerMeterY = sh / WallTextureMetersY;        // 64px / 9m ≒ 7.1px/m
            int wPx = Mathf.Max(1, Mathf.RoundToInt(length * pixelsPerMeterX));
            int hPx = Mathf.Max(1, Mathf.RoundToInt(WallHeight * pixelsPerMeterY));
            Color32[] px = new Color32[wPx * hPx];
            for (int y = 0; y < hPx; y++)
            {
                float worldY = (y + 0.5f) / pixelsPerMeterY;
                int sy = Mathf.FloorToInt(PositiveMod(worldY, WallTextureMetersY) / WallTextureMetersY * sh);
                if (sy >= sh) sy = sh - 1;
                for (int x = 0; x < wPx; x++)
                {
                    float along = startAlong + dirSign * (x + 0.5f) / pixelsPerMeterX;
                    int sx = Mathf.FloorToInt(PositiveMod(along, WallTextureMetersX) / WallTextureMetersX * sw);
                    if (sx >= sw) sx = sw - 1;
                    px[y * wPx + x] = src[sy * sw + sx];
                }
            }
            return MakeTexture(px, wPx, hPx);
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

        static void AddReliefRenderer(GameObject chunk, Mesh mesh, Material mat)
        {
            MeshFilter mf = chunk.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = chunk.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            // テスト部屋の BrickWallPanels と同じ設定（影の計算を増やさない）
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        static Texture2D MakeTexture(Color32[] px, int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>
        /// factor×factor ブロックの中で最も暗いピクセルを選んで縮小する。
        /// 平均にすると1pxの目地・ひびが薄まって溝が消えるため、最暗を残す。
        /// </summary>
        static Color32[] DownsampleDarkest(Color32[] src, int w, int h, int factor, out int outW, out int outH)
        {
            outW = Mathf.Max(1, w / factor);
            outH = Mathf.Max(1, h / factor);
            Color32[] dst = new Color32[outW * outH];
            for (int y = 0; y < outH; y++)
            {
                for (int x = 0; x < outW; x++)
                {
                    Color32 darkest = src[(y * factor) * w + x * factor];
                    int darkestLum = Luminance(darkest);
                    for (int dy = 0; dy < factor; dy++)
                    {
                        for (int dx = 0; dx < factor; dx++)
                        {
                            Color32 c = src[(y * factor + dy) * w + x * factor + dx];
                            int lum = Luminance(c);
                            if (lum < darkestLum)
                            {
                                darkestLum = lum;
                                darkest = c;
                            }
                        }
                    }
                    dst[y * outW + x] = darkest;
                }
            }
            return dst;
        }

        static int Luminance(Color32 c)
        {
            return c.r * 299 + c.g * 587 + c.b * 114;
        }

        static int PositiveMod(int value, int modulus)
        {
            int r = value % modulus;
            return r < 0 ? r + modulus : r;
        }

        static float PositiveMod(float value, float modulus)
        {
            float r = value % modulus;
            return r < 0f ? r + modulus : r;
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
