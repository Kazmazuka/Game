using UnityEngine;
using KazGame.UI;

namespace KazGame.Floors
{
    /// <summary>ミニマップ下に階層とクリア回数、中央にトーストとプロンプト（IMGUI）。</summary>
    public class FloorHud : MonoBehaviour
    {
        public static Vector2 LabelPosition = new Vector2(14f, 12f);
        const float ToastSeconds = 2.8f;

        public bool InDungeon { get; set; }
        public string Prompt { get; set; }

        string _toast;
        float _toastUntil;
        GUIStyle _style;

        public void Toast(string message)
        {
            _toast = message;
            _toastUntil = Time.unscaledTime + ToastSeconds;
        }

        void OnGUI()
        {
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false };
            float k = Mathf.Max(0.75f, Screen.height / 1080f);

            string place = InDungeon ? $"地下{FloorRunManager.CurrentFloor}階" : "拠点";
            // 場所表示はミニマップの下（左上はHP/MPと被るため）
            Rect map = DungeonMinimap.SmallMapRect;
            Draw(new Rect(map.x - 220f * k, map.yMax + 6f * k, map.width + 220f * k, 30f * k),
                $"{place}　クリア {FloorRunManager.ClearCount}回", 20f * k, TextAnchor.UpperRight);

            if (Time.unscaledTime < _toastUntil)
                Draw(new Rect(0f, Screen.height * 0.22f, Screen.width, 50f * k), _toast, 30f * k, TextAnchor.MiddleCenter);

            if (!string.IsNullOrEmpty(Prompt))
                Draw(new Rect(0f, Screen.height * 0.66f, Screen.width, 36f * k), Prompt, 22f * k, TextAnchor.MiddleCenter);
        }

        void Draw(Rect rect, string text, float size, TextAnchor anchor)
        {
            _style.fontSize = Mathf.RoundToInt(size);
            _style.alignment = anchor;
            _style.normal.textColor = Color.black;
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, _style);
            _style.normal.textColor = Color.white;
            GUI.Label(rect, text, _style);
        }
    }
}
