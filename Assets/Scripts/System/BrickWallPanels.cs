using UnityEngine;

namespace KazGame.Core
{
    /// <summary>
    /// テスト部屋（TestRoomBootstrap が作る "TestRoom"）の四方の壁の内側に、レンガの凸凹パネルを貼る。
    /// 再生開始時に自動生成される。TestRoomBootstrap は変更しない。
    /// 壁キューブ（当たり判定付き）はそのまま残し、パネルにはコライダーを付けない。
    /// タイルの繰り返し回数は必ず整数で、壁の端でレンガが切れないよう、タイルの大きさを壁の長さに合わせて微調整する。
    /// </summary>
    public class BrickWallPanels : MonoBehaviour
    {
        private const string TextureResourcePath = "Textures/brick_tile";
        private const string LitShaderResourcePath = "Shaders/PixelVertexColorLit";
        private const string UnlitShaderResourcePath = "Shaders/PixelVertexColor";

        private static BrickWallPanels instance;

        [Header("Tile")]
        [Tooltip("タイル1枚の目安サイズ（m）。壁の長さを割って四捨五入した整数回だけ繰り返す")]
        [Min(0.25f)] public float tileWorldSize = 4f;
        [Tooltip("溝の底から最も高い面までの高さ差（m）")]
        [Min(0f)] public float reliefDepth = 0.035f;
        [Tooltip("溝の底の、壁面からの浮き（m）")]
        [Min(0f)] public float baseHeight = 0.01f;
        [Tooltip("目地より上の高さの段階数")]
        [Range(1, 8)] public int heightLevels = 2;
        [Tooltip("正規化した明るさがこの値以下なら溝（0～1）")]
        [Range(0f, 0.9f)] public float grooveThreshold = 0.45f;

        [Header("Placement")]
        [Tooltip("壁の親オブジェクト名（TestRoomBootstrap が作る名前）")]
        public string roomRootName = "TestRoom";
        [Tooltip("パネルの下端のY座標（床の上面）")]
        public float panelBottomY = 0f;

        private Mesh tileMesh;
        private Texture2D sourceTexture;
        private Material material;
        private Texture2D fallbackTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (instance != null)
            {
                return;
            }

            GameObject panelsObject = new GameObject("BrickWallPanels");
            panelsObject.AddComponent<BrickWallPanels>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;

            if (!TryBuild())
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }

