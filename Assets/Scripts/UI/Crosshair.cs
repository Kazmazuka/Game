using UnityEngine;
using KazGame.Core;
using KazGame.Forge;
using KazGame.Magic;

namespace KazGame.UI
{
    /// <summary>
    /// 照準（案7）。9x9 のドット絵そのままをコード生成した小さなテクスチャで描く。
    /// 大きな画像は使わない: 白ドット9個＋黒縁取り込みで 11x11、Point フィルタ、無圧縮。
    /// 表示は整数倍（4倍 = 44px、白ドット部分は 36px）なのでドットがぼやけない。
    /// </summary>
    public class Crosshair : MonoBehaviour
    {
        // 9x9 グリッド（x,y、y は下向き、原点は左上）の白ドット位置。点対称。
        private static readonly Vector2Int[] Cells =
        {
            new Vector2Int(6, 0), new Vector2Int(7, 1), new Vector2Int(6, 2), new Vector2Int(8, 2), // 右上
            new Vector2Int(4, 4),                                                                     // 中央
            new Vector2Int(0, 6), new Vector2Int(2, 6), new Vector2Int(1, 7), new Vector2Int(2, 8), // 左下
        };

        private const int GridSize = 9;
        private const int TextureSize = GridSize + 2; // 黒縁取り1ドット分
        private const int Scale = 4;                  // 整数倍表示

        private Texture2D texture;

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
            texture = BuildTexture();
        }

        private static Texture2D BuildTexture()
        {
            Texture2D tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

            Color[] pixels = new Color[TextureSize * TextureSize]; // 全部透明

            // 黒縁取り: 白ドットの上下左右に黒を置く（斜めまで塗ると潰れるので4方向のみ）
            Vector2Int[] dirs =
            {
                new Vector2Int(0, -1), new Vector2Int(0, 1),
                new Vector2Int(-1, 0), new Vector2Int(1, 0),
            };
            foreach (Vector2Int cell in Cells)
            {
                foreach (Vector2Int dir in dirs)
                {
                    SetCell(pixels, cell.x + dir.x, cell.y + dir.y, Color.black);
                }
            }

            // 白ドット本体
            foreach (Vector2Int cell in Cells)
            {
                SetCell(pixels, cell.x, cell.y, Color.white);
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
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
            if (Event.current.type != EventType.Repaint || texture == null)
            {
                return;
            }

            // カーソル未ロック（インベントリ・鍛冶・メニュー等）やホイール表示中は出さない
            if (!CursorLockController.IsLocked || SpellWheel.IsOpen || InventoryUI.IsOpen || ForgeUI.IsOpen)
            {
                return;
            }

            int size = TextureSize * Scale;
            int x = (Screen.width - size) / 2;
            int y = (Screen.height - size) / 2;
            GUI.DrawTexture(new Rect(x, y, size, size), texture);
        }
    }
}
