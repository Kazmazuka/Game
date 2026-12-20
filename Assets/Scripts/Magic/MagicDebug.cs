using KazGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Magic
{
    /// <summary>
    /// 検証用: F9 で練習用ダミー（IDamageable）を前方に出す / F10 で MP 全回復。
    /// 自然回復がないため、テスト中の MP 補充に使う。MagicSettings.DebugKeys = false で無効。
    /// </summary>
    public sealed class MagicDebug : MonoBehaviour
    {
        private void Update()
        {
            if (!MagicSettings.DebugKeys)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.f10Key.wasPressedThisFrame && ManaPool.Instance != null)
            {
                ManaPool.Instance.Refill();
            }

            if (keyboard.f9Key.wasPressedThisFrame)
            {
                SpawnDummy();
            }
        }

        private static void SpawnDummy()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
            {
                forward = Vector3.forward;
            }

            forward.Normalize();
            Vector3 position = cam.transform.position + forward * 8f;

            RaycastHit hit;
            if (Physics.Raycast(position + Vector3.up * 5f, Vector3.down, out hit, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                position = hit.point;
            }
            else
            {
                position.y = cam.transform.position.y - 1.6f;
            }

            TrainingDummy.Spawn(position + Vector3.up * 0.9f);
        }
    }

    /// <summary>練習用の的。ダメージを受けたらログを出して赤く光る。HP 100。</summary>
    public sealed class TrainingDummy : MonoBehaviour, IDamageable
    {
        private float health = 100f;
        private Renderer cachedRenderer;
        private float flashTimer;

        public static TrainingDummy Spawn(Vector3 position)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "TrainingDummy";
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.8f, 1.8f, 0.8f);
            return go.AddComponent<TrainingDummy>();
        }

        private void Awake()
        {
            cachedRenderer = GetComponent<Renderer>();
        }

        public void TakeDamage(DamageInfo info)
        {
            health -= info.Amount;
            Debug.Log("[TrainingDummy] " + info.Type + " " + info.Amount.ToString("0.#") + " ダメージ (残HP " + Mathf.Max(0f, health).ToString("0.#") + ")");

            if (cachedRenderer != null)
            {
                cachedRenderer.material.color = new Color(1f, 0.2f, 0.2f);
                flashTimer = 0.12f;
            }

            if (health <= 0f)
            {
                Debug.Log("[TrainingDummy] 撃破");
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f && cachedRenderer != null)
                {
                    cachedRenderer.material.color = Color.white;
                }
            }
        }
    }
}
