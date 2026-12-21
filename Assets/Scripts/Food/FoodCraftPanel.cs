using KazGame.Core;
using KazGame.Forge;
using KazGame.Items;
using KazGame.Player;
using KazGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Food
{
    /// <summary>Bキーで開く食べ物作成パネル。</summary>
    public sealed class FoodCraftPanel : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }


        const float Width = 460f;
        const float Height = 340f;

        CursorLockMode previousLock;
        bool previousVisible;
        CursorLockController lockController;
        bool lockControllerDisabled;
        bool pendingReenable;

        static bool OtherUiOpen
        {
            get { return InventoryUI.IsOpen || ForgeUI.IsOpen; }
        }

        void Update()
        {
            if (IsOpen && (PlayerHealth.IsDead || OtherUiOpen))
            {
                Close();
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (IsOpen)
            {
                if (keyboard.bKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame) Close();
            }
            else if (keyboard.bKey.wasPressedThisFrame)
            {
                // カーソルが解放されている = 鍛冶など別のUIが使用中とみなして開かない
                if (!PlayerHealth.IsDead && !OtherUiOpen && Cursor.lockState == CursorLockMode.Locked) Open();
            }
        }

        void LateUpdate()
        {
            if (IsOpen)
            {
                // クリックで再ロックする処理があってもボタンを押せるようにする
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (pendingReenable)
            {
                // 同じフレームのEsc/クリックで誤反応しないようLateUpdateで戻す(InventoryUIと同じ)
                if (lockController != null) lockController.enabled = true;
                lockControllerDisabled = false;
                pendingReenable = false;
            }
        }

        void Open()
        {
            previousLock = Cursor.lockState;
            previousVisible = Cursor.visible;
            // 開いている間はCursorLockControllerを止める(クリックで再ロックされるため)
            lockController = FindAnyObjectByType<CursorLockController>();
            if (lockController != null && lockController.enabled)
            {
                lockController.enabled = false;
                lockControllerDisabled = true;
            }
            pendingReenable = false;
            IsOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            pendingReenable = lockControllerDisabled;
            // 他のUIに切り替わった場合、カーソルはそのUIに任せる
            if (OtherUiOpen) return;
            Cursor.lockState = previousLock;
            Cursor.visible = previousVisible;
        }

        void OnDestroy()
        {
            Close();
        }

        void OnGUI()
        {
            if (!IsOpen) return;

            GUI.depth = -10;
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            float scale = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            float x = Mathf.Round((Screen.width / scale - Width) * 0.5f);
            float y = Mathf.Round((Screen.height / scale - Height) * 0.5f);

            // 角ばった2重枠
            Fill(new Rect(x - 4f, y - 4f, Width + 8f, Height + 8f), new Color(0.85f, 0.7f, 0.35f));
            Fill(new Rect(x, y, Width, Height), new Color(0.09f, 0.07f, 0.12f));
            GUI.color = Color.white;

            GUI.Label(new Rect(x + 16f, y + 10f, 300f, 24f), "■ 食べ物を作る");
            GUI.Label(new Rect(x + Width - 130f, y + 10f, 120f, 24f),
                "所持 " + FoodPouch.Total + " / " + FoodPouch.MaxTotal);

            PlayerInventory inventory = PlayerInventory.Instance;
            float rowY = y + 44f;
            for (int i = 0; i < FoodPouch.Recipes.Length; i++)
            {
                FoodRecipe recipe = FoodPouch.Recipes[i];
                GUI.Label(new Rect(x + 16f, rowY, 320f, 22f),
                    recipe.NameJa + "  MP+" + recipe.Mp + "  (所持 " + FoodPouch.CountOf(i) + ")");

                float lineY = rowY + 22f;
                foreach (FoodIngredient ing in recipe.Ingredients)
                {
                    int have = inventory != null ? inventory.CountMaterial(ing.Id) : 0;
                    GUI.color = have >= ing.Count ? Color.white : new Color(1f, 0.55f, 0.5f);
                    GUI.Label(new Rect(x + 32f, lineY, 300f, 20f),
                        ing.NameJa + "  " + have + " / " + ing.Count);
                    lineY += 20f;
                }
                GUI.color = Color.white;

                bool wasEnabled = GUI.enabled;
                GUI.enabled = FoodPouch.CanCraft(i);
                if (GUI.Button(new Rect(x + Width - 110f, rowY + 8f, 90f, 32f), "作る"))
                    FoodPouch.TryCraft(i);
                GUI.enabled = wasEnabled;

                rowY += 80f;
            }

            string footer = FoodPouch.Total >= FoodPouch.MaxTotal
                ? "これ以上持てない"
                : "R: 食べる(回復量が小さい順)   B / Esc: 閉じる";
            GUI.Label(new Rect(x + 16f, y + Height - 30f, Width - 32f, 22f), footer);

            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
        }

        static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsOpen = false;
        }
    }
}
