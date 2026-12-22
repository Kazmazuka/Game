using UnityEngine;

namespace KazGame.Dungeon
{
    /// <summary>
    /// ダンジョンの床用ドット絵（32x32、4m四方に貼る＝1枚2mの石板）。
    /// 壁のレンガと同じ暖色寄りの灰褐色に、暗い目地。目地は溝（輝度0.3未満）になり、板の面は
    /// すべて同じ高さの段（輝度0.37〜0.45）に収めて、ランダムな凸凹が出ないようにしている。
    /// </summary>
    internal static class DungeonFloorTexture
    {
        public static Texture2D Create()
        {
            const int N = 32;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                int row = y / 16, off = row == 0 ? 0 : 8;
                for (int x = 0; x < N; x++)
                {
                    int bx = (x + off) % N;
                    bool joint = y % 16 == 15 || bx % 16 == 15;
                    if (joint) { px[y * N + x] = new Color32(48, 44, 42, 255); continue; }
                    int slab = row * 2 + (bx / 16);
                    int shade = (slab * 5 % 4) * 3 - 4;                  // 板ごとのわずかな明暗
                    int noise = ((x * 7 + y * 13 + slab * 3) % 5) - 2;   // 細かい粒
                    int v = 112 + shade + noise * 2;
                    px[y * N + x] = new Color32((byte)(v + 8), (byte)(v - 2), (byte)(v - 10), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
