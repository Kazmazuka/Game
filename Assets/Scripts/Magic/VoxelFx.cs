using System.Collections.Generic;
using UnityEngine;

namespace KazGame.Magic
{
    public enum FxBlend
    {
        Opaque,
        Additive,
        Alpha
    }

    /// <summary>
    /// ボクセル（立方体）調のエフェクト基盤。共有メッシュ・色ごとの共有マテリアル・
    /// 立方体パーティクル（プール）・一瞬だけ光る Light を提供する。
    /// </summary>
    public sealed class VoxelFx : MonoBehaviour
    {
        private const string ShaderResourcePath = "Shaders/KazMagicUnlit";
        private const int MaxParticles = 300;
        private const float Drag = 1.5f;

        private sealed class Particle
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Life;
            public float MaxLife;
            public float Size;
            public float Gravity;
            public bool Swell;
        }

        private static VoxelFx instance;
        private static Mesh cubeMesh;
        private static Shader shader;
        private static readonly Dictionary<int, Material> Materials = new Dictionary<int, Material>();

        private readonly List<Particle> active = new List<Particle>();
        private readonly Stack<Particle> pool = new Stack<Particle>();
        private Transform particleRoot;

        internal static void ResetStatics()
        {
            instance = null;
            cubeMesh = null;
            shader = null;
            Materials.Clear();
        }

