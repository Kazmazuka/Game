using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Floors
{
    /// <summary>キューブだけで組むボクセル門。コライダー無し（攻撃や拾う操作を邪魔しない）。</summary>
    public class FloorPortal : MonoBehaviour
    {
        const float ArmDelay = 1.5f;
        const float Offset = 3f;

        public bool IsArmed => Time.time - _born >= ArmDelay;
        public bool SawPlayerOutside { get; set; }

        float _born;
        Light _light;
        readonly List<Transform> _shards = new List<Transform>();
        readonly List<Material> _materials = new List<Material>();

        public static FloorPortal Create(Vector3 center, Vector3 bossPos, Transform player, bool escape)
        {
            float floorY = FindFloorY(center);
            Vector3 pos = PickPosition(center, floorY, bossPos, player);

            var go = new GameObject(escape ? "EscapePortal" : "StairsPortal");
            go.transform.position = pos;
            Vector3 look = center - pos;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(look);

            var portal = go.AddComponent<FloorPortal>();
            portal.Build(escape);
            return portal;
        }

        static float FindFloorY(Vector3 center)
        {
            float y = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(center + Vector3.up * 2f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                y = Mathf.Min(y, hit.point.y);
            return y == float.MaxValue ? center.y : y;
        }

        // 8方向から、壁に埋まらず、ボス（ドロップ）とプレイヤーから遠い場所を選ぶ
        static Vector3 PickPosition(Vector3 center, float floorY, Vector3 boss, Transform player)
        {
            Vector3 origin = new Vector3(center.x, floorY + 1.2f, center.z);
            foreach (float radius in new[] { Offset, 2f })
            {
                Vector3 best = Vector3.zero;
                float bestScore = -1f;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                    Vector3 p = origin + dir * radius;
                    if (Physics.Raycast(origin, dir, radius + 1f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.CheckBox(p + Vector3.up * 0.3f, new Vector3(1.1f, 1f, 1.1f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;

                    float score = Flat(p, boss);
                    if (player != null) score = Mathf.Min(score, Flat(p, player.position));
                    if (score > bestScore) { bestScore = score; best = p; }
                }
                if (bestScore >= 0f) return new Vector3(best.x, floorY, best.z);
            }
            return new Vector3(center.x, floorY, center.z);
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        void Build(bool escape)
        {
            _born = Time.time;
            Color main = escape ? new Color(1f, 0.72f, 0.15f) : new Color(0.15f, 0.5f, 1f);
            Color dark = main * 0.3f;
            dark.a = 1f;

            Material frame = null, glow = null, core = null;
            const float s = 0.3f;
            for (int y = 0; y < 8; y++)
            {
                foreach (float x in new[] { -0.9f, 0.9f })
                {
                    var pos = new Vector3(x, s * 0.5f + y * s, 0f);
                    if (y % 3 == 1) Cube(pos, Vector3.one * s, main, 1.5f, ref glow);
                    else Cube(pos, Vector3.one * s, dark, 0f, ref frame);
                }
            }
            for (int x = -3; x <= 3; x++)
                Cube(new Vector3(x * s, 8.5f * s, 0f), Vector3.one * s, dark, 0f, ref frame);
            Cube(new Vector3(0f, 9.5f * s, 0f), Vector3.one * s, main, 1.5f, ref glow);

            // 市松状の渦
            for (int x = 0; x < 5; x++)
                for (int y = 0; y < 8; y++)
                    if ((x + y) % 2 == 0)
                        Cube(new Vector3((x - 2) * s, s * 0.5f + y * s, 0f), new Vector3(s, s, 0.05f), main, 2.5f, ref core);

            for (int i = 0; i < 6; i++)
                _shards.Add(Cube(Vector3.zero, Vector3.one * 0.14f, main, 2f, ref glow));

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.4f, 0.4f);
            _light = lightGo.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = main;
            _light.range = 7f;
        }

        Transform Cube(Vector3 pos, Vector3 scale, Color color, float emission, ref Material shared)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = go.GetComponent<Collider>();
            col.enabled = false;
            Destroy(col);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;

            var renderer = go.GetComponent<Renderer>();
            if (shared == null)
            {
                shared = new Material(renderer.sharedMaterial); // URP の既定マテリアルを複製
                shared.SetColor("_BaseColor", color);
                if (emission > 0f)
                {
                    shared.EnableKeyword("_EMISSION");
                    shared.SetColor("_EmissionColor", color * emission);
                }
                _materials.Add(shared);
            }
            renderer.sharedMaterial = shared;
            return go.transform;
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < _shards.Count; i++)
            {
                float a = t * 1.6f + i * Mathf.PI * 2f / _shards.Count;
                _shards[i].localPosition = new Vector3(Mathf.Cos(a) * 1.35f, 1.3f + Mathf.Sin(t * 2f + i) * 0.5f, Mathf.Sin(a) * 0.6f);
                _shards[i].localRotation = Quaternion.Euler(t * 90f, t * 120f + i * 40f, 0f);
            }
            if (_light != null)
                _light.intensity = IsArmed ? 3f + Mathf.Sin(t * 4f) * 0.8f : 1f;
        }

        void OnDestroy()
        {
            foreach (var m in _materials) Destroy(m);
        }
    }
}
