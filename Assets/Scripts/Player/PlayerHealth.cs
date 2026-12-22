// =============================================================================
//  PlayerHealth.cs  (Round 7 / 新規ファイル)
//  プレイヤーHP・被弾フラッシュ・無敵時間・HPバー(OnGUI)・死亡/リスポーン。
//  RuntimeInitializeOnLoadMethod で自動生成。Player オブジェクトがあればそこへ、無ければ単体で動作。
//  入力は使用しない（Input System も legacy Input も不要）。
// =============================================================================
using UnityEngine;
using KazGame.Dungeon;

namespace KazGame.Player
{
    [DisallowMultipleComponent]
    public class PlayerHealth : MonoBehaviour
    {
        // ---------------------------------------------------------------- 設定値
        public const float DefaultMaxHp = 100f;
        public const float InvincibleDuration = 0.5f;          // 被弾後の無敵(秒)
        public const float DeathScreenDuration = 3.0f;         // 「倒れた…」表示時間(秒)
        public const float RespawnInvincibleDuration = 1.5f;   // 復活直後の無敵(秒)

        /// <summary>HPバーの下端を画面下端から何ドット単位離すか。既存MPバーと重なる場合はここを調整。</summary>
        public static float UiBottomMargin = 28f;

        // ---------------------------------------------------------------- 公開API
        public static PlayerHealth Instance { get; private set; }
        public static bool IsDead { get { return Instance != null && Instance.dead; } }

        public static event System.Action<float> Damaged;   // 引数: 実際に受けたダメージ
        public static event System.Action Died;
        public static event System.Action Respawned;

        public float MaxHp { get { return maxHp; } }
        public float CurrentHp { get { return currentHp; } }
        public bool IsInvincible { get { return invincibleTimer > 0f; } }

        /// <summary>どこからでも1行で呼べる静的入口。例: PlayerHealth.DamagePlayer(10f);</summary>
        public static void DamagePlayer(float amount)
        {
            EnsureInstance().Damage(amount);
        }

        /// <summary>HPバーUIを含め、インスタンスが無ければ生成する（何度呼んでも安全）。</summary>
        public static void EnsureExists()
        {
            EnsureInstance();
        }

        /// <summary>プレイヤーをテレポートする（CharacterController / Rigidbody 対応）。</summary>
        public static bool TeleportPlayer(Vector3 position)
        {
            Transform t = FindPlayerTransform();
            if (t == null) return false;

            CharacterController cc = t.GetComponent<CharacterController>();
            bool ccWasEnabled = cc != null && cc.enabled;
            if (ccWasEnabled) cc.enabled = false;

            t.position = position;

            Rigidbody rb = t.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.position = position;
            }

            if (ccWasEnabled) cc.enabled = true;
            Physics.SyncTransforms();
            return true;
        }

        public void Damage(float amount)
        {
            if (dead || amount <= 0f) return;
            if (invincibleTimer > 0f) return;

            float before = currentHp;
            currentHp = Mathf.Max(0f, currentHp - amount);
            hurtFlash = 1f;
            invincibleTimer = InvincibleDuration;
            trailHold = 0.35f;

            if (Damaged != null) Damaged(before - currentHp);
            if (currentHp <= 0f) BeginDeath();
        }

        /// <summary>一時的な最大HPの増減。増える時は現在HPも同じだけ増える。</summary>
        public void AdjustMaxHp(float delta)
        {
            maxHp = Mathf.Max(1f, maxHp + delta);
            if (delta > 0f && !dead) currentHp += delta;
            currentHp = Mathf.Min(currentHp, maxHp);
            trailHp = currentHp;
        }

        public void Heal(float amount)
        {
            if (dead || amount <= 0f) return;
            currentHp = Mathf.Min(maxHp, currentHp + amount);
            trailHp = Mathf.Min(trailHp, currentHp);
        }

        // ---------------------------------------------------------------- 内部状態
        float maxHp = DefaultMaxHp;
        float currentHp = DefaultMaxHp;
        float trailHp = DefaultMaxHp;     // ダメージの白い残像バー
        float trailHold;
        float invincibleTimer;
        float hurtFlash;                  // 0..1 赤フラッシュ
        bool dead;
        float deathTimer;
        float deathElapsed;

        static Transform cachedPlayer;
        static float nextFindTime;

        // IMGUI
        static Texture2D whiteTex;
        static Font jpFont;
        static bool jpFontTried;
        GUIStyle labelStyle;

