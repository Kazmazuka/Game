using System.Collections.Generic;
using KazGame.Floors;
using KazGame.GameLoop;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KazGame.Dungeon
{
    /// <summary>ダンジョン4「氷結の霊廟」の登録・倍率・氷の色味・移動速度低下。ダンジョン1〜3のコードには触れない。</summary>
    public class FrozenTheme : MonoBehaviour
    {
        public const int DungeonId = 4;
        public static int LavaClears;                      // 溶岩の鍛冶遺跡のクリア回数（セーブ対象）
        public static bool IsSelected { get { return DungeonCatalog.SelectedId == DungeonId; } }
        public static bool IsFrozen { get { return IsSelected && DungeonBootstrap.IsDungeonActive; } }

        // ---- 倍率（READMEに記載）。選択中のみ（出ると SelectionReset が選択を戻す） ----
        public static float EnemyFactor { get { return IsSelected ? 2.8f : 1f; } }
        /// <summary>ボスHPの追加分。敵 x2.8 に掛けて合計 x3.2。</summary>
        public static float BossHp { get { return IsSelected ? 3.2f / 2.8f : 1f; } }
        /// <summary>ボス攻撃の補正。敵 x2.8 に掛けて合計 x2.5（溶岩と同じ。叩きつけを悪化させない上限）。</summary>
        public static float BossDamage { get { return IsSelected ? 2.5f / 2.8f : 1f; } }
        public static float Reward { get { return IsFrozen ? 2.5f : 1f; } }

        // ---- 移動速度低下（氷の衝撃波） ----
        static float slowUntil, slowMul = 1f;
        public static float Slow { get { return Time.time < slowUntil ? slowMul : 1f; } }
        public static void ApplySlow(float seconds, float mul) { slowUntil = Time.time + seconds; slowMul = mul; }

        // ---- ボスの氷パレット（石A, 石B, 石C, 暗, 苔→霜, 苔2→霜2）と目 ----
        public static readonly Color[] Palette =
        {
            new Color(0.55f, 0.68f, 0.78f), new Color(0.42f, 0.55f, 0.68f), new Color(0.72f, 0.85f, 0.92f),
            new Color(0.20f, 0.30f, 0.42f), new Color(0.85f, 0.93f, 0.98f), new Color(0.65f, 0.82f, 0.95f),
        };
        public static readonly Color Eye = new Color(0.8f, 0.95f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { LavaClears = 0; slowUntil = 0f; slowMul = 1f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (!DungeonCatalog.All.Exists(d => d.Id == DungeonId))
                DungeonCatalog.All.Add(new DungeonDefinition(DungeonId, "氷結の霊廟", "凍てつく霊廟。最も危険だが、最も実り多い。",
                    "溶岩の鍛冶遺跡を1回クリア", 3, () => LavaClears >= 1));
            new GameObject("FrozenTheme").AddComponent<FrozenTheme>();
        }

        // ---- 見た目 ----
        readonly Dictionary<Light, Color> lights = new Dictionary<Light, Color>();
        bool applied, oldFog;
        Color oldFogColor, oldAmbient;
        float oldDensity, timer;
        FogMode oldMode;
        AmbientMode oldAmbientMode;
        Volume volume;
        int runDungeon = 1, lastClear;

        void Start()
        {
            lastClear = FloorRunManager.ClearCount;
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 50f; volume.weight = 0f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var ca = p.Add<ColorAdjustments>();
            ca.colorFilter.Override(new Color(0.72f, 0.9f, 1.15f)); // 氷の色調
            ca.saturation.Override(-22f);
            ca.contrast.Override(8f);
            volume.profile = p;
        }

        void Update()
        {
            // 溶岩のクリア回数: クリア回数が増えたとき、直前にいたダンジョンが3なら加算
            if (DungeonBootstrap.IsDungeonActive) runDungeon = DungeonCatalog.SelectedId;
            int clears = FloorRunManager.ClearCount;
            if (clears > lastClear && runDungeon == 3) LavaClears += clears - lastClear;
            lastClear = clears;

            bool want = IsFrozen;
            if (want != applied) { if (want) Apply(); else Restore(); }
            if (volume != null) volume.weight = Mathf.MoveTowards(volume.weight, want ? 1f : 0f, Time.unscaledDeltaTime * 2f);
            if (!applied) return;
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.25f;
            foreach (Light l in FindObjectsByType<Light>())
            {
                if (lights.ContainsKey(l)) continue;
                lights[l] = l.color;
                l.color = l.color * new Color(0.75f, 0.92f, 1.15f);
            }
        }

        void Apply()
        {
            applied = true; timer = 0f;
            oldFog = RenderSettings.fog; oldFogColor = RenderSettings.fogColor; oldMode = RenderSettings.fogMode;
            oldDensity = RenderSettings.fogDensity; oldAmbient = RenderSettings.ambientLight; oldAmbientMode = RenderSettings.ambientMode;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.028f;
            RenderSettings.fogColor = new Color(0.4f, 0.58f, 0.74f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.46f, 0.6f);
            Shader.SetGlobalFloat("_KazFrozen", 1f); // 壁床シェーダー側に _KazFrozen を足した場合に使われる（READMEの任意パッチ）
        }

        void Restore()
        {
            applied = false;
            RenderSettings.fog = oldFog; RenderSettings.fogColor = oldFogColor; RenderSettings.fogMode = oldMode;
            RenderSettings.fogDensity = oldDensity; RenderSettings.ambientMode = oldAmbientMode; RenderSettings.ambientLight = oldAmbient;
            foreach (var pair in lights) if (pair.Key != null) pair.Key.color = pair.Value;
            lights.Clear();
            Shader.SetGlobalFloat("_KazFrozen", 0f);
        }

        void OnDestroy() { if (applied) Restore(); }
    }
}
