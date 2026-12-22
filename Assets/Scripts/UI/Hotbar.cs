using UnityEngine;
using UnityEngine.InputSystem;
using KazGame.Items;
using KazGame.Magic;

namespace KazGame.UI
{
    /// <summary>
    /// ホットバー。本人作枠（112x112）: 大枠金=装備中武器、小枠上左=予備武器、小枠右=ポーション。
    /// 予備武器は所持武器のうち装備中でない最初のもの。Tabキー（メイン）/ マウスホイール / Fキーで装備と入れ替える。左下配置。
    /// ポーションは合計数＋1/2/3内訳を表示（使用は従来どおり1/2/3キー、LootPouch担当）。
    /// </summary>
    public class Hotbar : MonoBehaviour
    {
        // 枠画像内の各スロット矩形（112x112座標、実測）
        private static readonly Rect SpareSlot = new Rect(13f, 9f, 29f, 36f);
        private static readonly Rect EquippedSlot = new Rect(13f, 45f, 59f, 62f);
        private static readonly Rect PotionSlot = new Rect(75f, 74f, 32f, 33f);

        private static readonly string[] Bottle =
        {
            "....XX....",
            "....XX....",
            "...XXXX...",
            "..XXXXXX..",
            ".XXXXXXXX.",
            ".XXXXXXXX.",
            ".XXXXXXXX.",
            "..XXXXXX..",
            "...XXXX...",
        };

        private Texture2D frame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindAnyObjectByType<Hotbar>() != null)
            {
                return;
            }
            GameObject go = new GameObject("[Hotbar]");
            DontDestroyOnLoad(go);
            go.AddComponent<Hotbar>();
        }

        private void Awake()
        {
            frame = HotbarFrameData.Create();
        }

        private static ItemData SpareWeapon(PlayerInventory inv)
        {
            if (inv == null) return null;
            for (int i = 0; i < inv.Items.Count; i++)
            {
                ItemData item = inv.Items[i];
                if (item.Kind == ItemKind.Weapon && !item.MaterialOnly && item != inv.EquippedWeapon)
                {
                    return item;
                }
            }
            return null;
        }

        private void Update()
        {
            if (Cursor.lockState != CursorLockMode.Locked || InventoryUI.IsOpen || SpellWheel.IsOpen)
            {
                return;
            }
            bool swap = false;
            Mouse mouse = Mouse.current;
            if (mouse != null && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f)
            {
                swap = true;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.tabKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame))
            {
                swap = true;
            }
            if (!swap) return;

            PlayerInventory inv = PlayerInventory.Instance;
            ItemData spare = SpareWeapon(inv);
            if (spare != null)
            {
                inv.Equip(spare);
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || frame == null)
            {
                return;
            }
            PlayerInventory inv = PlayerInventory.Instance;
            if (inv == null)
            {
                return;
            }

            float scale = Mathf.Max(1.5f, Screen.height / 720f * 1.5f); // 従来の1.5倍
            float size = 112f * scale;
            float ox = 8f * scale; // 左下
            float oy = Screen.height - size - 14f * scale; // 下の内訳テキスト分を空ける

            PixelGui.Tex(new Rect(ox, oy, size, size), frame, Color.white);

            DrawWeapon(inv.EquippedWeapon, ox, oy, EquippedSlot, scale, 3);
            DrawWeapon(SpareWeapon(inv), ox, oy, SpareSlot, scale, 1);

            // ポーション: 瓶＋合計数、内訳は枠の下に小さく
            Rect p = SlotRect(ox, oy, PotionSlot, scale);
            int total = LootPouch.Potions[0] + LootPouch.Potions[1] + LootPouch.Potions[2];
            Color bottleColor = total > 0 ? new Color(0.9f, 0.2f, 0.25f) : new Color(0.35f, 0.35f, 0.4f);
            float bottleScale = scale;
            PixelGui.Sprite(Bottle,
                p.x + (p.width - 10f * bottleScale) * 0.5f,
                p.y + 3f * scale, bottleScale, bottleColor);
            string totalText = "x" + total;
            int textScale = Mathf.Max(1, Mathf.RoundToInt(scale));
            PixelGui.Text(totalText,
                p.x + p.width - PixelGui.TextWidth(totalText, textScale) - 2f * scale,
                p.y + p.height - 7f * textScale, textScale, Color.white, true);
            string detail = "1:" + LootPouch.Potions[0] + " 2:" + LootPouch.Potions[1] + " 3:" + LootPouch.Potions[2];
            PixelGui.Text(detail,
                p.x + p.width - PixelGui.TextWidth(detail, 1),
                oy + size + 2f, 1, new Color(0.85f, 0.85f, 0.9f), true);
        }

        private static Rect SlotRect(float ox, float oy, Rect slot, float scale)
        {
            return new Rect(ox + slot.x * scale, oy + slot.y * scale, slot.width * scale, slot.height * scale);
        }

        private static void DrawWeapon(ItemData weapon, float ox, float oy, Rect slot, float scale, int iconScale)
        {
            if (weapon == null)
            {
                return;
            }
            Rect r = SlotRect(ox, oy, slot, scale);
            float iconSize = 16f * iconScale * scale;
            PixelGui.Tex(new Rect(
                r.x + (r.width - iconSize) * 0.5f,
                r.y + (r.height - iconSize) * 0.5f,
                iconSize, iconSize), ItemIconFactory.GetTexture(weapon), Color.white);
        }
    }
}
