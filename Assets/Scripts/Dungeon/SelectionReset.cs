using KazGame.Difficulty;
using KazGame.GameLoop;
using UnityEngine;

namespace KazGame.Dungeon
{
    /// <summary>
    /// ダンジョンを出たら選択をダンジョン1に戻し、敵の倍率を元に戻す。
    /// DungeonTheme.EnemyFactor は「選択中のダンジョン」で決まるため、戻さないとキャンプの敵まで強いままになる。
    /// </summary>
    public class SelectionReset : MonoBehaviour
    {
        /// <summary>最後に出発したダンジョンのId（メニューのカーソル位置用）。</summary>
        public static int LastId = 1;
        bool wasActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { LastId = 1; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("SelectionReset").AddComponent<SelectionReset>(); }

        void Update()
        {
            bool active = DungeonBootstrap.IsDungeonActive;
            if (DungeonCatalog.SelectedId != 1) LastId = DungeonCatalog.SelectedId;
            if (wasActive && !active && DungeonCatalog.SelectedId != 1)
            {
                DungeonCatalog.SelectedId = 1;
                DifficultySettings.Refresh(); // キャンプに残る敵のHPを元の倍率へ
            }
            wasActive = active;
        }
    }

    /// <summary>水路・滝の色。溶岩ダンジョンでは溶岩色、それ以外は従来の青。</summary>
    internal static class DecorTheme
    {
        static Texture2D blue, lava;
        static bool changed;

        static Texture2D Make(bool lavaTex)
        {
            var t = new Texture2D(8, 8) { filterMode = FilterMode.Point };
            Color water = new Color(0.2f, 0.5f, 0.85f);
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 8; y++)
                {
                    Color c = water * (0.85f + 0.05f * ((x * 5 + y * 3) % 4)); // 従来の青と同じ式
                    if (lavaTex)
                    {
                        c = new Color(1f, 0.42f, 0.08f);
                        if ((x * 3 + y * 5) % 7 == 0) c = new Color(1f, 0.75f, 0.2f);
                        else if ((x + y * 2) % 9 == 0) c = new Color(0.55f, 0.15f, 0.04f);
                    }
                    t.SetPixel(x, y, c + Color.black);
                }
            t.Apply();
            return t;
        }

        public static void ApplyWater(Material water)
        {
            if (water == null) return;
            bool isLava = DungeonTheme.IsLava;
            if (!isLava && !changed) return; // 溶岩に変えていなければ何も触らない
            if (isLava)
            {
                if (lava == null) lava = Make(true);
                water.mainTexture = lava;
                water.EnableKeyword("_EMISSION");
                water.SetColor("_EmissionColor", new Color(1.5f, 0.55f, 0.1f));
            }
            else
            {
                if (blue == null) blue = Make(false);
                water.mainTexture = blue;
                water.SetColor("_EmissionColor", Color.black);
                water.DisableKeyword("_EMISSION");
            }
            changed = isLava;
        }
    }
}
