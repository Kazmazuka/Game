using System;
using System.Collections.Generic;
using KazGame.Core;
using KazGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Items
{
    /// <summary>
    /// 照準（カメラ前方の太いレイ、既定3m）でドロップ品を狙い、右クリック（タップ）で拾う。
    /// 近くのドロップ品には常時ラベル（名前＋★）を出し、狙っているものは強調して拾うプロンプトを出す。
    /// 左クリックは攻撃固定。右長押し/ドラッグはスペルホイール（InteractClickが振り分け）。
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public class DropInteractor : MonoBehaviour
    {
        private const float ToastSeconds = 2.5f;

        /// <summary>いま照準が合っているドロップ品（無ければ null）。</summary>
        public static DroppedItem Target { get; private set; }

        private struct Toast
        {
            public string Text;
            public Color Color;
            public int Rarity;
            public float Until;
        }

        private readonly List<Toast> toasts = new List<Toast>();

        public static void ResetStatics()
        {
            Target = null;
        }

        private void Update()
        {
            Target = null;

            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime > toasts[i].Until)
                {
                    toasts.RemoveAt(i);
                }
            }

            if (InventoryUI.IsOpen || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Target = FindTarget(cam);

            if (Target != null && !InteractClick.ConsumedThisFrame
                && InteractClick.TapThisFrame)
            {
                InteractClick.Consume();
                TryPickup(Target);
            }
        }

        private static DroppedItem FindTarget(Camera cam)
        {
            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            RaycastHit[] hits = Physics.SphereCastAll(
                ray, ItemSettings.AimRadius, ItemSettings.PickupDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            bool occluded = false;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col.GetComponentInParent<CharacterController>() != null)
                {
                    continue; // 自分自身
                }

                DroppedItem drop = col.GetComponent<DroppedItem>();
                if (drop != null)
                {
                    if (!occluded) return drop;
                    // 壁際埋没救済: 2m以内なら壁越しでも拾える
                    if (Vector3.Distance(cam.transform.position, drop.transform.position) <= 2f)
                    {
                        return drop;
                    }
                    return null;
                }

                if (!col.isTrigger)
                {
                    occluded = true; // 壁・敵など（走査は続け、近距離ドロップ救済を判定）
                }
            }
            return null;
        }

        /// <summary>デバッグ用: 照準中のドロップ品を右タップと同じく拾う。</summary>
        public bool DebugPickup()
        {
            if (Target == null) return false;
            DroppedItem drop = Target;
            TryPickup(drop);
            return Target == null;
        }

        private void TryPickup(DroppedItem drop)
        {
            PlayerInventory inventory = PlayerInventory.Instance;
            if (inventory == null || drop == null || drop.Item == null)
            {
                return;
            }

            ItemData item = drop.Item;
            if (inventory.Add(item))
            {
                AddToast(ItemSettings.T("拾った: ", "Picked up: ") + item.DisplayName, ItemData.RarityColor(item.Rarity), item.Rarity);
                Destroy(drop.gameObject);
                Target = null;
            }
            else
            {
                AddToast(ItemSettings.T("所持品がいっぱいです", "Inventory full"), new Color(1f, 0.5f, 0.45f), 0);
            }
        }

        private void AddToast(string text, Color color, int rarity)
        {
            Toast toast = new Toast();
            toast.Text = text;
            toast.Color = color;
            toast.Rarity = rarity;
            toast.Until = Time.unscaledTime + ToastSeconds;
            toasts.Add(toast);
            if (toasts.Count > 3)
            {
                toasts.RemoveAt(0);
            }
        }

        // ------------------------------------------------------------------
        // 描画
        // ------------------------------------------------------------------

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || InventoryUI.IsOpen)
            {
                return;
            }

            GUI.depth = -500;
            DrawLabels();
            DrawToasts();
        }

        private void DrawLabels()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 eye = cam.transform.position;
            float range = ItemSettings.LabelRange;

            // 遠いものから描いて、近いもの・狙っているものを手前にする
            List<DroppedItem> list = new List<DroppedItem>(DroppedItem.All);
            list.Sort((a, b) =>
                (b.transform.position - eye).sqrMagnitude.CompareTo((a.transform.position - eye).sqrMagnitude));

            for (int i = 0; i < list.Count; i++)
            {
                DroppedItem drop = list[i];
                if (drop == null || drop.Item == null || drop == Target)
                {
                    continue;
                }

                float dist = Vector3.Distance(eye, drop.transform.position);
                if (dist > range)
                {
                    continue;
                }

                Vector3 sp = cam.WorldToScreenPoint(drop.LabelWorldPosition);
                if (sp.z <= 0f)
                {
                    continue;
                }

                float alpha = Mathf.Clamp01((range - dist) / 2.5f);
                DrawLabel(drop.Item, sp.x, Screen.height - sp.y, false, alpha);
            }

            if (Target != null && Target.Item != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(Target.LabelWorldPosition);
                if (sp.z > 0f)
                {
                    DrawLabel(Target.Item, sp.x, Screen.height - sp.y, true, 1f);
                }
            }
        }

        // (x, bottomY) を下端中央として、名前・★（・拾うプロンプト）の箱を描く
        private static void DrawLabel(ItemData item, float x, float bottomY, bool aimed, float alpha)
        {
            int baseSize = ItemGui.FontSize;
            int fs = aimed ? baseSize : Mathf.Max(11, Mathf.RoundToInt(baseSize * 0.8f));
            int scale = ItemGui.StarScale(fs);
            float pad = fs * 0.4f;
            float lineH = fs * 1.3f;
            float starSize = ItemGui.StarSize(scale);

            string name = item.DisplayName;
            string prompt = ItemSettings.T("[右クリック] 拾う", "[Right-click] Pick up");

            float nameW = ItemGui.Measure(name, fs).x;
            float starsW = ItemGui.StarsWidth(scale, item.Rarity);
            float promptW = aimed ? ItemGui.Measure(prompt, fs).x : 0f;
            float w = Mathf.Max(nameW, Mathf.Max(starsW, promptW)) + pad * 2f;
            float h = pad * 2f + lineH + starSize + pad * 0.5f + (aimed ? lineH : 0f);

            Rect box = new Rect(x - w * 0.5f, bottomY - h, w, h);
            box.x = Mathf.Clamp(box.x, 4f, Mathf.Max(4f, Screen.width - w - 4f));
            box.y = Mathf.Clamp(box.y, 4f, Mathf.Max(4f, Screen.height - h - 4f));

            Color rarityColor = ItemData.RarityColor(item.Rarity);
            ItemGui.Fill(box, new Color(0.04f, 0.04f, 0.07f, (aimed ? 0.82f : 0.6f) * alpha));
            Color frame = rarityColor;
            frame.a = (aimed ? 1f : 0.7f) * alpha;
            ItemGui.Frame(box, aimed ? Mathf.Max(2f, scale) : Mathf.Max(1f, scale * 0.5f), frame);

            Color nameColor = rarityColor;
            nameColor.a = alpha;
            ItemGui.Text(new Rect(box.x, box.y + pad, box.width, lineH), name, fs, nameColor, TextAnchor.UpperCenter);

            float starsY = box.y + pad + lineH;
            ItemGui.Stars(box.x + (box.width - starsW) * 0.5f, starsY, scale, item.Rarity, false, alpha);

            if (aimed)
            {
                ItemGui.Text(
                    new Rect(box.x, starsY + starSize + pad * 0.5f, box.width, lineH),
                    prompt, fs, new Color(1f, 0.95f, 0.55f, 1f), TextAnchor.UpperCenter);
            }
        }

        private void DrawToasts()
        {
            if (toasts.Count == 0)
            {
                return;
            }

            int fs = ItemGui.FontSize;
            int scale = ItemGui.StarScale(fs);
            float lineH = fs * 1.6f;
            float y = Screen.height * 0.72f;

            for (int i = 0; i < toasts.Count; i++)
            {
                Toast t = toasts[i];
                float remain = t.Until - Time.unscaledTime;
                float alpha = Mathf.Clamp01(remain / 0.5f);

                float textW = ItemGui.Measure(t.Text, fs).x;
                float starsW = t.Rarity > 0 ? ItemGui.StarsWidth(scale, t.Rarity) + fs * 0.5f : 0f;
                float w = textW + starsW + fs;
                Rect box = new Rect((Screen.width - w) * 0.5f, y + i * lineH, w, lineH);
                ItemGui.Fill(box, new Color(0.04f, 0.04f, 0.07f, 0.65f * alpha));

                Color c = t.Color;
                c.a = alpha;
                ItemGui.Text(new Rect(box.x + fs * 0.5f, box.y + (lineH - fs * 1.3f) * 0.5f, textW + 4f, fs * 1.3f), t.Text, fs, c, TextAnchor.UpperLeft);
                if (t.Rarity > 0)
                {
                    ItemGui.Stars(box.x + fs * 0.5f + textW + fs * 0.5f, box.y + (lineH - ItemGui.StarSize(scale)) * 0.5f, scale, t.Rarity, false, alpha);
                }
            }
        }
    }
}
