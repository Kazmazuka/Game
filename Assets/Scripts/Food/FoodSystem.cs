using KazGame.Forge;
using KazGame.Magic;
using KazGame.Player;
using KazGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Food
{
    /// <summary>自動生成と、Rキーで食べる処理。シーンへの配置は不要。</summary>
    public sealed class FoodSystem : MonoBehaviour
    {
        FoodToast toast;

        // シーンのAwake/Startより先に作り、最初のDungeonGeneratedを取り逃さない
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            GameObject go = new GameObject("KazGame_FoodSystem");
            DontDestroyOnLoad(go);
            go.AddComponent<FoodToast>();
            go.AddComponent<FoodCraftPanel>();
            go.AddComponent<DeathMaterialLoss>();
            go.AddComponent<FoodSystem>();
        }

        void Awake()
        {
            toast = GetComponent<FoodToast>();
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.rKey.wasPressedThisFrame) return;
            if (PlayerHealth.IsDead || InventoryUI.IsOpen || FoodCraftPanel.IsOpen) return;
            if (ForgeUI.IsOpen) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;
            Eat();
        }

        void Eat()
        {
            ManaPool mana = ManaPool.Instance;
            if (mana == null) return;

            if (mana.Current >= mana.Max - 0.01f)
            {
                toast.ShowFood("MPは満タン");
                return;
            }

            FoodRecipe food;
            if (!FoodPouch.TryTakeSmallest(out food))
            {
                toast.ShowFood("食べ物がない");
                return;
            }

            mana.Restore(food.Mp);
            toast.ShowFood(food.NameJa + "  MP +" + food.Mp);
        }
    }
}
