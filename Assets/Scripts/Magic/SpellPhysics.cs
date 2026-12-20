using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>弾・雷の当たり判定の共通処理。プレイヤー自身と trigger は無視する。</summary>
    internal static class SpellPhysics
    {
        /// <summary>
        /// origin から direction へ distance だけ飛ばし、最も近い有効な当たりを返す。
        /// radius が 0 なら Raycast、それ以外は SphereCast。
        /// </summary>
        public static bool Cast(Vector3 origin, Vector3 direction, float distance, float radius, Transform ignoreRoot, out RaycastHit best)
        {
            best = default(RaycastHit);
            if (distance <= 0f)
            {
                return false;
            }

            RaycastHit[] hits;
            if (radius > 0.001f)
            {
                hits = Physics.SphereCastAll(origin, radius, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            else
            {
                hits = Physics.RaycastAll(origin, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }

            bool found = false;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit h = hits[i];
                if (h.collider == null || IsIgnored(h.collider, ignoreRoot))
                {
                    continue;
                }

                if (h.distance < bestDistance)
                {
                    bestDistance = h.distance;
                    best = h;
                    found = true;
                }
            }

            if (found && best.distance <= 0f && best.point == Vector3.zero)
            {
                // 開始時点で既に重なっているコライダー（point が未設定になる）
                best.point = origin;
                best.normal = -direction;
            }

            return found;
        }

        public static bool IsIgnored(Collider collider, Transform ignoreRoot)
        {
            return ignoreRoot != null && collider.transform.IsChildOf(ignoreRoot);
        }

        /// <summary>画面中央（カメラ正面）が指す点。何にも当たらなければ maxDistance 先。</summary>
        public static Vector3 AimPoint(Transform cameraTransform, float maxDistance)
        {
            RaycastHit hit;
            if (Cast(cameraTransform.position, cameraTransform.forward, maxDistance, 0f, cameraTransform.root, out hit))
            {
                return hit.point;
            }

            return cameraTransform.position + cameraTransform.forward * maxDistance;
        }

        /// <summary>発射口が壁の中に入らないよう、カメラ位置から発射口までの間で止める。</summary>
        public static Vector3 ClampMuzzle(Vector3 cameraPosition, Vector3 muzzle, Transform ignoreRoot)
        {
            Vector3 toMuzzle = muzzle - cameraPosition;
            float distance = toMuzzle.magnitude;
            if (distance < 0.001f)
            {
                return muzzle;
            }

            Vector3 dir = toMuzzle / distance;
            RaycastHit hit;
            if (Cast(cameraPosition, dir, distance, 0.05f, ignoreRoot, out hit))
            {
                return cameraPosition + dir * Mathf.Max(0.05f, hit.distance - 0.05f);
            }

            return muzzle;
        }
    }
}
