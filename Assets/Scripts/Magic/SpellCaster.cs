using KazGame.Weapons;
using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>
    /// 剣を振る動作（WeaponViewmodel.SwingStarted）に合わせて、選択中の魔法をカメラ正面へ撃つ。
    /// MPが足りなければ魔法だけ不発（剣はそのまま振れる）でHUDが赤く点滅する。
    /// WeaponViewmodel 本体は書き換えず、公開イベントを購読するだけ。
    /// </summary>
    public sealed class SpellCaster : MonoBehaviour
    {
        private WeaponViewmodel viewmodel;
        private float nextFindTime;

        private bool pending;
        private float pendingTimer;
        private SpellDefinition pendingSpell;

        private void Update()
        {
            if (viewmodel == null && Time.unscaledTime >= nextFindTime)
            {
                nextFindTime = Time.unscaledTime + 0.5f;
                viewmodel = FindFirstObjectByType<WeaponViewmodel>();
                if (viewmodel != null)
                {
                    WeaponViewmodel.SwingStarted += OnSwingStarted;
                }
            }

            if (pending)
            {
                pendingTimer -= Time.deltaTime;
                if (pendingTimer <= 0f)
                {
                    pending = false;
                    Cast(pendingSpell);
                }
            }
        }

        private void OnDestroy()
        {
            if (viewmodel != null)
            {
                WeaponViewmodel.SwingStarted -= OnSwingStarted;
            }
        }

        private void OnSwingStarted()
        {
            // ホイール操作中（右クリック長押しとの併用など）は魔法を撃たない
            if (SpellWheel.IsHolding)
            {
                return;
            }

            ManaPool mana = ManaPool.Instance;
            if (mana == null)
            {
                return;
            }

            SpellDefinition spell = SpellWheel.SelectedSpell;
            if (!mana.TrySpend(spell.ManaCost))
            {
                mana.NotifyInsufficient();
                return;
            }

            if (MagicSettings.CastDelay <= 0f)
            {
                Cast(spell);
            }
            else
            {
                pending = true;
                pendingTimer = MagicSettings.CastDelay;
                pendingSpell = spell;
            }
        }

        private void Cast(SpellDefinition spell)
        {
            Camera cam = Camera.main;
            if (cam == null || spell == null)
            {
                return;
            }

            Transform camTransform = cam.transform;
            Transform ignoreRoot = camTransform.root;

            Vector3 muzzle = camTransform.TransformPoint(MagicSettings.MuzzleOffset);
            muzzle = SpellPhysics.ClampMuzzle(camTransform.position, muzzle, ignoreRoot);

            Vector3 aimPoint = SpellPhysics.AimPoint(camTransform, MagicSettings.AimMaxDistance);
            Vector3 dir = aimPoint - muzzle;
            if (dir.sqrMagnitude < 0.25f || Vector3.Dot(dir.normalized, camTransform.forward) < 0.5f)
            {
                dir = camTransform.forward;
            }

            dir.Normalize();

            if (spell.Kind == SpellKind.Lightning)
            {
                LightningBolt.Cast(spell, camTransform, muzzle, ignoreRoot);
            }
            else
            {
                SpellProjectile.Spawn(spell, muzzle, dir, ignoreRoot);
            }
        }
    }
}
