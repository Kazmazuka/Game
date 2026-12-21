using UnityEngine;

namespace KazGame.Food
{
    /// <summary>数秒で消える小さなメッセージ。食事用と素材喪失用の2枠。</summary>
    public sealed class FoodToast : MonoBehaviour
    {
        string foodText;
        float foodUntil;
        string lossText;
        float lossUntil;
        GUIStyle style;

        public void ShowFood(string text)
        {
            foodText = text;
            foodUntil = Time.unscaledTime + 2.5f;
        }

        public void ShowLoss(string text)
        {
            lossText = text;
            lossUntil = Time.unscaledTime + 5f;
        }

        void OnGUI()
        {
            bool food = Time.unscaledTime < foodUntil;
            bool loss = Time.unscaledTime < lossUntil;
            if (!food && !loss) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.alignment = TextAnchor.MiddleCenter;
                style.fontStyle = FontStyle.Bold;
            }

            GUI.depth = -20;
            float scale = Mathf.Max(1f, Screen.height / 720f);
            style.fontSize = Mathf.RoundToInt(18 * scale);
            float height = 32 * scale;

            if (food) Draw(foodText, Screen.height * 0.68f, height, new Color(0.5f, 0.8f, 1f));
            if (loss) Draw(lossText, Screen.height * 0.28f, height, new Color(1f, 0.45f, 0.4f));
        }

        void Draw(string text, float y, float height, Color color)
        {
            Rect rect = new Rect(0f, y, Screen.width, height);
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }
    }
}
