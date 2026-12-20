using System;
using System.Collections.Generic;
using UnityEngine;
using KazGame.Weapons;

namespace KazGame.Enemies
{
    // スライム（model.bbmodel埋め込み）。跳ねながら近づいて体当たり攻撃する。
    public class EnemySlime : MonoBehaviour
    {
        public float maxHp = 100f;
        public float moveSpeed = 2.2f;
        public float attackRange = 1.6f;
        public float attackDamage = 10f;
        public float attackCooldown = 1.2f;

        private float hp;
        private Transform player;
        private Transform visual;
        private float hopPhase;
        private float attackTimer;
        private float flashTimer;
        private readonly List<Material> mats = new List<Material>();

        private const string TextureBase64 = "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";

        // from(3) to(3) north/south/east/west/up/down uv(各4)
        private static readonly float[][] Elements =
        {
        new float[] { 6,1,-5,7,11,5, 10,35,11,45,11,35,12,45,24,20,34,30,24,30,34,40,24,41,25,51,25,41,26,51 },
        new float[] { -7,1,-5,-6,11,5, 26,41,27,51,27,41,28,51,12,33,22,43,34,0,44,10,28,41,29,51,29,41,30,51 },
        new float[] { -6,1,-6,6,12,6, 12,0,24,11,12,22,24,33,12,11,24,22,0,24,12,35,0,0,12,12,0,12,12,24 },
        new float[] { -5,12,-5,5,13,5, 42,41,52,42,12,43,22,44,42,42,52,43,32,43,42,44,34,30,44,40,0,35,10,45 },
        new float[] { -5,1,-7,5,11,-6, 24,0,34,10,24,10,34,20,22,33,23,43,23,33,24,43,24,40,34,41,34,40,44,41 },
        new float[] { -5,1,6,5,11,7, 34,10,44,20,34,20,44,30,30,41,31,51,31,41,32,51,32,41,42,42,32,42,42,43 },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void SpawnAll()
        {
            Vector3[] spots = { new Vector3(8f, 0f, 8f), new Vector3(-9f, 0f, 6f), new Vector3(0f, 0f, 14f) };
            foreach (Vector3 spot in spots)
            {
                GameObject go = new GameObject("Slime");
                go.transform.position = spot;
                go.AddComponent<EnemySlime>();
            }
        }

        private void Awake()
        {
            hp = maxHp;
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            BuildMesh();
            TrySubscribeSwing();
        }

        private void BuildMesh()
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(Convert.FromBase64String(TextureBase64));
            tex.filterMode = FilterMode.Point;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.78f));
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mats.Add(mat);

            float s = 1f / 16f;
            foreach (float[] e in Elements)
            {
                Vector3 min = new Vector3(e[0], e[1], e[2]) * s;
                Vector3 max = new Vector3(e[3], e[4], e[5]) * s;
                GameObject part = new GameObject("Part");
                part.transform.SetParent(visual, false);
                MeshFilter mf = part.AddComponent<MeshFilter>();
                mf.mesh = BuildBox(min, max, e);
                part.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(0.9f, 0.9f, 0.9f);
        }

        private Mesh BuildBox(Vector3 min, Vector3 max, float[] e)
        {
            // 面: north(-z) south(+z) east(+x) west(-x) up(+y) down(-y)
            Vector3[][] corners =
            {
                new[] { new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z), new Vector3(max.x, max.y, min.z), new Vector3(min.x, max.y, min.z) },
                new[] { new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z), new Vector3(min.x, max.y, max.z), new Vector3(max.x, max.y, max.z) },
                new[] { new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z), new Vector3(max.x, max.y, max.z), new Vector3(max.x, max.y, min.z) },
                new[] { new Vector3(min.x, min.y, max.z), new Vector3(min.x, min.y, min.z), new Vector3(min.x, max.y, min.z), new Vector3(min.x, max.y, max.z) },
                new[] { new Vector3(min.x, max.y, max.z), new Vector3(max.x, max.y, max.z), new Vector3(max.x, max.y, min.z), new Vector3(min.x, max.y, min.z) },
                new[] { new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z) },
            };
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            for (int f = 0; f < 6; f++)
            {
                int o = 6 + f * 4;
                float u0 = e[o] / 64f, v0 = 1f - e[o + 3] / 64f, u1 = e[o + 2] / 64f, v1 = 1f - e[o + 1] / 64f;
                int start = verts.Count;
                verts.AddRange(corners[f]);
                uvs.Add(new Vector2(u0, v0));
                uvs.Add(new Vector2(u1, v0));
                uvs.Add(new Vector2(u1, v1));
                uvs.Add(new Vector2(u0, v1));
                tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
                tris.Add(start); tris.Add(start + 3); tris.Add(start + 2);
            }
            Mesh mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private bool swingSubscribed;
        private void TrySubscribeSwing()
        {
            if (swingSubscribed) return;
            WeaponViewmodel vm = FindObjectOfType<WeaponViewmodel>();
            if (vm != null)
            {
                vm.SwingStarted += OnPlayerSwing;
                swingSubscribed = true;
            }
        }

        private void Update()
        {
            TrySubscribeSwing();
            if (player == null)
            {
                GameObject p = GameObject.Find("Player");
                if (p != null) player = p.transform;
                if (player == null) return;
            }
            Vector3 to = player.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(to.normalized);
            }
            hopPhase += Time.deltaTime * 5f;
            float hop = Mathf.Abs(Mathf.Sin(hopPhase));
            if (dist > attackRange)
            {
                transform.position += to.normalized * moveSpeed * hop * Time.deltaTime;
            }
            visual.localPosition = new Vector3(0f, hop * 0.35f, 0f);
            float squash = 1f - hop * 0.25f;
            visual.localScale = new Vector3(2f - squash, squash, 2f - squash) * 0.9f;

            attackTimer -= Time.deltaTime;
            if (dist <= attackRange && attackTimer <= 0f)
            {
                attackTimer = attackCooldown;
                Debug.Log("スライムの攻撃！ " + attackDamage + "ダメージ");
            }
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f)
                {
                    foreach (Material mat in mats)
                    {
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.78f));
                    }
                }
            }
        }

        private void OnPlayerSwing()
        {
            if (player == null) return;
            Vector3 to = transform.position - player.position;
            to.y = 0f;
            if (to.magnitude > 3.2f) return;
            Vector3 forward = player.forward;
            forward.y = 0f;
            if (Vector3.Angle(forward, to) > 60f) return;
            TakeDamage(34f);
        }

        private void SpawnHitBurst()
        {
            for (int i = 0; i < 14; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = "SlimeHitParticle";
                Destroy(p.GetComponent<Collider>());
                p.transform.position = transform.position + Vector3.up * 0.5f;
                p.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.05f, 0.12f);
                Material m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                Color c = new Color(0.25f, 0.9f, 0.3f, 0.85f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                p.GetComponent<Renderer>().sharedMaterial = m;
                Rigidbody rb = p.AddComponent<Rigidbody>();
                rb.velocity = new Vector3(UnityEngine.Random.Range(-2f, 2f), UnityEngine.Random.Range(2f, 4.5f), UnityEngine.Random.Range(-2f, 2f));
                Destroy(p, 0.7f);
            }
        }

        public void TakeDamage(float amount)
        {
            hp -= amount;
            flashTimer = 0.15f;
            foreach (Material mat in mats)
            {
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 0.4f, 0.4f, 0.78f));
            }
            Debug.Log("スライムに" + amount + "ダメージ 残りHP " + hp);
            SpawnHitBurst();
            if (hp <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}
