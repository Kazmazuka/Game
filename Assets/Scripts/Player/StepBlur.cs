using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KazGame.Player
{
    /// <summary>ステップ中だけモーションブラー・レンズ歪み・色収差をかける。</summary>
    public class StepBlur : MonoBehaviour
    {
        Volume volume; PlayerController player; UniversalAdditionalCameraData data; bool original;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { new GameObject("StepBlur").AddComponent<StepBlur>(); }

        void Start()
        {
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 100f; volume.weight = 0f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var mb = p.Add<MotionBlur>(); mb.intensity.Override(1f); mb.clamp.Override(0.2f);
            p.Add<LensDistortion>().intensity.Override(-0.35f);
            p.Add<ChromaticAberration>().intensity.Override(0.7f);
            volume.profile = p;
        }

        void LateUpdate()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (data == null && Camera.main != null)
            {
                data = Camera.main.GetUniversalAdditionalCameraData();
                original = data.renderPostProcessing;
            }
            if (player == null || data == null) return;
            bool on = player.IsStepping;
            volume.weight = Mathf.MoveTowards(volume.weight, on ? 1f : 0f, Time.deltaTime * (on ? 20f : 5f));
            data.renderPostProcessing = original || volume.weight > 0f || KazGame.Dungeon.FrozenTheme.IsFrozen;
        }
    }
}
