using System.Collections.Generic;
using KazGame.GameLoop;
using UnityEngine;
using UnityEngine.Rendering;

namespace KazGame.Dungeon
{
    /// <summary>ダンジョンごとの倍率と色味。水没遺跡を出ると元の設定に戻す。</summary>
    public class DungeonTheme : MonoBehaviour
    {
        public static bool IsSecond { get { return DungeonCatalog.SelectedId == 2; } }
        public static bool IsDrowned { get { return IsSecond && DungeonBootstrap.IsDungeonActive; } }
        public static bool IsThird { get { return DungeonCatalog.SelectedId == 3; } }
        public static bool IsLava { get { return IsThird && DungeonBootstrap.IsDungeonActive; } }
        public static float EnemyFactor { get { return IsThird ? 2.2f : IsSecond ? 1.6f : 1f; } }
        /// <summary>ボスはダンジョン1比で水没 x1.8 / 溶岩 x2.5（雑魚倍率との差分だけ掛ける）。</summary>
        public static float BossExtra { get { return IsThird ? 2.5f / 2.2f : IsSecond ? 1.8f / 1.6f : 1f; } }
        public static float RewardFactor { get { return IsLava ? 2f : IsDrowned ? 1.5f : 1f; } }

        readonly Dictionary<Light, Color> lights = new Dictionary<Light, Color>();
        int applied; // 0=通常 1=水没 2=溶岩
        bool oldFog;
        Color oldFogColor, oldAmbient;
        float oldDensity, timer;
        FogMode oldMode;
        AmbientMode oldAmbientMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            Shader.SetGlobalFloat("_KazDrowned", 0f);
            Shader.SetGlobalFloat("_KazLava", 0f);
            new GameObject("DungeonTheme").AddComponent<DungeonTheme>();
        }

        void LateUpdate()
        {
            int want = IsLava ? 2 : IsDrowned ? 1 : 0;
            if (want != applied)
            {
                if (applied != 0) Restore(); // 別テーマへ移る時も一度元に戻す
                if (want != 0) Apply(want);
            }
            if (applied == 0) return;
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.25f; // 後から増えるライト（松明・階移動）も染める
            foreach (Light l in FindObjectsByType<Light>())
            {
                if (lights.ContainsKey(l)) continue;
                lights[l] = l.color;
                l.color = l.color * (applied == 2 ? new Color(1f, 0.7f, 0.45f) : new Color(0.45f, 0.9f, 0.95f));
            }
        }

        void Apply(int theme)
        {
            applied = theme; timer = 0f;
            bool lava = theme == 2;
            oldFog = RenderSettings.fog; oldFogColor = RenderSettings.fogColor; oldMode = RenderSettings.fogMode;
            oldDensity = RenderSettings.fogDensity; oldAmbient = RenderSettings.ambientLight; oldAmbientMode = RenderSettings.ambientMode;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = lava ? 0.03f : 0.035f;
            RenderSettings.fogColor = lava ? new Color(0.16f, 0.05f, 0.02f) : new Color(0.03f, 0.14f, 0.15f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = lava ? new Color(0.40f, 0.21f, 0.14f) : new Color(0.16f, 0.34f, 0.36f);
            Shader.SetGlobalFloat("_KazDrowned", lava ? 0f : 1f);
            Shader.SetGlobalFloat("_KazLava", lava ? 1f : 0f);
        }

        void Restore()
        {
            applied = 0;
            RenderSettings.fog = oldFog; RenderSettings.fogColor = oldFogColor; RenderSettings.fogMode = oldMode;
            RenderSettings.fogDensity = oldDensity; RenderSettings.ambientMode = oldAmbientMode; RenderSettings.ambientLight = oldAmbient;
            foreach (var pair in lights) if (pair.Key != null) pair.Key.color = pair.Value;
            lights.Clear();
            Shader.SetGlobalFloat("_KazDrowned", 0f);
            Shader.SetGlobalFloat("_KazLava", 0f);
        }

        void OnDestroy() { if (applied != 0) Restore(); }
    }
}
