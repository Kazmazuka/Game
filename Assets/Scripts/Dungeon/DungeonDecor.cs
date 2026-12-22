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
        DungeonLayout built; GameObject root; Material stone, dark, red, water, flame;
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
            for (int x = 0; x < DungeonLayout.GridW; x++)
                for (int z = 0; z < DungeonLayout.GridH; z++)
                {
                    if (!L.Floor[x, z]) continue;
                    Box(At(x + 0.5f, H + 0.1f, z + 0.5f), new Vector3(CS, 0.2f, CS), dark);
                    for (int d = 0; d < 4; d++)
                    {
                        int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dz = d == 2 ? 1 : d == 3 ? -1 : 0;
                        int nx = x + dx, nz = z + dz;
                        if (nx >= 0 && nz >= 0 && nx < DungeonLayout.GridW && nz < DungeonLayout.GridH && L.Floor[nx, nz]) continue;
                        Vector3 p = At(x + 0.5f + dx * 0.38f, 2.4f, z + 0.5f + dz * 0.38f);
                        if (torches.Count < 48 && torches.TrueForAll(q => (q - p).sqrMagnitude > 49f)) torches.Add(p);
                    }
                }
            foreach (var p in torches)
            {
                Box(p, new Vector3(0.1f, 0.5f, 0.1f), dark);
                var f = Box(p + Vector3.up * 0.37f, new Vector3(0.18f, 0.26f, 0.18f), flame);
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
                        float x = c % 2 == 0 ? r.X + 0.4f : r.X + r.W - 0.4f, z = c < 2 ? r.Z + 0.4f : r.Z + r.H - 0.4f;
                        Box(At(x, H * 0.5f, z), new Vector3(0.9f, H * 0.5f, 0.9f), stone, PrimitiveType.Cylinder);
                        Box(At(x, 0.2f, z), new Vector3(1.2f, 0.4f, 1.2f), stone);
                    }
                if (boss)
                {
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
                else if ((L.Seed + i) % 2 == 0)
                {
                    Box(At(r.X + 0.25f, 0.08f, r.Z + r.H * 0.5f), new Vector3(0.8f, 0.02f, (r.H - 2) * CS), water);
                    Box(At(r.X + 0.04f, 1.3f, r.Z + r.H * 0.5f), new Vector3(0.06f, 2.6f, 0.7f), water);
                }
            }
        }

        void Update()
        {
            var L = DungeonBootstrap.IsDungeonActive ? DungeonBootstrap.CurrentLayout : null;
            if (L != built)
            {
                if (root != null) Destroy(root);
                lights.Clear(); built = L;
                if (L != null)
                {
                    if (stone == null)
                    {
                        stone = Mat(new Color(0.55f, 0.55f, 0.58f)); dark = Mat(new Color(0.24f, 0.22f, 0.22f));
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
