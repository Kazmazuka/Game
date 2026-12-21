using KazGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Dungeon
{
    /// <summary>
    /// 最寄りの宝箱を探して「[E] 開ける」を表示し、Eキーで開ける。
    ///
    /// 既存の DropInteractor（Eキー拾い）との競合回避:
    ///  1) 実行順を -1000 にして、DropInteractor.Update より先に走らせる。
    ///  2) 宝箱を開けたフレームだけ DropInteractor を一時的に無効化し、LateUpdate で戻す
    ///     （＝同じEキー押下で足元のドロップが誤って拾われない）。
    ///  3) 中身のドロップは TreasureChest 側で「開けた次のフレーム以降（約0.35秒後）」に生成するため、
    ///     生成直後のアイテムが同フレームの拾い判定に引っかかることもない。
    /// DropInteractor は型参照せずリフレクションで探す（既存コードへの依存・変更なし）。
    /// 見つからなければ 1) と 3) だけで動作する。
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class ChestInteractor : MonoBehaviour
    {
        public const float InteractRange = 2.5f;

        /// <summary>false にすると DropInteractor の一時無効化をやめる（デバッグ用）。</summary>
        public static bool SuppressDropInteractor = true;

        static System.Type s_dropType;
        static bool s_dropTypeSearched;

        TreasureChest _target;
        Behaviour _suspended;
        GUIStyle _style;

        void Update()
        {
            _target = null;
            if (!DungeonBootstrap.IsDungeonActive) return;

            Transform player = DungeonBootstrap.PlayerTransform;
            if (player == null) return;

            float best = InteractRange * InteractRange;
            Vector3 pp = player.position;
            for (int i = 0; i < TreasureChest.All.Count; i++)
            {
                TreasureChest c = TreasureChest.All[i];
                if (c == null || c.IsOpened || !c.isActiveAndEnabled) continue;
                Vector3 d = c.transform.position - pp;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq <= best) { best = sq; _target = c; }
            }

            Mouse mouse = Mouse.current;
            if (_target != null && Cursor.lockState == CursorLockMode.Locked
                && !InteractClick.ConsumedThisFrame
                && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                InteractClick.Consume();
                _target.Open();
                if (SuppressDropInteractor) SuspendDropInteractor();
                _target = null;
            }
        }

        void LateUpdate()
        {
            if (_suspended != null)
            {
                _suspended.enabled = true;
                _suspended = null;
            }
        }

        void OnDisable()
        {
            if (_suspended != null)
            {
                _suspended.enabled = true;
                _suspended = null;
            }
        }

        void SuspendDropInteractor()
        {
            System.Type t = FindDropInteractorType();
            if (t == null) return;
            Behaviour b = FindAnyObjectByType(t) as Behaviour;
            if (b != null && b.enabled)
            {
                b.enabled = false;
                _suspended = b;
            }
        }

        static System.Type FindDropInteractorType()
        {
            if (s_dropTypeSearched) return s_dropType;
            s_dropTypeSearched = true;

            string[] namespaces = { "KazGame.Items", "KazGame.Player", "KazGame", "KazGame.Core" };
            System.Reflection.Assembly[] asms = System.AppDomain.CurrentDomain.GetAssemblies();
            for (int a = 0; a < asms.Length; a++)
            {
                for (int n = 0; n < namespaces.Length; n++)
                {
                    System.Type t = null;
                    try { t = asms[a].GetType(namespaces[n] + ".DropInteractor", false); }
                    catch (System.Exception) { }
                    if (t != null) { s_dropType = t; return t; }
                }
            }
            return null;
        }

        void OnGUI()
        {
            if (_target == null || _target.IsOpened) return;

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label);
                _style.alignment = TextAnchor.MiddleCenter;
                _style.fontSize = 24;
                _style.fontStyle = FontStyle.Bold;
            }

            const string text = "[左クリック] 開ける";
            Rect r = new Rect(0f, Screen.height * 0.62f, Screen.width, 40f);
            Rect shadow = new Rect(r.x + 2f, r.y + 2f, r.width, r.height);

            _style.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(shadow, text, _style);
            _style.normal.textColor = Color.white;
            GUI.Label(r, text, _style);
        }
    }
}
