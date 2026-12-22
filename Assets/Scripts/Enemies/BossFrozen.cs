using System.Collections;
using KazGame.Dungeon;
using KazGame.Player;
using UnityEngine;

namespace KazGame.Enemies
{
    /// <summary>氷結の守護者の装飾と新技（氷結の衝撃波）。BossGolem の partial。</summary>
    public partial class BossGolem
    {
        const float FrostRadius = 7f, FrostTelegraph = 1.2f, FrostSpeed = 10f, FrostDamageMul = 0.7f, FrostSlowSeconds = 3f, FrostSlowMul = 0.6f;

        void AddFrozenDecor()
        {
            MatEntry ice = GetMat(new Color(0.75f, 0.92f, 1f), new Color(0.15f, 0.3f, 0.45f));
            MatEntry crystal = GetMat(new Color(0.55f, 0.8f, 1f), new Color(0.2f, 0.4f, 0.7f));
            for (int i = -1; i <= 1; i += 2)
            {
                Box(upper, V(i * 1.1f, 1.75f, 0.25f), V(0.1f, 0.45f, 0.1f), ice, false, "Icicle");
                Box(upper, V(i * 1.2f, 1.85f, -0.15f), V(0.08f, 0.32f, 0.08f), ice, false, "Icicle");
                Box(upper, V(i * 0.45f, 2.35f, -0.58f), V(0.18f, 0.6f, 0.18f), crystal, false, "Crystal");
                Box(upper, V(i * 0.25f, 3.25f, -0.05f), V(0.12f, 0.45f, 0.12f), crystal, false, "Crystal");
            }
            Box(upper, V(0f, 3.3f, 0.1f), V(0.14f, 0.6f, 0.14f), crystal, false, "Crystal");
            Box(upper, V(0f, 2.55f, -0.6f), V(0.22f, 0.8f, 0.22f), crystal, false, "Crystal");
        }

        // 氷結の衝撃波: 予兆リング（半径7m）の後、ボスから外へ広がる輪。ジャンプで避けられる。
        IEnumerator FrostRoutine()
        {
            state = State.Attack;
            Transform pl = GetPlayer();
            if (pl == null || !HasLineOfSight(pl)) { attackCd = 0.5f; state = State.Chase; yield break; }
            SnapFace(pl.position);
            Vector3 origin = transform.position; origin.y = groundY;
            BossFx.SpawnRing(origin, FrostRadius, FrostTelegraph, groundY);

            float t = 0f;
            while (t < FrostTelegraph)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / FrostTelegraph);
                SetArms(Mathf.Lerp(0f, -150f, k), Mathf.Lerp(0f, -150f, k));
                lean = Mathf.Lerp(0f, -10f, k);
                yield return null;
            }
            SetArms(-35f, -35f); lean = 30f;

            int n = 28;
            var pieces = new Transform[n];
            for (int i = 0; i < n; i++)
                pieces[i] = BossVariant.Cube(origin, new Vector3(0.9f, 0.45f, 0.9f), BossVariant.EdgeMat, 3f).transform;
            bool hit = false;
            for (float r = 1f; r < FrostRadius; r += FrostSpeed * Time.deltaTime)
            {
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    if (pieces[i] != null) pieces[i].position = origin + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r + Vector3.up * 0.22f;
                }
                Transform p = GetPlayer();
                if (!hit && p != null && !PlayerHealth.IsDead)
                {
                    Vector3 d = p.position - origin; d.y = 0f;
                    CharacterController cc = p.GetComponent<CharacterController>();
                    bool airborne = cc != null && !cc.isGrounded; // 輪の上でジャンプしていれば当たらない
                    if (!airborne && d.magnitude > r - 0.9f && d.magnitude < r + 0.5f && HasLineOfSight(p))
                    {
                        hit = true;
                        PlayerHealth.DamagePlayer(RockDamage * FrostDamageMul);
                        FrozenTheme.ApplySlow(FrostSlowSeconds, FrostSlowMul);
                    }
                }
                yield return null;
            }
            for (int i = 0; i < n; i++) if (pieces[i] != null) Destroy(pieces[i].gameObject);

            yield return new WaitForSeconds(0.4f);
            SetArms(-3f, -3f); lean = 0f;
            attackCd = enraged ? CooldownRage : CooldownNormal;
            state = State.Chase;
        }
    }
}
