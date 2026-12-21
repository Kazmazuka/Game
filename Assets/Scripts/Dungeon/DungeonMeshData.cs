using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Dungeon
{
    /// <summary>1メッシュ分の頂点データ。AddQuadは法線の向きに合わせて巻き順を自動補正する。</summary>
    internal sealed class DungeonMeshData
    {
        readonly List<Vector3> _vertices = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Vector2> _uvs = new List<Vector2>();
        readonly List<int> _triangles = new List<int>();

        /// <summary>p0→p1→p2→p3 は四角形の外周を順にたどる頂点。normal が表になる向き。</summary>
        public void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal,
                            Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector2 uv3)
        {
            int b = _vertices.Count;
            _vertices.Add(p0); _vertices.Add(p1); _vertices.Add(p2); _vertices.Add(p3);
            _normals.Add(normal); _normals.Add(normal); _normals.Add(normal); _normals.Add(normal);
            _uvs.Add(uv0); _uvs.Add(uv1); _uvs.Add(uv2); _uvs.Add(uv3);

            // Unityの表面は時計回り。三角形(a,b,c)の表向き法線は Cross(b-a, c-a)。
            Vector3 cn = Vector3.Cross(p1 - p0, p2 - p0);
            if (Vector3.Dot(cn, normal) >= 0f)
            {
                _triangles.Add(b); _triangles.Add(b + 1); _triangles.Add(b + 2);
                _triangles.Add(b); _triangles.Add(b + 2); _triangles.Add(b + 3);
            }
            else
            {
                _triangles.Add(b); _triangles.Add(b + 2); _triangles.Add(b + 1);
                _triangles.Add(b); _triangles.Add(b + 3); _triangles.Add(b + 2);
            }
        }

        public Mesh ToMesh(string name)
        {
            Mesh m = new Mesh();
            m.name = name;
            m.SetVertices(_vertices);
            m.SetNormals(_normals);
            m.SetUVs(0, _uvs);
            m.SetTriangles(_triangles, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>
    /// セル位置ごとにメッシュを空間チャンクへ振り分ける。
    /// 1つの巨大メッシュにすると URP の「オブジェクトごとの追加ライト数」上限に当たって
    /// 部屋のPoint Lightが効かなくなるため、約12m角のチャンクに分けている。
    /// </summary>
    internal sealed class DungeonMeshSet
    {
        const int ChunkCells = 6;
        readonly Dictionary<int, DungeonMeshData> _map = new Dictionary<int, DungeonMeshData>();

        public DungeonMeshData ForCell(int cx, int cz)
        {
            int key = (cz / ChunkCells) * 1000 + (cx / ChunkCells);
            DungeonMeshData d;
            if (!_map.TryGetValue(key, out d))
            {
                d = new DungeonMeshData();
                _map.Add(key, d);
            }
            return d;
        }

        public Dictionary<int, DungeonMeshData> All { get { return _map; } }
    }
}
