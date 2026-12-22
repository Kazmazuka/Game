using System.Collections.Generic;
using KazGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Magic
{
    /// <summary>
    /// スペルホイール。Q長押しで円形メニューを表示し、マウスの移動量（仮想ポインタ）で
    /// ポインタがセクターを通過するとON/OFFを切り替える（1回の長押しにつき各セクター1回）。
    /// 左クリックでも切り替えられる。Qを離しても状態は保持。
    /// 複数の魔法を同時にONにでき、振るとONの魔法が全部発動する（MPは合計消費）。右クリックはインタラクト。
    /// 使える魔法が1つだけのときは従来どおり常時ON（トグルで消えない）。
    /// 押している間は PlayerLook を（型名で探して）無効化し、視点移動を止める。カーソルはロックしたまま。
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class SpellWheel : MonoBehaviour
    {
        private const int TextureResolution = 44;
        private const float RingInner = 0.42f;
        private const float SectorGapDegrees = 3f;
        private const float FadeInSeconds = 0.08f;
        private const string LookTypeName = "PlayerLook";

        /// <summary>ホイールが表示されている。</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>Q/右クリックを押している間（表示前の短い猶予を含む）。</summary>
        public static bool IsHolding { get; private set; }

        public static int SelectedIndex { get; private set; }

        public static SpellDefinition SelectedSpell
        {
            get
            {
                SyncSelection();
                var list = WeaponSpellResolver.AvailableSpells;
                return list.Count > 0 ? list[SelectedIndex] : null;
            }
        }

        private static SpellKind selectedKind = SpellKind.Fireball;
        private static int syncedVersion = -1;

        /// <summary>ONになっている魔法の種類。複数同時ON可。</summary>
        private static readonly HashSet<SpellKind> enabledKinds = new HashSet<SpellKind>();
        private static bool enabledInitialized;

        /// <summary>その魔法がONか。</summary>
        public static bool IsEnabled(SpellDefinition spell)
        {
            SyncSelection();
            return spell != null && enabledKinds.Contains(spell.Kind);
        }

        /// <summary>ONの魔法一覧（ホイールの並び順）。</summary>
        public static List<SpellDefinition> EnabledSpells
        {
            get
            {
                SyncSelection();
                var result = new List<SpellDefinition>();
                var list = WeaponSpellResolver.AvailableSpells;
                for (int i = 0; i < list.Count; i++)
                {
                    if (enabledKinds.Contains(list[i].Kind))
                    {
                        result.Add(list[i]);
                    }
                }
                return result;
            }
        }

        /// <summary>ONの魔法の合計MP消費。</summary>
        public static float EnabledTotalCost
        {
            get
            {
                float total = 0f;
                var spells = EnabledSpells;
                for (int i = 0; i < spells.Count; i++) total += spells[i].ManaCost;
                return total;
            }
        }

        /// <summary>デバッグ用: trueの間ホイールを開き続ける（ブリッジdebug_action）。</summary>
        public static bool DebugHold;

        /// <summary>デバッグ用: 一覧indexの魔法をON/OFFトグルする。</summary>
        public static bool DebugToggleSpell(int index)
        {
            var list = WeaponSpellResolver.AvailableSpells;
            if (index < 0 || index >= list.Count) return false;
            SelectedIndex = index;
            ToggleKind(list[index].Kind);
            return true;
        }

        private static void ToggleKind(SpellKind kind)
        {
            var list = WeaponSpellResolver.AvailableSpells;
            if (list.Count <= 1)
            {
                enabledKinds.Add(kind); // 1つだけなら常時ON（従来の単一選択）
                return;
            }
            if (!enabledKinds.Remove(kind))
            {
                enabledKinds.Add(kind);
            }
            selectedKind = kind;
        }

        // 一覧が変わったら、同じ魔法があれば選択を保ち、なければ先頭に戻す
        private static void SyncSelection()
        {
            var list = WeaponSpellResolver.AvailableSpells;
            if (syncedVersion == WeaponSpellResolver.Version)
            {
                return;
            }

            syncedVersion = WeaponSpellResolver.Version;
            if (list.Count == 0)
            {
                SelectedIndex = 0; // 魔法なし。ON/OFFの記憶は残す（一覧に無いので発動はしない）
                return;
            }
            int index = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Kind == selectedKind)
                {
                    index = i;
                }
            }

            SelectedIndex = index;
            selectedKind = list[index].Kind;

            // 使えなくなった魔法はOFFにし、初回は選択中の魔法だけONにする
            enabledKinds.RemoveWhere(kind =>
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Kind == kind) return false;
                }
                return true;
            });
            if (!enabledInitialized)
            {
                enabledInitialized = true;
                enabledKinds.Add(selectedKind);
            }
            if (list.Count <= 1)
            {
                enabledKinds.Add(list[0].Kind);
            }
        }

        internal static void ResetStatics()
        {
            IsOpen = false;
            IsHolding = false;
            DebugHold = false;
            SelectedIndex = 0;
            selectedKind = SpellKind.Fireball;
            syncedVersion = -1;
            enabledKinds.Clear();
            enabledInitialized = false;
        }

        private float holdTimer;
        private Vector2 pointer;
        private int hovered = -1;
        private float openAnim;
        // 1回の長押しでドラッグ切替済みのセクター
        private readonly HashSet<int> draggedSectors = new HashSet<int>();
        // 今ホバー中のセクターをドラッグで切り替えた直後（最初のクリックで元に戻さないため）
        private bool dragToggledHover;
        private bool dragging;

        private MonoBehaviour look;
        private bool lookDisabledByUs;
        private float nextLookSearchTime;
        private bool warnedNoLook;

        private Texture2D[] sectorTextures;
        private Texture2D discTexture;
        private GUIStyle nameStyle;

        private void Awake()
        {
            BuildTextures();
        }

        private void OnDisable()
        {
            if (IsHolding)
            {
                EndHold(false);
            }
        }

        private void OnDestroy()
        {
            if (IsHolding)
            {
                EndHold(false);
            }

            if (sectorTextures != null)
            {
                for (int i = 0; i < sectorTextures.Length; i++)
                {
                    if (sectorTextures[i] != null)
                    {
                        Destroy(sectorTextures[i]);
                    }
                }
            }

            if (discTexture != null)
            {
                Destroy(discTexture);
            }
        }

        private void Update()
        {
            EnsureWheel();
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool locked = Cursor.lockState == CursorLockMode.Locked;

            bool wantHold = DebugHold;
            if (locked)
            {
                if (MagicSettings.WheelUseQKey && keyboard != null && keyboard.qKey.isPressed)
                {
                    wantHold = true;
                }

            }

            if (wantHold)
            {
                if (!IsHolding)
                {
                    BeginHold();
                }

                holdTimer += Time.unscaledDeltaTime;

                Vector2 previousPointer = pointer;
                if (mouse != null)
                {
                    pointer += mouse.delta.ReadValue() * MagicSettings.WheelSensitivity;
                    pointer = Vector2.ClampMagnitude(pointer, Mathf.Max(1f, MagicSettings.WheelPointerRadius));
                }

                if (!IsOpen && holdTimer >= MagicSettings.WheelHoldDelay)
                {
                    IsOpen = true;
                }

                // 左クリックを押した瞬間に切替、押したままのドラッグで連続切替（1回のドラッグ中は各セクター1回）
                if (mouse == null || !mouse.leftButton.isPressed) dragging = false;
                bool pressed = IsOpen && mouse != null && mouse.leftButton.wasPressedThisFrame;
                if (pressed) { dragging = true; draggedSectors.Clear(); }
                Vector2 target = pointer;
                const int substeps = 8;
                for (int s = 1; s <= substeps; s++)
                {
                    pointer = Vector2.Lerp(pressed ? target : previousPointer, target, (float)s / substeps);
                    UpdateHovered();
                    if (dragging && hovered >= 0 && draggedSectors.Add(hovered)) ToggleSector(hovered);
                }
                pointer = target;
            }
            else if (IsHolding)
            {
                // カーソルのロックが外れた場合（Esc など）は確定せずキャンセル
                EndHold(IsOpen && locked);
            }

            openAnim = Mathf.MoveTowards(openAnim, IsOpen ? 1f : 0f, Time.unscaledDeltaTime / FadeInSeconds);
        }

        private void BeginHold()
        {
            IsHolding = true;
            holdTimer = 0f;
            pointer = Vector2.zero;
            hovered = -1;
            draggedSectors.Clear();
            dragging = false;
            dragToggledHover = false;

            if (look == null)
            {
                look = FindLook();
            }

            if (look != null)
            {
                if (look.enabled)
                {
                    look.enabled = false;
                    lookDisabledByUs = true;

                    // PlayerLook 側の OnDisable がカーソルを解放していた場合に備えて、ロックを維持する
                    if (Cursor.lockState != CursorLockMode.Locked)
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }
                }
            }
            else if (!warnedNoLook && Time.unscaledTime >= nextLookSearchTime)
            {
                warnedNoLook = true;
                Debug.LogWarning("[SpellWheel] PlayerLook が見つかりませんでした。ホイール表示中も視点が動きます。README の「PlayerLook が見つからない場合」を参照してください。");
            }
        }

        private void EndHold(bool confirm)
        {
            // Qを離しても切り替えない（クリック確定のみ）。confirm は互換のため残す。

            IsHolding = false;
            IsOpen = false;
            hovered = -1;
            openAnim = 0f;
            holdTimer = 0f;

            if (lookDisabledByUs)
            {
                if (look != null)
                {
                    look.enabled = true;
                }

                lookDisabledByUs = false;
            }
        }

        private void ToggleSector(int index)
        {
            var list = WeaponSpellResolver.AvailableSpells;
            if (index < 0 || index >= list.Count) return;
            SelectedIndex = index;
            ToggleKind(list[index].Kind);
        }

        private MonoBehaviour FindLook()
        {
            if (Time.unscaledTime < nextLookSearchTime)
            {
                return null;
            }

            nextLookSearchTime = Time.unscaledTime + 2f;
            MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>();
            for (int i = 0; i < all.Length; i++)
            {
                MonoBehaviour candidate = all[i];
                if (candidate != null && candidate.GetType().Name == LookTypeName)
                {
                    return candidate;
                }
            }

            return null;
        }

        private void UpdateHovered()
        {
            int count = WeaponSpellResolver.AvailableSpells.Count;
            if (count == 0 || pointer.magnitude < MagicSettings.WheelDeadZone)
            {
                hovered = -1;
                return;
            }

            float step = 360f / count;
            float angle = Mathf.Atan2(pointer.x, pointer.y) * Mathf.Rad2Deg; // 上=0°、時計回り
            if (angle < 0f)
            {
                angle += 360f;
            }

            hovered = Mathf.FloorToInt((angle + step * 0.5f) / step) % count;
        }

        // ------------------------------------------------------------------
        // 描画
        // ------------------------------------------------------------------

        private void EnsureWheel()
        {
            SyncSelection();
            int count = WeaponSpellResolver.AvailableSpells.Count;
            if (sectorTextures != null && sectorTextures.Length == count)
            {
                return;
            }

            if (sectorTextures != null)
            {
                for (int i = 0; i < sectorTextures.Length; i++)
                {
                    Destroy(sectorTextures[i]);
                }

                Destroy(discTexture);
            }

            hovered = -1;
            draggedSectors.Clear();
            BuildTextures();
        }

        private void BuildTextures()
        {
            int count = WeaponSpellResolver.AvailableSpells.Count;
            float step = 360f / count;
            float half = count <= 1 ? 180f : step * 0.5f - SectorGapDegrees;

            sectorTextures = new Texture2D[count];
            for (int i = 0; i < count; i++)
            {
                sectorTextures[i] = MakeRingTexture(RingInner, i * step, half);
            }

            discTexture = MakeRingTexture(0f, 0f, 180f);
        }

        private static Texture2D MakeRingTexture(float innerRadius, float centerDegrees, float halfWidthDegrees)
        {
            int res = TextureResolution;
            Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[res * res];
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float nx = (x + 0.5f) / res * 2f - 1f;
                    float ny = (y + 0.5f) / res * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    bool inside = r <= 1f && r >= innerRadius;
                    if (inside && halfWidthDegrees < 180f)
                    {
                        float angle = Mathf.Atan2(nx, ny) * Mathf.Rad2Deg;
                        inside = Mathf.Abs(Mathf.DeltaAngle(angle, centerDegrees)) <= halfWidthDegrees;
                    }

                    pixels[y * res + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            if (!IsOpen || openAnim <= 0f || sectorTextures == null)
            {
                return;
            }

            EnsureWheel();
            var all = WeaponSpellResolver.AvailableSpells;
            int count = all.Count;
            float step = 360f / count;

            int u = PixelGui.Px;
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float ease = 1f - (1f - openAnim) * (1f - openAnim);
            float radius = 46f * u * Mathf.Lerp(0.8f, 1f, ease);

            PixelGui.Fill(0f, 0f, Screen.width, Screen.height, new Color(0f, 0f, 0f, 0.35f * ease));

            Color dark = new Color(0.07f, 0.08f, 0.14f, 0.88f * ease);

            if (count == 0)
            {
                PixelGui.Tex(new Rect(cx - radius * 0.6f, cy - radius * 0.6f, radius * 1.2f, radius * 1.2f), discTexture, dark);
                DrawJapaneseName("魔法なし", cx, cy - 4f * u, radius, 8f * u, u, ease);
                return;
            }

            // ホバー中のセクターの縁取り（他の下に敷く）
            if (hovered >= 0 && hovered < count)
            {
                float o = radius * 1.07f;
                PixelGui.Tex(new Rect(cx - o, cy - o, o * 2f, o * 2f), sectorTextures[hovered], new Color(1f, 1f, 1f, 0.9f * ease));
            }

            for (int i = 0; i < count; i++)
            {
                SpellDefinition spell = all[i];
                bool isHover = i == hovered;
                bool isOn = enabledKinds.Contains(spell.Kind);
                float tint = isHover ? 0.85f : (isOn ? 0.55f : 0.08f);
                Color fill = Color.Lerp(dark, new Color(spell.Color.r, spell.Color.g, spell.Color.b, 0.95f * ease), tint);
                PixelGui.Tex(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), sectorTextures[i], fill);

                float rad = i * step * Mathf.Deg2Rad;
                float iconRadius = radius * (RingInner + 1f) * 0.5f;
                float iconScale = 2f * u;
                float ix = cx + Mathf.Sin(rad) * iconRadius - 3.5f * iconScale;
                float iy = cy - Mathf.Cos(rad) * iconRadius - 3.5f * iconScale;
                Color iconColor = isHover ? Color.white
                    : isOn ? new Color(spell.Color.r, spell.Color.g, spell.Color.b, 0.95f * ease)
                    : new Color(0.45f, 0.45f, 0.5f, 0.55f * ease); // OFFはグレーで薄く
                PixelGui.Sprite(spell.Icon, ix + u, iy + u, iconScale, new Color(0f, 0f, 0f, 0.5f * ease));
                PixelGui.Sprite(spell.Icon, ix, iy, iconScale, iconColor);
            }

            // 中央の円盤
            float border = radius * 0.41f;
            float inner = radius * 0.38f;
            PixelGui.Tex(new Rect(cx - border, cy - border, border * 2f, border * 2f), discTexture, new Color(0.8f, 0.85f, 1f, 0.9f * ease));
            PixelGui.Tex(new Rect(cx - inner, cy - inner, inner * 2f, inner * 2f), discTexture, new Color(0.06f, 0.07f, 0.12f, 0.95f * ease));

            // 中央の表示（ホバー中の魔法。未ホバーなら現在選択中）
            int shown = hovered >= 0 ? hovered : SelectedIndex;
            shown = Mathf.Clamp(shown, 0, count - 1);
            SpellDefinition shownSpell = all[shown];

            if (MagicSettings.ShowJapaneseNames)
            {
                DrawJapaneseName(shownSpell.JapaneseName, cx, cy - 13f * u, radius * 0.76f, 7f * u, u, ease);
            }

            int nameScale = Mathf.Max(1, u / 2);
            float nameWidth = PixelGui.TextWidth(shownSpell.EnglishName, nameScale);
            PixelGui.Text(shownSpell.EnglishName, cx - nameWidth * 0.5f, cy - 5f * u, nameScale,
                new Color(shownSpell.Color.r, shownSpell.Color.g, shownSpell.Color.b, ease), true);

            ManaPool mana = ManaPool.Instance;
            bool shownOn = enabledKinds.Contains(shownSpell.Kind);
            string stateText = shownOn ? "ON" : "OFF";
            int stateScale = Mathf.Max(1, u * 3 / 4);
            float stateWidth = PixelGui.TextWidth(stateText, stateScale);
            PixelGui.Text(stateText, cx - stateWidth * 0.5f, cy + 9f * u, stateScale,
                shownOn ? new Color(0.45f, 1f, 0.55f, ease) : new Color(0.7f, 0.7f, 0.75f, ease), true);

            float totalCost = EnabledTotalCost;
            bool affordable = mana == null || mana.Has(totalCost);
            string costText = "MP " + Mathf.RoundToInt(shownSpell.ManaCost)
                + " / ALL " + Mathf.RoundToInt(totalCost);
            var held = KazGame.Items.PlayerInventory.Instance != null ? KazGame.Items.PlayerInventory.Instance.EquippedWeapon : null;
            if (held != null && SpellUses.Max(shownSpell.Kind.ToString()) > 0)
                costText += " x" + SpellUses.Left(held, shownSpell.Kind.ToString());
            int costScale = Mathf.Max(1, u * 3 / 4);
            float costWidth = PixelGui.TextWidth(costText, costScale);
            Color costColor = affordable ? new Color(0.6f, 0.82f, 1f, ease) : new Color(1f, 0.35f, 0.3f, ease);
            PixelGui.Text(costText, cx - costWidth * 0.5f, cy + 3f * u, costScale, costColor, true);

            // 仮想ポインタ
            float mag = pointer.magnitude;
            if (mag > 0.01f)
            {
                float maxPointer = Mathf.Max(1f, MagicSettings.WheelPointerRadius);
                float dotRadius = Mathf.Clamp01(mag / maxPointer) * radius * 0.85f;
                Vector2 dir = pointer / mag;
                float px = cx + dir.x * dotRadius;
                float py = cy - dir.y * dotRadius;
                PixelGui.Fill(px - 2.5f * u, py - 2.5f * u, 5f * u, 5f * u, new Color(0f, 0f, 0f, 0.8f * ease));
                PixelGui.Fill(px - 1.5f * u, py - 1.5f * u, 3f * u, 3f * u, new Color(1f, 1f, 1f, ease));
            }
        }

        private void DrawJapaneseName(string text, float centerX, float top, float width, float height, int u, float alpha)
        {
            if (nameStyle == null)
            {
                nameStyle = new GUIStyle(GUI.skin.label);
                nameStyle.alignment = TextAnchor.MiddleCenter;
                nameStyle.fontStyle = FontStyle.Bold;
                nameStyle.wordWrap = false;
            }

            nameStyle.fontSize = 5 * u;
            Rect rect = new Rect(centerX - width * 0.5f, top, width, height);

            nameStyle.normal.textColor = new Color(0f, 0f, 0f, 0.8f * alpha);
            GUI.Label(new Rect(rect.x + u, rect.y + u, rect.width, rect.height), text, nameStyle);
            nameStyle.normal.textColor = new Color(1f, 1f, 1f, alpha);
            GUI.Label(rect, text, nameStyle);
        }
    }
}
