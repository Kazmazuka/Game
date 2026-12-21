using UnityEngine;
using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Forge;
using KazGame.Items;
using KazGame.Magic;

namespace KazGame.UI
{
    /// <summary>
    /// 照準。9x9 のドット絵そのままをコード生成した小さなテクスチャで描く（白ドット＋黒縁取り込みで 11x11、
    /// Point フィルタ、無圧縮、整数倍表示）。大きな画像は使わない。
    /// 状態（優先順: インタラクト対象 &gt; 全魔法ON &gt; 通常）:
    ///  - 通常（魔法が最大までONでない）: 案4（X型ドット、中央ドットなし）
    ///  - 落ちてるアイテム・宝箱・鍛冶に目が合っている: 案6（ブラケット＋中央ドット）
    ///  - 使える魔法が全部ON: 案7（中央ドット固定、周りの三角2つが中央の周りを公転）
    /// </summary>
    public class Crosshair : MonoBehaviour
    {
        // 案4: X型ドット（9x9、x,y、y下向き、原点左上）。中央ドットなし。
        private static readonly Vector2Int[] Cells4 =
        {
            new Vector2Int(0, 0), new Vector2Int(1, 1), new Vector2Int(7, 1), new Vector2Int(8, 0),
            new Vector2Int(1, 7), new Vector2Int(0, 8), new Vector2Int(7, 7), new Vector2Int(8, 8),
        };

        // 案6: ブラケット＋中央ドット。
        private static readonly Vector2Int[] Cells6 =
        {
            new Vector2Int(1, 3), new Vector2Int(1, 4), new Vector2Int(1, 5),
            new Vector2Int(7, 3), new Vector2Int(7, 4), new Vector2Int(7, 5),
            new Vector2Int(4, 4),
        };

        // 案7: 右上・左下の三角クラスタ（点対称）。中央ドットは別途固定。
        private static readonly Vector2Int[] ClusterA =
        {
            new Vector2Int(6, 0), new Vector2Int(7, 1), new Vector2Int(6, 2), new Vector2Int(8, 2),
        };
        private static readonly Vector2Int[] ClusterB =
        {
            new Vector2Int(0, 6), new Vector2Int(2, 6), new Vector2Int(1, 7), new Vector2Int(2, 8),
        };

        private const int GridSize = 9;
        private const int TextureSize = GridSize + 2; // 黒縁取り1ドット分
        private const int Scale = 4;                  // 整数倍表示
        private const float Center = 4f;              // 9x9 の中央セル
        private const float OrbitDegreesPerSecond = 180f; // 1回転2秒
        private const float InteractRayDistance = 3f;     // 宝箱2.5m・鍛冶3mに合わせる

        private Texture2D texture4;
        private Texture2D texture6;
        private Texture2D texture7;
        private int lastOrbitStep = int.MinValue;
        private bool aimingInteractable;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindAnyObjectByType<Crosshair>() != null)
            {
                return;
            }