            if (tileMesh != null)
            {
                Destroy(tileMesh);
            }
            if (material != null)
            {
                Destroy(material);
            }
            if (fallbackTexture != null)
            {
                Destroy(fallbackTexture);
            }
        }

        private bool TryBuild()
        {
            GameObject room = GameObject.Find(roomRootName);
            if (room == null)
            {
                return false; // テスト部屋が無いシーンでは何もしない
            }

            Transform north = room.transform.Find("Wall_North");
            Transform south = room.transform.Find("Wall_South");
            Transform east = room.transform.Find("Wall_East");
            Transform west = room.transform.Find("Wall_West");
            if (north == null || south == null || east == null || west == null)
            {
                Debug.LogWarning("BrickWallPanels: Wall_North/South/East/West が見つからないため、壁パネルを作りません。");
                return false;
            }

            // 壁キューブの内側の面から、部屋の内寸を求める
            float maxZ = north.position.z - north.lossyScale.z * 0.5f;
            float minZ = south.position.z + south.lossyScale.z * 0.5f;
            float maxX = east.position.x - east.lossyScale.x * 0.5f;
            float minX = west.position.x + west.lossyScale.x * 0.5f;
            float topY = north.position.y + north.lossyScale.y * 0.5f;

            float lengthX = maxX - minX;
            float lengthZ = maxZ - minZ;
            float wallHeight = topY - panelBottomY;
            if (lengthX <= 0f || lengthZ <= 0f || wallHeight <= 0f)
            {
                Debug.LogWarning("BrickWallPanels: 壁の内寸が不正なため、壁パネルを作りません。");
                return false;
            }

            sourceTexture = LoadTexture();
            material = CreateMaterial();
            if (sourceTexture == null || material == null)
            {
                Debug.LogWarning("BrickWallPanels: メッシュまたはマテリアルを作れませんでした。");
                return false;
            }

            // 部屋の内側から見て「右・上」の向きに並べる。原点は内側から見た左下の角。
            CreateWallPanel("BrickPanel_North", new Vector3(minX, panelBottomY, maxZ), 0f, lengthX, wallHeight);
            CreateWallPanel("BrickPanel_South", new Vector3(maxX, panelBottomY, minZ), 180f, lengthX, wallHeight);
            CreateWallPanel("BrickPanel_East", new Vector3(maxX, panelBottomY, maxZ), 90f, lengthZ, wallHeight);
            CreateWallPanel("BrickPanel_West", new Vector3(minX, panelBottomY, minZ), 270f, lengthZ, wallHeight);
            return true;
        }

        private void CreateWallPanel(string panelName, Vector3 origin, float yaw, float length, float wallHeight)
        {
            // 繰り返し回数は整数。壁全体を1枚の連続メッシュにして、タイル境界の継ぎ目を出さない。
            int countX = Mathf.Max(1, Mathf.RoundToInt(length / tileWorldSize));
            int countY = Mathf.Max(1, Mathf.RoundToInt(wallHeight / tileWorldSize));

            Texture2D tiled = BrickTextureData.CreateComposite(countX, countY, panelName.GetHashCode());
            Mesh wallMesh = ReliefTileMesh.Build(tiled, length, wallHeight, reliefDepth, baseHeight, heightLevels, grooveThreshold, true);
            Destroy(tiled);
            if (wallMesh == null)
            {
                return;
            }

            GameObject panel = new GameObject(panelName);
            panel.transform.SetParent(transform, false);
            panel.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, yaw, 0f));

            BoxCollider panelCollider = panel.AddComponent<BoxCollider>();
            panelCollider.center = new Vector3(length * 0.5f, wallHeight * 0.5f, -0.04f);
            panelCollider.size = new Vector3(length, wallHeight, 0.08f);

            MeshFilter meshFilter = panel.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = panel.AddComponent<MeshRenderer>();
            meshFilter.sharedMesh = wallMesh;
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        private static Texture2D MakeTiledTexture(Texture2D source, int countX, int countY)
        {
            Color32[] src = source.GetPixels32();
            int w = source.width;
            int h = source.height;
            var tiled = new Texture2D(w * countX, h * countY, TextureFormat.RGBA32, false);
            var dst = new Color32[w * countX * h * countY];
            for (int y = 0; y < h * countY; y++)
            {
                for (int x = 0; x < w * countX; x++)
                {
                    dst[y * w * countX + x] = src[(y % h) * w + (x % w)];
                }
            }
            tiled.SetPixels32(dst);
            tiled.filterMode = FilterMode.Point;
            tiled.wrapMode = TextureWrapMode.Repeat;
            tiled.Apply(false, false);
            return tiled;
        }

        private Texture2D LoadTexture()
        {
            Texture2D texture = Resources.Load<Texture2D>(TextureResourcePath);
            if (texture == null)
            {
                Debug.LogWarning("BrickWallPanels: Resources/Textures/brick_tile が見つからないため、コード生成のレンガ柄を使います。");
                fallbackTexture = BrickTextureData.Create();
                texture = fallbackTexture;
            }

            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Repeat;
            return texture;
        }

        private static Material CreateMaterial()
        {
            Shader shader = Resources.Load<Shader>(LitShaderResourcePath);
            if (shader == null || !shader.isSupported)
            {
                shader = Resources.Load<Shader>(UnlitShaderResourcePath);
            }
            if (shader == null || !shader.isSupported)
            {
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }
            if (shader == null || !shader.isSupported)
            {
                shader = Shader.Find("Sprites/Default");
            }
            if (shader == null)
            {
                return null;
            }
            return new Material(shader);
        }

        // 素材PNGが読めない場合の代替。32x32、継ぎ目なしのレンガ柄（4px周期の段、16px周期のレンガ）。
        private static Texture2D CreateFallbackTexture()
        {
            const int size = 32;
            Color32 mortar = new Color32(67, 67, 67, 255);
            Color32 mortarDark = new Color32(61, 60, 65, 255);
            Color32 faceTop = new Color32(127, 127, 127, 255);
            Color32 faceHighlight = new Color32(138, 138, 138, 255);
            Color32 face = new Color32(110, 110, 110, 255);
            Color32 faceShade = new Color32(98, 98, 98, 255);

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int row = y % 4;
                    int course = y / 4;
                    int u = (x + (course % 2) * 8) % 16;

                    Color32 color;
                    if (row == 0 || u == 0)
                    {
                        color = ((x + y) % 5 == 0) ? mortarDark : mortar;
                    }
                    else if (row == 3)
                    {
                        color = (u == 1) ? faceHighlight : faceTop;
                    }
                    else if (row == 2)
                    {
                        color = (u == 15) ? faceShade : face;
                    }
                    else
                    {
                        color = faceShade;
                    }
                    pixels[y * size + x] = color;
                }
            }

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "FallbackBrickTile";
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }
    }
}
