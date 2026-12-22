using System.Collections.Generic;
using KazGame.Weapons;
using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>
    /// 剣を振る動作（WeaponViewmodel.SwingStarted）に合わせて、ONの魔法を全部カメラ正面へ撃つ。
    /// MPはON魔法の合計を消費し、足りなければ魔法だけ不発（剣はそのまま振れる）でHUDが赤く点滅する。
    /// 全部OFFなら魔法なしの通常攻撃になる。
    /// WeaponViewmodel 本体は書き換えず、公開イベントを購読するだけ。
    /// </summary>
    public sealed class SpellCaster : MonoBehaviour
    {
        private WeaponViewmodel viewmodel;
        private float nextFindTime;

        private bool pending;
        private float pendingTimer;
        private List<SpellDefinition> pendingSpells;

        private void Awake()
        {
            WeaponViewmodel.SwingStarted += OnSwingStarted;
        }

        private void Update()
        {

            if (pending)
            {
                pendingTimer -= Time.deltaTime;
                if (pendingTimer <= 0f)
                {
                    pending = false;
                    CastAll(pendingSpells);
                }
            }
        }

        private void OnDestroy()
        {
            WeaponViewmodel.SwingStarted -= OnSwingStarted;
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

            List<SpellDefinition> spells = SpellWheel.EnabledSpells;
            if (spells.Count == 0)
            {
                return; // 全部OFF＝魔法なし
            }

            float totalCost = 0f;
            for (int i = 0; i < spells.Count; i++) totalCost += spells[i].ManaCost;
            if (!mana.TrySpend(totalCost))
            {
                mana.NotifyInsufficient();
                return;
            }

            var inventory = KazGame.Items.PlayerInventory.Instance;
            if (inventory != null) SpellUses.Consume(inventory.EquippedWeapon, spells);

            if (MagicSettings.CastDelay <= 0f)
            {
                CastAll(spells);
            }
            else
            {
                pending = true;
                pendingTimer = MagicSettings.CastDelay;
                pendingSpells = spells;
            }
        }

        private void CastAll(List<SpellDefinition> spells)
        {
            if (spells == null) return;
            for (int i = 0; i < spells.Count; i++)
            {
                Cast(spells[i]);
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

            if (ExtraSpells.TryCast(spell, muzzle, dir, ignoreRoot)) { }
            else if (spell.Kind == SpellKind.Lightning)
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
