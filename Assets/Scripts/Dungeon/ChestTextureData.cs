using UnityEngine;

namespace KazGame.Dungeon
{
    /// <summary>宝箱用の16x16ドット絵テクスチャとマテリアルをコードで生成する（バイナリ素材なし）。</summary>
    internal static class ChestTextureData
    {
        const int S = 16;

        static Material s_wood;
        static Material s_lock;
        static Material s_inner;

        public static Material GetWoodMaterial()
        {
            if (s_wood == null)
                s_wood = DungeonMaterials.CreateTextured(CreateWoodTexture(), "ChestWood", 0.05f);
            return s_wood;
        }

        public static Material GetLockMaterial()
        {
            if (s_lock == null)
                s_lock = DungeonMaterials.CreateTextured(CreateLockTexture(), "ChestLock", 0.35f);
            return s_lock;
        }

        /// <summary>空洞の内側用（暗い木）。</summary>
        public static Material GetInnerMaterial()
        {
            if (s_inner == null)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                var c = new Color32(42, 28, 16, 255);
                tex.SetPixels32(new[] { c, c, c, c }); tex.Apply();
                s_inner = DungeonMaterials.CreateTextured(tex, "ChestInner", 0f);
            }
            return s_inner;
        }

        static int Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 73856093 ^ y * 19349663 ^ s * 83492791;
                h ^= h >> 13;
                return h & 0x7fffffff;
            }
        }

        /// <summary>木の板（横目）＋左右の縦の金属帯＋上下の金属リム＋リベット。箱本体と蓋で共用。</summary>
        static Texture2D CreateWoodTexture()
        {
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[S * S];

            Color32 woodD = new Color32(98, 62, 32, 255);
            Color32 woodM = new Color32(136, 88, 46, 255);
            Color32 woodL = new Color32(166, 114, 62, 255);
            Color32 metalD = new Color32(58, 60, 70, 255);
            Color32 metalM = new Color32(104, 108, 122, 255);
            Color32 metalL = new Color32(170, 176, 190, 255);
            Color32 rivet = new Color32(214, 218, 228, 255);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int plank = y / 4;
                    int h = Hash(x, y, plank);
                    Color32 c = (h % 7 == 0) ? woodL : ((h % 3 == 0) ? woodD : woodM);
                    if (y % 4 == 0) c = woodD; // 板の継ぎ目

                    // 縦の金属帯（x=2..3 と x=12..13）
                    bool band = (x >= 2 && x <= 3) || (x >= 12 && x <= 13);
                    if (band)
                    {
                        c = (x == 2 || x == 12) ? metalL : metalM;
                        if (y == 5 || y == 10) c = rivet;
                    }

                    // 上下の金属リム
                    if (y == 0) c = metalD;
                    else if (y == 1) c = metalM;
                    else if (y == 14) c = metalM;
                    else if (y == 15) c = metalL;

                    px[y * S + x] = c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false);
            tex.name = "ChestWoodTex";
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        /// <summary>金色の錠前プレート＋鍵穴。</summary>
        static Texture2D CreateLockTexture()
        {
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[S * S];

            Color32 gold = new Color32(232, 192, 62, 255);
            Color32 goldD = new Color32(160, 120, 26, 255);
            Color32 goldL = new Color32(255, 232, 130, 255);
            Color32 black = new Color32(22, 16, 12, 255);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Color32 c = gold;
                    bool edge = x == 0 || y == 0 || x == S - 1 || y == S - 1;
                    if (edge) c = goldD;
                    else if (y == S - 2 || x == 1) c = goldL; // 左上のハイライト
                    px[y * S + x] = c;
                }
            }

            // 鍵穴（丸＋縦の細い穴）
            int[,] hole =
            {
                { 7, 10 }, { 8, 10 }, { 6, 9 }, { 7, 9 }, { 8, 9 }, { 9, 9 },
                { 7, 11 }, { 8, 11 }, { 6, 10 }, { 9, 10 },
                { 7, 8 }, { 8, 8 }, { 7, 7 }, { 8, 7 }, { 7, 6 }, { 8, 6 }, { 7, 5 }, { 8, 5 }
            };
            for (int i = 0; i < hole.GetLength(0); i++)
                px[hole[i, 1] * S + hole[i, 0]] = black;

            tex.SetPixels32(px);
            tex.Apply(false);
            tex.name = "ChestLockTex";
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }
    }
}