        private static VoxelFx Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("VoxelFx");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<VoxelFx>();
                }

                return instance;
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this);
                return;
            }

            instance = this;
            particleRoot = new GameObject("Particles").transform;
            particleRoot.SetParent(transform, false);
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        // ------------------------------------------------------------------
        // 共有アセット
        // ------------------------------------------------------------------

        public static Mesh CubeMesh
        {
            get
            {
                if (cubeMesh == null)
                {
                    GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                    Destroy(temp);
                }

                return cubeMesh;
            }
        }

        private static Shader GetShader()
        {
            if (shader != null)
            {
                return shader;
            }

            Shader found = Resources.Load<Shader>(ShaderResourcePath);
            if (found == null || !found.isSupported)
            {
                found = Shader.Find("Sprites/Default");
            }

            shader = found;
            return shader;
        }

        /// <summary>色とブレンド方式ごとに共有されるマテリアル。</summary>
        public static Material GetMaterial(Color color, FxBlend blend)
        {
            Color32 c = color;
            int key = c.r | (c.g << 8) | (c.b << 16) | ((int)blend << 24);

            Material material;
            if (Materials.TryGetValue(key, out material) && material != null)
            {
                return material;
            }

            Shader s = GetShader();
            if (s == null)
            {
                return null;
            }

            material = new Material(s);
            material.name = "KazMagic_" + blend;
            material.hideFlags = HideFlags.DontSave;
            material.color = new Color(color.r, color.g, color.b, 1f);

            float src = 1f;
            float dst = 0f;
            float zWrite = 1f;
            int queue = 2000;
            if (blend == FxBlend.Additive)
            {
                src = 1f;
                dst = 1f;
                zWrite = 0f;
                queue = 3000;
            }
            else if (blend == FxBlend.Alpha)
            {
                src = 5f;
                dst = 10f;
                zWrite = 0f;
                queue = 3000;
            }

            if (material.HasProperty("_SrcBlend"))
            {
                material.SetFloat("_SrcBlend", src);
            }

            if (material.HasProperty("_DstBlend"))
            {
                material.SetFloat("_DstBlend", dst);
            }

            if (material.HasProperty("_ZWrite"))
            {
                material.SetFloat("_ZWrite", zWrite);
            }

            material.renderQueue = queue;
            Materials[key] = material;
            return material;
        }

        public static GameObject MakeCube(Transform parent, Vector3 localPosition, Vector3 localScale, Color color, FxBlend blend)
        {
            GameObject go = new GameObject("Voxel");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;

            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = CubeMesh;

            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GetMaterial(color, blend);
            ConfigureRenderer(renderer);
            return go;
        }

        private static void ConfigureRenderer(MeshRenderer renderer)
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        // ------------------------------------------------------------------
        // ライト
        // ------------------------------------------------------------------

        public static Light AddLight(Transform parent, Color color, float intensity, float range)
        {
            GameObject go = new GameObject("FxLight");
            go.transform.SetParent(parent, false);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>一瞬光って消える点光源。</summary>
        public static void Flash(Vector3 position, Color color, float intensity, float range, float duration)
        {
            Light light = AddLight(null, color, intensity, range);
            light.transform.position = position;
            FadeLight fade = light.gameObject.AddComponent<FadeLight>();
            fade.Init(light, intensity, duration);
        }

        // ------------------------------------------------------------------
        // パーティクル
        // ------------------------------------------------------------------

        /// <summary>立方体の破片をまとめて飛ばす。bias 方向（着弾面の法線など）に偏らせる。</summary>
        public static void Burst(Vector3 position, Color[] palette, int count, float speed, float size, float life,
            float gravity, FxBlend blend, Vector3 bias)
        {
            Instance.SpawnBurst(position, palette, count, speed, size, life, gravity, blend, bias);
        }

        /// <summary>一瞬ふくらんで縮む発光キューブ（爆発の閃光など）。</summary>
        public static void Pulse(Vector3 position, Color color, float size, float life)
        {
            Instance.SpawnPulse(position, color, size, life);
        }

        private Particle Rent()
        {
            if (pool.Count > 0)
            {
                return pool.Pop();
            }

            Particle p = new Particle();
            GameObject go = MakeCube(particleRoot, Vector3.zero, Vector3.one, Color.white, FxBlend.Opaque);
            go.name = "Particle";
            p.Transform = go.transform;
            p.Renderer = go.GetComponent<MeshRenderer>();
            return p;
        }

        private void SpawnBurst(Vector3 position, Color[] palette, int count, float speed, float size, float life,
            float gravity, FxBlend blend, Vector3 bias)
        {
            if (palette == null || palette.Length == 0)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                if (active.Count >= MaxParticles)
                {
                    return;
                }

                Particle p = Rent();
                Color color = palette[Random.Range(0, palette.Length)];
                p.Renderer.sharedMaterial = GetMaterial(color, blend);

                Vector3 dir = Random.onUnitSphere + bias * 0.8f;
                if (dir.sqrMagnitude < 0.0001f)
                {
                    dir = Vector3.up;
                }

                dir.Normalize();
                p.Velocity = dir * speed * Random.Range(0.35f, 1f);
                p.Spin = Random.insideUnitSphere * 540f;
                p.Size = size * Random.Range(0.7f, 1.2f);
                p.MaxLife = life * Random.Range(0.75f, 1.15f);
                p.Life = p.MaxLife;
                p.Gravity = gravity;
                p.Swell = false;
                Activate(p, position);
            }
        }

        private void SpawnPulse(Vector3 position, Color color, float size, float life)
        {
            if (active.Count >= MaxParticles)
            {
                return;
            }

            Particle p = Rent();
            p.Renderer.sharedMaterial = GetMaterial(color, FxBlend.Additive);
            p.Velocity = Vector3.zero;
            p.Spin = Random.insideUnitSphere * 180f;
            p.Size = size;
            p.MaxLife = Mathf.Max(0.02f, life);
            p.Life = p.MaxLife;
            p.Gravity = 0f;
            p.Swell = true;
            Activate(p, position);
        }

        private void Activate(Particle p, Vector3 position)
        {
            p.Transform.position = position;
            p.Transform.rotation = Random.rotation;
            p.Transform.localScale = Vector3.one * p.Size;
            p.Transform.gameObject.SetActive(true);
            active.Add(p);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Particle p = active[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    p.Transform.gameObject.SetActive(false);
                    pool.Push(p);
                    active.RemoveAt(i);
                    continue;
                }

                float u = 1f - p.Life / p.MaxLife;
                p.Velocity.y -= p.Gravity * dt;
                p.Velocity *= Mathf.Max(0f, 1f - Drag * dt);
                p.Transform.position += p.Velocity * dt;
                p.Transform.Rotate(p.Spin * dt, Space.Self);

                float scale = p.Swell ? Mathf.Sin(u * Mathf.PI) : (1f - u);
                p.Transform.localScale = Vector3.one * (p.Size * Mathf.Max(0f, scale));
            }
        }
    }

    /// <summary>点光源を時間で暗くして消す。</summary>
    public sealed class FadeLight : MonoBehaviour
    {
        private Light target;
        private float startIntensity;
        private float duration;
        private float age;

        public void Init(Light light, float intensity, float lifeSeconds)
        {
            target = light;
            startIntensity = intensity;
            duration = Mathf.Max(0.02f, lifeSeconds);
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = age / duration;
            if (t >= 1f || target == null)
            {
                Destroy(gameObject);
                return;
            }

            target.intensity = startIntensity * (1f - t) * (1f - t);
        }
    }
}