            GameObject go = new GameObject("[Crosshair]");
            DontDestroyOnLoad(go);
            go.AddComponent<Crosshair>();
        }

        private void Awake()
        {
            texture4 = BuildTexture(Cells4);
            texture6 = BuildTexture(Cells6);
            texture7 = BuildTexture(Cells7At(0f));
        }

        private void Update()
        {
            aimingInteractable = DetectInteractable();
        }

        // 落ちてるアイテムは DropInteractor の照準判定をそのまま使う。
        // 宝箱・鍛冶は中央レイで当たったもの（未開封の宝箱 / ForgeStation 配下）。
        private static bool DetectInteractable()
        {
            if (DropInteractor.Target != null)
            {
                return true;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return false;
            }

            RaycastHit hit;
            if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out hit,
                    InteractRayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                return false;
            }

            TreasureChest chest = hit.transform.GetComponentInParent<TreasureChest>();
            if (chest != null)
            {
                return !chest.IsOpened;
            }

            Transform t = hit.transform;
            while (t != null)
            {
                if (t.name == "ForgeStation")
                {
                    return true;
                }
                t = t.parent;
            }

            return false;
        }

        private static bool AllMagicOn
        {
            get
            {
                int available = WeaponSpellResolver.AvailableSpells.Count;
                return available > 0 && SpellWheel.EnabledSpells.Count >= available;
            }
        }

        // 案7のセル配置。中央ドット固定、三角クラスタは形を保ったまま重心が中央の周りを公転する。
        // 位置はセル単位にスナップするのでドット絵のまま回る。
        private static Vector2Int[] Cells7At(float angleDegrees)
        {
            var cells = new Vector2Int[9];
            cells[0] = new Vector2Int(4, 4);
            PlaceCluster(ClusterA, angleDegrees, cells, 1);
            PlaceCluster(ClusterB, angleDegrees, cells, 5);
            return cells;
        }

        private static void PlaceCluster(Vector2Int[] cluster, float angleDegrees, Vector2Int[] dst, int offset)
        {
            Vector2 centroid = Vector2.zero;
            foreach (Vector2Int cell in cluster)
            {
                centroid += new Vector2(cell.x, cell.y);
            }
            centroid /= cluster.Length;

            float rad = angleDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            Vector2 rel = centroid - new Vector2(Center, Center);
            // y下向き座標での回転（画面上は時計回り）
            Vector2 rotated = new Vector2(rel.x * cos - rel.y * sin, rel.x * sin + rel.y * cos);
            Vector2 newCentroid = new Vector2(Center, Center) + rotated;

            for (int i = 0; i < cluster.Length; i++)
            {
                Vector2 pos = newCentroid + (new Vector2(cluster[i].x, cluster[i].y) - centroid);
                dst[offset + i] = new Vector2Int(
                    Mathf.Clamp(Mathf.RoundToInt(pos.x), 0, GridSize - 1),
                    Mathf.Clamp(Mathf.RoundToInt(pos.y), 0, GridSize - 1));
            }
        }

        private static Texture2D BuildTexture(Vector2Int[] cells)
        {
            Texture2D tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            FillTexture(tex, cells);
            return tex;
        }

        private static void FillTexture(Texture2D tex, Vector2Int[] cells)
        {
            Color[] pixels = new Color[TextureSize * TextureSize]; // 全部透明

            // 黒縁取り: 白ドットの上下左右に黒を置く（斜めまで塗ると潰れるので4方向のみ）
            Vector2Int[] dirs =
            {
                new Vector2Int(0, -1), new Vector2Int(0, 1),
                new Vector2Int(-1, 0), new Vector2Int(1, 0),
            };
            foreach (Vector2Int cell in cells)
            {
                foreach (Vector2Int dir in dirs)
                {
                    SetCell(pixels, cell.x + dir.x, cell.y + dir.y, Color.black);
                }
            }

            // 白ドット本体
            foreach (Vector2Int cell in cells)
            {
                SetCell(pixels, cell.x, cell.y, Color.white);
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
        }

        // グリッド座標（y下向き、縁取り分+1）→ テクスチャ座標（y上向き）に変換して置く
        private static void SetCell(Color[] pixels, int gridX, int gridY, Color color)
        {
            int x = gridX + 1;
            int y = TextureSize - 1 - (gridY + 1);
            if (x < 0 || x >= TextureSize || y < 0 || y >= TextureSize)
            {
                return;
            }

            pixels[y * TextureSize + x] = color;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || texture4 == null)
            {
                return;
            }

            // カーソル未ロック（インベントリ・鍛冶・メニュー等）やホイール表示中は出さない
            if (!CursorLockController.IsLocked || SpellWheel.IsOpen || InventoryUI.IsOpen || ForgeUI.IsOpen)
            {
                return;
            }

            Texture2D tex;
            if (aimingInteractable)
            {
                tex = texture6;
            }
            else if (AllMagicOn)
            {
                // 公転: 角度を5度刻みにして、変わったときだけ11x11テクスチャを作り直す
                float angle = Time.time * OrbitDegreesPerSecond;
                int step = Mathf.FloorToInt(angle / 5f);
                if (step != lastOrbitStep)
                {
                    lastOrbitStep = step;
                    FillTexture(texture7, Cells7At(step * 5f));
                }
                tex = texture7;
            }
            else
            {
                tex = texture4;
            }

            int size = TextureSize * Scale;
            int x = (Screen.width - size) / 2;
            int y = (Screen.height - size) / 2;
            GUI.DrawTexture(new Rect(x, y, size, size), tex);
        }
    }
}
