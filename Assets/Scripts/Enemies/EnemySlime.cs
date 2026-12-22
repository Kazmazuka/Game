using System;
using System.Collections.Generic;
using UnityEngine;
using KazGame.Weapons;

namespace KazGame.Enemies
{
    // スライム（model.bbmodel埋め込み）。跳ねながら近づいて体当たり攻撃する。
    public class EnemySlime : MonoBehaviour, KazGame.Core.IDamageable
    {
        public float maxHp = 100f;
        public float moveSpeed = 2.2f;
        public float attackRange = 1.6f;
        public float attackDamage = 10f;
        public float attackCooldown = 1.2f;

        private float hp;
        private bool dead;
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
            hp = maxHp * KazGame.Difficulty.DifficultySettings.HpMultiplier;
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            GameObject model = Resources.Load<GameObject>("Models/slime");
            if (model != null)
            {
                GameObject instance = Instantiate(model, visual);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(Convert.FromBase64String(TextureBase64));
                tex.filterMode = FilterMode.Point;
                foreach (Renderer rend in instance.GetComponentsInChildren<Renderer>())
                {
                    Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.78f));
                    if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                    if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.renderQueue = 3000;
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    rend.sharedMaterial = mat;
                    mats.Add(mat);
                }
                BoxCollider col = gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.45f, 0f);
                col.size = new Vector3(0.9f, 0.9f, 0.9f);
            }
            else
            {
                BuildMesh();
            }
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
            WeaponViewmodel.SwingStarted += OnPlayerSwing;
            swingSubscribed = true;
        }

        private void OnDestroy()
        {
            WeaponViewmodel.SwingStarted -= OnPlayerSwing;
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
                MoveWithWallCollision(to.normalized * moveSpeed * hop * Time.deltaTime);
            }
            visual.localPosition = new Vector3(0f, hop * 0.35f, 0f);
            float squash = 1f - hop * 0.25f;
            visual.localScale = new Vector3(2f - squash, squash, 2f - squash) * 0.9f;

            attackTimer -= Time.deltaTime;
            if (dist <= attackRange && attackTimer <= 0f)
            {
                attackTimer = attackCooldown;
                float scaledDamage = attackDamage * KazGame.Difficulty.DifficultySettings.DamageMultiplier;
                Debug.Log("スライムの攻撃！ " + scaledDamage + "ダメージ");
                global::KazGame.Player.PlayerHealth.DamagePlayer(scaledDamage);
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


        // 壁を貫通しない移動: 球キャストで先読みし、ぶつかったら壁沿いに滑る
        private void MoveWithWallCollision(Vector3 delta)
        {
            if (delta.sqrMagnitude < 0.0000001f) return;
            Vector3 origin = transform.position + Vector3.up * 0.45f;
            const float radius = 0.4f;
            RaycastHit hit;
            if (Physics.SphereCast(origin, radius, delta.normalized, out hit, delta.magnitude + 0.02f,
                    ~0, QueryTriggerInteraction.Ignore) && !IsPassThrough(hit.collider))
            {
                // 壁の手前まで進む
                float allowed = Mathf.Max(0f, hit.distance - 0.02f);
                transform.position += delta.normalized * allowed;
                // 残りを壁面に沿って滑らせる（水平成分のみ）
                Vector3 rest = delta - delta.normalized * allowed;
                Vector3 normal = hit.normal; normal.y = 0f;
                if (normal.sqrMagnitude > 0.001f)
                {
                    normal.Normalize();
                    Vector3 slide = rest - normal * Vector3.Dot(rest, normal);
                    slide.y = 0f;
                    if (slide.sqrMagnitude > 0.0000001f)
                    {
                        Vector3 o2 = transform.position + Vector3.up * 0.45f;
                        RaycastHit hit2;
                        if (Physics.SphereCast(o2, radius, slide.normalized, out hit2, slide.magnitude + 0.02f,
                                ~0, QueryTriggerInteraction.Ignore) && !IsPassThrough(hit2.collider))
                        {
                            transform.position += slide.normalized * Mathf.Max(0f, hit2.distance - 0.02f);
                        }
                        else
                        {
                            transform.position += slide;
                        }
                    }
                }
            }
            else
            {
                transform.position += delta;
            }
            DepenetrateWalls(radius);
        }

        private bool IsPassThrough(Collider col)
        {
            if (col == null) return true;
            if (col.transform.IsChildOf(transform)) return true; // 自分
            if (player != null && col.transform.IsChildOf(player)) return true; // プレイヤーには寄れる
            if (col.GetComponentInParent<EnemySlime>() != null) return true; // 他スライム
            return false;
        }

        // 万一壁にめり込んだら水平方向へ押し出す
        private void DepenetrateWalls(float radius)
        {
            Vector3 center = transform.position + Vector3.up * 0.45f;
            Collider[] cols = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider col in cols)
            {
                if (IsPassThrough(col)) continue;
                Vector3 dir; float depth;
                if (Physics.ComputePenetration(GetComponent<Collider>(), transform.position, transform.rotation,
                        col, col.transform.position, col.transform.rotation, out dir, out depth))
                {
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.001f)
                        transform.position += dir.normalized * (depth + 0.01f);
                }
            }
        }

        private void OnPlayerSwing()
        {
            if (this == null) return;
            if (player == null) return;
            Vector3 to = transform.position - player.position;
            to.y = 0f;
            if (to.magnitude > KazGame.Magic.WeaponSpellResolver.SwingReach) return;
            Vector3 forward = Camera.main != null ? Camera.main.transform.forward : player.forward;
            forward.y = 0f;
            if (Vector3.Angle(forward, to) > KazGame.Magic.WeaponSpellResolver.SwingHalfAngle) return;
            Vector3 hitPoint = transform.position + Vector3.up * 0.5f;
            TakeDamage(new KazGame.Core.DamageInfo(
                KazGame.Magic.WeaponSpellResolver.SwingMeleeDamage,
                KazGame.Core.DamageType.Physical, hitPoint, to.normalized,
                player != null ? player.gameObject : null)); KazGame.Items.LootPouch.Wear();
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
                rb.linearVelocity = new Vector3(UnityEngine.Random.Range(-2f, 2f), UnityEngine.Random.Range(2f, 4.5f), UnityEngine.Random.Range(-2f, 2f));
                Destroy(p, 0.7f);
            }
        }

        public void RescaleHp(float ratio) { hp *= ratio; }

        public void TakeDamage(KazGame.Core.DamageInfo info)
        {
            if (dead || info.Amount <= 0f) return;
            Vector3 point = info.Point == Vector3.zero
                ? transform.position + Vector3.up * 0.5f : info.Point;
            KazGame.Magic.CombatFx.ShowHit(point, info.Amount, info.Type, info.Direction);
            TakeDamage(info.Amount);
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
            if (hp <= 0f && !dead)
            {
                dead = true;
                KazGame.Items.DropSystem.SpawnDrop(transform.position);
                KazGame.Quests.QuestBoard.EnemyKilled(this);
                if (KazGame.Magic.ManaPool.Instance != null)
                    KazGame.Magic.ManaPool.Instance.Restore(8f); // 撃破でMP小回復
                Destroy(gameObject);
            }
        }
    }
}
