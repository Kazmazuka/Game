using KazGame.Player;
using UnityEngine;

namespace KazGame.Core
{
    /// <summary>
    /// 空のGameObjectに付けるだけで、テスト部屋・プレイヤー・カーソルロックを生成する。
    /// 既存の Main Camera はプレイヤーの子に付け替える（無ければ新規作成）。
    /// </summary>
    public class TestRoomBootstrap : MonoBehaviour
    {
        [Header("What to build")]
        public bool buildTestRoom = true;
        public bool spawnPlayer = true;

        [Header("Room")]
        public Vector2 roomSize = new Vector2(40f, 40f);
        [Min(1f)] public float tileSize = 4f;
        [Min(1f)] public float wallHeight = 6f;
        [Min(0.5f)] public float wallThickness = 1f;

        [Header("Player")]
        public Vector3 spawnPosition = new Vector3(0f, 0.1f, -16f);
        [Tooltip("開始時の向き（度）。0 で +Z 方向を向く")]
        public float spawnYaw = 0f;

        [Header("Colors")]
        public Color floorColorA = new Color(0.36f, 0.55f, 0.33f);
        public Color floorColorB = new Color(0.30f, 0.47f, 0.28f);
        public Color wallColor = new Color(0.55f, 0.42f, 0.32f);
        public Color stepColor = new Color(0.85f, 0.75f, 0.50f);
        public Color[] blockPalette = new Color[]
        {
            new Color(0.88f, 0.35f, 0.30f),
            new Color(0.30f, 0.55f, 0.88f),
            new Color(0.95f, 0.78f, 0.25f),
            new Color(0.62f, 0.40f, 0.80f),
            new Color(0.30f, 0.75f, 0.70f),
            new Color(0.92f, 0.55f, 0.22f)
        };

        private readonly VoxelMaterialFactory materials = new VoxelMaterialFactory();
        private Material floorMaterial;
        private Transform roomRoot;

        private void Awake()
        {
            if (GetComponent<CursorLockController>() == null)
            {
                gameObject.AddComponent<CursorLockController>();
            }

            if (buildTestRoom)
            {
                BuildTestRoom();
            }

            if (spawnPlayer)
            {
                SpawnPlayer();
            }
        }

        private void OnDestroy()
        {
            materials.DestroyAll();
        }

        // ------------------------------------------------------------------
        // Player
        // ------------------------------------------------------------------

        private void SpawnPlayer()
        {
            GameObject playerObject = new GameObject("Player");
            playerObject.transform.SetPositionAndRotation(spawnPosition, Quaternion.Euler(0f, spawnYaw, 0f));

            PlayerLook look = playerObject.AddComponent<PlayerLook>();
            playerObject.AddComponent<PlayerController>(); // CharacterController は RequireComponent で自動追加

            Camera playerCamera = Camera.main;
            if (playerCamera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                playerCamera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            playerCamera.transform.SetParent(playerObject.transform, false);
            look.cameraTransform = playerCamera.transform;
        }

        // ------------------------------------------------------------------
        // Test room
        // ------------------------------------------------------------------

        private void BuildTestRoom()
        {
            roomRoot = new GameObject("TestRoom").transform;

            if (floorMaterial == null) floorMaterial = FloorTextureData.CreateMaterial();
            int tilesX = Mathf.Max(1, Mathf.CeilToInt(roomSize.x / tileSize));
            int tilesZ = Mathf.Max(1, Mathf.CeilToInt(roomSize.y / tileSize));
            float halfX = tilesX * tileSize * 0.5f;
            float halfZ = tilesZ * tileSize * 0.5f;

            // 床：市松模様のタイル（上面が y = 0）
            for (int ix = 0; ix < tilesX; ix++)
            {
                for (int iz = 0; iz < tilesZ; iz++)
                {
                    Vector3 center = new Vector3(-halfX + (ix + 0.5f) * tileSize, -1f, -halfZ + (iz + 0.5f) * tileSize);
                    GameObject floorTile = AddBlock("Floor_" + ix + "_" + iz, center, new Vector3(tileSize, 1f, tileSize), Color.white);
                    floorTile.GetComponent<Renderer>().sharedMaterial = floorMaterial;
                }
            }

            // 床の凸凹（目地が溝になる）
            GameObject floorRelief = new GameObject("FloorRelief");
            floorRelief.transform.SetParent(roomRoot, false);
            floorRelief.transform.localPosition = new Vector3(-halfX, 0.02f, -halfZ);
            floorRelief.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            MeshFilter reliefFilter = floorRelief.AddComponent<MeshFilter>();
            reliefFilter.mesh = ReliefTileMesh.Build(FloorTextureData.CreateReliefTexture(), halfX * 2f, halfZ * 2f, 0.05f, 0.01f, 2, 0.45f, true);
            floorRelief.AddComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("KazGame/PixelVertexColorLit") ?? Shader.Find("Universal Render Pipeline/Lit"));

            // 壁（四方）
            float wallSizeY = wallHeight + 1f;
            float wallCenterY = (wallHeight - 1f) * 0.5f; // 下端 -1、上端 wallHeight
            float outerX = halfX * 2f + wallThickness * 2f;
            float outerZ = halfZ * 2f + wallThickness * 2f;
            AddBlock("Wall_North", new Vector3(0f, wallCenterY, halfZ + wallThickness * 0.5f), new Vector3(outerX, wallSizeY, wallThickness), wallColor);
            AddBlock("Wall_South", new Vector3(0f, wallCenterY, -halfZ - wallThickness * 0.5f), new Vector3(outerX, wallSizeY, wallThickness), wallColor);
            AddBlock("Wall_East", new Vector3(halfX + wallThickness * 0.5f, wallCenterY, 0f), new Vector3(wallThickness, wallSizeY, outerZ), wallColor);
            AddBlock("Wall_West", new Vector3(-halfX - wallThickness * 0.5f, wallCenterY, 0f), new Vector3(wallThickness, wallSizeY, outerZ), wallColor);

            // 目印の角柱
            float cornerX = halfX - 2f;
            float cornerZ = halfZ - 2f;
            AddBlock("Landmark_NE", new Vector3(cornerX, 0f, cornerZ), new Vector3(2f, 8f, 2f), Palette(0));
            AddBlock("Landmark_NW", new Vector3(-cornerX, 0f, cornerZ), new Vector3(2f, 8f, 2f), Palette(1));
            AddBlock("Landmark_SE", new Vector3(cornerX, 0f, -cornerZ), new Vector3(2f, 8f, 2f), Palette(2));
            AddBlock("Landmark_SW", new Vector3(-cornerX, 0f, -cornerZ), new Vector3(2f, 8f, 2f), Palette(3));

            BuildStairs();
            BuildJumpBlocks();
            BuildDashPillars();
            BuildRamp();
            BuildScatter();
        }