        // ---------------------------------------------------------------- 自動生成
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            Damaged = null;
            Died = null;
            Respawned = null;
            cachedPlayer = null;
            nextFindTime = 0f;
            whiteTex = null;
            jpFont = null;
            jpFontTried = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            EnsureInstance();
        }

        static PlayerHealth EnsureInstance()
        {
            if (Instance != null) return Instance;

            PlayerHealth existing = FindAnyObjectByType<PlayerHealth>();
            if (existing != null) { Instance = existing; return existing; }

            PlayerHealth created;
            GameObject host = GameObject.Find("Player");
            if (host != null)
            {
                created = host.AddComponent<PlayerHealth>();
            }
            else
            {
                GameObject go = new GameObject("[PlayerHealth]");
                DontDestroyOnLoad(go);
                created = go.AddComponent<PlayerHealth>();
            }
            Instance = created;
            return created;
        }

        static Transform FindPlayerTransform()
        {
            Transform t = DungeonBootstrap.PlayerTransform;
            if (t != null) return t;
            if (cachedPlayer != null) return cachedPlayer;
            if (Time.unscaledTime < nextFindTime) return null;
            nextFindTime = Time.unscaledTime + 1f;
            GameObject go = GameObject.Find("Player");
            if (go != null) cachedPlayer = go.transform;
            return cachedPlayer;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            currentHp = maxHp;
            trailHp = maxHp;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------------------------------------------------------------- 更新
        void Update()
        {
            float dt = Time.deltaTime;

            if (invincibleTimer > 0f) invincibleTimer -= dt;
            if (hurtFlash > 0f) hurtFlash = Mathf.Max(0f, hurtFlash - dt * 2.2f);

            if (trailHold > 0f) trailHold -= dt;
            else trailHp = Mathf.MoveTowards(trailHp, currentHp, 45f * dt);

            if (dead)
            {
                deathElapsed += dt;
                deathTimer -= dt;
                if (deathTimer <= 0f) Respawn();
            }
        }

        void BeginDeath()
        {
            dead = true;
            deathTimer = DeathScreenDuration;
            deathElapsed = 0f;
            hurtFlash = 1f;
            if (Died != null) Died();
        }

        void Respawn()
        {
            Vector3 pos = DungeonBootstrap.IsDungeonActive
                ? DungeonBootstrap.StartRoomCenter
                : new Vector3(0f, 1.1f, 0f);

            TeleportPlayer(pos);

            currentHp = maxHp;
            trailHp = maxHp;
            dead = false;
            invincibleTimer = RespawnInvincibleDuration;
            hurtFlash = 0f;
            if (Respawned != null) Respawned();
        }

        // ---------------------------------------------------------------- 描画 (OnGUI)
        static Texture2D White
        {
            get
            {
                if (whiteTex == null)
                {
                    whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    whiteTex.SetPixel(0, 0, Color.white);
                    whiteTex.Apply();
                    whiteTex.filterMode = FilterMode.Point;
                    whiteTex.hideFlags = HideFlags.HideAndDontSave;
                }
                return whiteTex;
            }
        }

        static void Fill(float x, float y, float w, float h, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(Mathf.Round(x), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h)), White);
            GUI.color = Color.white;
        }

        static Font JpFont
        {
            get
            {
                if (!jpFontTried)
                {
                    jpFontTried = true;
                    try
                    {
                        jpFont = Font.CreateDynamicFontFromOSFont(
                            new string[] { "Yu Gothic UI", "Meiryo UI", "Meiryo", "MS Gothic", "Noto Sans CJK JP", "Arial" }, 32);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning("[PlayerHealth] OSフォントの生成に失敗: " + e.Message);
                    }
                }
                return jpFont;
            }
        }

        void DrawLabel(Rect r, string text, int size, TextAnchor anchor, Color col, float shadow)
        {
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label);
                labelStyle.fontStyle = FontStyle.Bold;
                labelStyle.wordWrap = false;
                Font f = JpFont;
                if (f != null) labelStyle.font = f;
            }
            labelStyle.fontSize = size;
            labelStyle.alignment = anchor;

            labelStyle.normal.textColor = new Color(0f, 0f, 0f, col.a);
            Rect sr = new Rect(r.x + shadow, r.y + shadow, r.width, r.height);
            GUI.Label(sr, text, labelStyle);
            labelStyle.normal.textColor = col;
            GUI.Label(r, text, labelStyle);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            float u = Mathf.Max(1f, Mathf.Round(Screen.height / 360f));   // 1ドット = u px（ドット調の拡大単位）

            DrawVignette(u);
            DrawHpBar(u);
            DrawDeathOverlay(u);
        }

        void DrawVignette(float u)
        {
            float strength = hurtFlash;
            float frac = currentHp / maxHp;
            if (!dead && frac <= 0.25f)
            {
                // 低HP時は弱い脈動
                strength = Mathf.Max(strength, 0.18f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f));
            }
            if (strength <= 0.01f) return;

            const int bands = 9;
            float bandSize = Mathf.Max(2f, Screen.height * 0.018f);
            bandSize = Mathf.Round(bandSize / u) * u;
            if (bandSize < u) bandSize = u;

            for (int i = 0; i < bands; i++)
            {
                float k = 1f - (float)i / bands;
                float a = strength * 0.55f * k * k;
                Color c = new Color(0.85f, 0.03f, 0.03f, a);
                float inset = i * bandSize;
                float w = Screen.width - inset * 2f;
                float h = Screen.height - inset * 2f;
                if (w <= 0f || h <= 0f) break;
                Fill(inset, inset, w, bandSize, c);                                   // 上
                Fill(inset, Screen.height - inset - bandSize, w, bandSize, c);        // 下
                Fill(inset, inset + bandSize, bandSize, h - bandSize * 2f, c);        // 左
                Fill(Screen.width - inset - bandSize, inset + bandSize, bandSize, h - bandSize * 2f, c); // 右
            }
        }

        void DrawHpBar(float u)
        {
            const int segments = 20;
            float segW = 5f * u;
            float gap = 1f * u;
            float barW = segments * segW + (segments - 1) * gap;
            float barH = 8f * u;
            float pad = 2f * u;                       // 枠の厚み

            float x = 10f * u;
            float yBottom = Screen.height - UiBottomMargin * u;
            float y = yBottom - barH - 12f * u;

            float frac = Mathf.Clamp01(currentHp / maxHp);
            float trailFrac = Mathf.Clamp01(trailHp / maxHp);

            // 外枠（無敵中は白く点滅）
            Color border = new Color(0.04f, 0.03f, 0.05f, 0.95f);
            if (invincibleTimer > 0f && ((int)(Time.unscaledTime * 16f) % 2 == 0)) border = new Color(1f, 1f, 1f, 0.95f);
            Fill(x - pad, y - pad, barW + pad * 2f, barH + pad * 2f, border);
            Fill(x - pad + u, y - pad + u, barW + pad * 2f - u * 2f, barH + pad * 2f - u * 2f, new Color(0.16f, 0.12f, 0.14f, 1f));

            Color fill;
            if (frac > 0.5f) fill = new Color(0.36f, 0.85f, 0.38f, 1f);
            else if (frac > 0.25f) fill = new Color(0.96f, 0.80f, 0.26f, 1f);
            else
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 9f);
                fill = new Color(0.92f * pulse, 0.22f * pulse, 0.22f * pulse, 1f);
            }
            Color trail = new Color(0.98f, 0.94f, 0.78f, 0.9f);
            Color empty = new Color(0.08f, 0.05f, 0.07f, 1f);

            for (int i = 0; i < segments; i++)
            {
                float sx = x + i * (segW + gap);
                float segStart = (float)i / segments;
                float segEnd = (float)(i + 1) / segments;

                Fill(sx, y, segW, barH, empty);

                float tf = Mathf.Clamp01((trailFrac - segStart) / (segEnd - segStart));
                if (tf > 0f) Fill(sx, y, segW * tf, barH, trail);

                float ff = Mathf.Clamp01((frac - segStart) / (segEnd - segStart));
                if (ff > 0f)
                {
                    float w = Mathf.Max(u, Mathf.Round(segW * ff / u) * u);
                    Fill(sx, y, w, barH, fill);
                    // ドット調のハイライト（上1ドット）とシェード（下1ドット）
                    Fill(sx, y, w, u, Color.Lerp(fill, Color.white, 0.45f));
                    Fill(sx, y + barH - u, w, u, Color.Lerp(fill, Color.black, 0.35f));
                }
            }

            string txt = "HP " + Mathf.CeilToInt(currentHp) + " / " + Mathf.CeilToInt(maxHp);
            KazGame.Magic.PixelGui.Text(txt, x - pad, y - pad - 7f * u, KazGame.Magic.PixelGui.Px, new Color(1f, 0.96f, 0.9f, 1f), true);
        }

        void DrawDeathOverlay(float u)
        {
            if (!dead) return;
            float a = Mathf.Clamp01(deathElapsed / 0.6f) * 0.7f;
            // 最後の0.5秒でフェードアウト
            if (deathTimer < 0.5f) a *= Mathf.Clamp01(deathTimer / 0.5f);

            Fill(0f, 0f, Screen.width, Screen.height, new Color(0.02f, 0f, 0f, a));

            float ta = Mathf.Clamp01((deathElapsed - 0.2f) / 0.5f);
            if (deathTimer < 0.5f) ta *= Mathf.Clamp01(deathTimer / 0.5f);
            DrawLabel(new Rect(0f, Screen.height * 0.5f - 30f * u, Screen.width, 60f * u), "倒れた…",
                      Mathf.RoundToInt(28f * u), TextAnchor.MiddleCenter, new Color(0.95f, 0.25f, 0.22f, ta), u * 1.5f);
        }
    }
}