        // 左側：段差0.25mの階段 → 高さ2.5mの台地
        private void BuildStairs()
        {
            const int stepCount = 10;
            const float stepHeight = 0.25f;
            const float stepDepth = 1.2f;
            const float startZ = -10f;
            const float centerX = -12f;

            for (int i = 1; i <= stepCount; i++)
            {
                Color color = (i % 2 == 0) ? stepColor : Color.Lerp(stepColor, Color.black, 0.1f);
                Vector3 bottomCenter = new Vector3(centerX, 0f, startZ + (i - 0.5f) * stepDepth);
                AddBlock("Stair_" + i, bottomCenter, new Vector3(4f, stepHeight * i, stepDepth), color);
            }

            float platformStartZ = startZ + stepCount * stepDepth;
            AddBlock("Stair_Platform", new Vector3(centerX, 0f, platformStartZ + 4f), new Vector3(8f, stepHeight * stepCount, 8f), Palette(4));
        }

        // 中央：高さ 0.5 / 1.0 / 1.5 / 2.0 の障害物（既定ジャンプ力では 1.0 まで乗れる）
        private void BuildJumpBlocks()
        {
            float[] heights = { 0.5f, 1.0f, 1.5f, 2.0f };
            for (int i = 0; i < heights.Length; i++)
            {
                AddBlock("JumpBlock_" + heights[i].ToString("0.0"), new Vector3(-6f + 4f * i, 0f, -6f), new Vector3(2f, heights[i], 2f), Palette(i));
            }
        }

        // 右側：間隔 3〜4m の足場（ダッシュジャンプ確認用）
        private void BuildDashPillars()
        {
            float[] zPositions = { -12f, -7f, -2f, 4f };
            for (int i = 0; i < zPositions.Length; i++)
            {
                AddBlock("DashPillar_" + i, new Vector3(12f, 0f, zPositions[i]), new Vector3(2f, 1f, 2f), Palette(i + 2));
            }
            AddBlock("DashPillar_Goal", new Vector3(12f, 0f, 12f), new Vector3(6f, 1f, 6f), Palette(5));
        }

        // 傾斜約20度のスロープ（slopeLimit確認用）
        private void BuildRamp()
        {
            AddBlock("Ramp", new Vector3(6f, 0.85f, 11f), new Vector3(4f, 0.3f, 6f), Palette(1), Quaternion.Euler(-20f, 0f, 0f));
        }

        // 奥側：スケール感確認用の散らばったブロック
        private void BuildScatter()
        {
            AddBlock("Scatter_0", new Vector3(-6f, 0f, 10f), new Vector3(1f, 1f, 1f), Palette(0));
            AddBlock("Scatter_1", new Vector3(-3f, 0f, 13f), new Vector3(1.5f, 0.75f, 1.5f), Palette(2));
            AddBlock("Scatter_2", new Vector3(0f, 0f, 9f), new Vector3(1f, 2f, 1f), Palette(3));
            AddBlock("Scatter_3", new Vector3(2f, 0f, 15f), new Vector3(2f, 0.5f, 2f), Palette(4));
            AddBlock("Scatter_4", new Vector3(-1f, 0f, 16f), new Vector3(1f, 1.5f, 1f), Palette(5));
            AddBlock("Scatter_5", new Vector3(-8f, 0f, 15f), new Vector3(3f, 1f, 1f), Palette(1));
        }

        private Color Palette(int index)
        {
            if (blockPalette == null || blockPalette.Length == 0)
            {
                return Color.gray;
            }
            return blockPalette[index % blockPalette.Length];
        }

        private GameObject AddBlock(string blockName, Vector3 bottomCenter, Vector3 size, Color color)
        {
            return AddBlock(blockName, bottomCenter, size, color, Quaternion.identity);
        }

        /// <summary>bottomCenter は箱の底面中心。単色マテリアルのCubeを1つ置く。</summary>
        private GameObject AddBlock(string blockName, Vector3 bottomCenter, Vector3 size, Color color, Quaternion rotation)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = blockName;
            cube.transform.SetParent(roomRoot, false);
            cube.transform.localPosition = bottomCenter + Vector3.up * (size.y * 0.5f);
            cube.transform.localRotation = rotation;
            cube.transform.localScale = size;
            cube.GetComponent<Renderer>().sharedMaterial = materials.Get(color);
            return cube;
        }
    }
}
