using System.Collections.Generic;
using System.Text;
using KazGame.Dungeon;
using KazGame.Enemies;
using KazGame.Forge;
using KazGame.Items;
using KazGame.Magic;
using KazGame.Player;
using KazGame.UI;
using KazGame.Weapons;
using UnityEngine;

namespace KazGame.Core
{
    /// <summary>
    /// Museブリッジの "debug_action" コマンド用デバッグ入力シミュレーション。
    /// ブリッジ（Editor側）がリフレクションで Execute(name, value, x, y, z, flag) を呼ぶ。
    /// 戻り値は "ok: ..." か "error: ..." の文字列。再生中のみ有効。
    ///
    /// アクション一覧:
    ///   state                                  状態ダンプ（位置/HP/MP/装備/敵数など）
    ///   swing                                  左クリックと同じ振り（魔法も発動）
    ///   interact                               右タップインタラクト（宝箱&gt;ドロップ拾い&gt;鍛冶）
    ///   move_forward/back/left/right           value秒だけ移動（既定1秒）
    ///   move                                   (x,y)方向へ value秒移動（x:左右 y:前後）
    ///   stop_move                              デバッグ移動を止める
    ///   jump                                   ジャンプ
    ///   look                                   x=yaw度, y=pitch度だけ視点を回す
    ///   look_at                                ワールド座標 (x,y,z) を見る
    ///   inventory / inventory_open / inventory_close
    ///   spell_wheel                            value秒ホイールを開く（既定2秒）
    ///   spell_toggle                           value=index の魔法をON/OFF
    ///   teleport                               (x,y,z) へ移動
    ///   teleport_to_boss / teleport_to_chest / teleport_to_start / teleport_to_deepest
    ///   damage_player (value) / heal (value, 0=全回復) / mp_refill / mp_restore (value)
    ///   give_weapon / give_material / give_drop  アイテム付与（flag=trueで武器を即装備）
    ///   spawn_enemy                            value: 0=slime 1=skeleton 2=goblin 3=bat 4=archer 5=charger（正面4m）
    ///   damage_nearest                         valueダメージを最寄りの敵へ（既定9999）
    ///   regenerate_dungeon                     value=seed（0=ランダム）
    ///   set_timescale                          value=倍率（0.05～4）
    ///   save_info                              セーブ本体/bakの長さ・items数・coins・clearCount（読み取り専用）
    ///   restore_backup                         現本体を退避してbakを本体へコピー（直後に停止すること）
    /// </summary>
    public sealed class DebugActions : MonoBehaviour
    {
        private static DebugActions instance;
        private float wheelHoldUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (instance != null) return;
            var go = new GameObject("[DebugActions]");
            instance = go.AddComponent<DebugActions>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            SpellWheel.DebugHold = false;
        }

        private void Update()
        {
            if (SpellWheel.DebugHold && Time.unscaledTime >= wheelHoldUntil)
            {
                SpellWheel.DebugHold = false;
            }
        }

        // ---------- ブリッジから呼ばれる入口 ----------

        public static string Execute(string name, float value, float x, float y, float z, bool flag)
        {
            if (!Application.isPlaying) return "error: not playing";
            if (instance == null) AutoCreate();
            try
            {
                return instance.Dispatch((name ?? "").Trim().ToLowerInvariant(), value, x, y, z, flag);
            }
            catch (System.Exception e)
            {
                return "error: " + e.GetType().Name + ": " + e.Message;
            }
        }

        private string Dispatch(string name, float value, float x, float y, float z, bool flag)
        {
            switch (name)
            {
                case "state": return "ok: " + StateDump();
                case "swing": return Swing();
                case "interact": return Interact();
                case "move_forward": return Move(new Vector2(0f, 1f), value);
                case "move_back": return Move(new Vector2(0f, -1f), value);
                case "move_left": return Move(new Vector2(-1f, 0f), value);
                case "move_right": return Move(new Vector2(1f, 0f), value);
                case "move": return Move(new Vector2(x, y), value);
                case "stop_move":
                    PlayerController.DebugMoveUntil = 0f;
                    PlayerController.DebugMoveInput = Vector2.zero;
                    return "ok: move stopped";
                case "jump":
                    PlayerController.DebugJumpQueued = true;
                    return "ok: jump queued";
                case "look": return Look(x, y);
                case "look_at": return LookAt(new Vector3(x, y, z));
                case "inventory": return Inventory(0);
                case "inventory_open": return Inventory(1);
                case "inventory_close": return Inventory(-1);
                case "spell_wheel": return SpellWheelHold(value);
                case "spell_toggle": return SpellToggle(Mathf.RoundToInt(value));
                case "teleport": return Teleport(new Vector3(x, y, z), "teleport");
                case "teleport_to_boss": return TeleportToBoss();
                case "teleport_to_chest": return TeleportToChest();
                case "teleport_to_start":
                    return DungeonBootstrap.IsDungeonActive
                        ? Teleport(DungeonBootstrap.StartRoomCenter + Vector3.up * 0.1f, "start room")
                        : "error: dungeon not active";
                case "teleport_to_deepest":
                    return DungeonBootstrap.IsDungeonActive
                        ? Teleport(DungeonBootstrap.DeepestRoomCenter + Vector3.up * 0.1f, "deepest room")
                        : "error: dungeon not active";
                case "damage_player":
                    PlayerHealth.DamagePlayer(value > 0f ? value : 10f);
                    return "ok: hp=" + HpText();
                case "heal":
                    if (PlayerHealth.Instance == null) return "error: no PlayerHealth";
                    PlayerHealth.Instance.Heal(value > 0f ? value : PlayerHealth.Instance.MaxHp);
                    return "ok: hp=" + HpText();
                case "mp_refill":
                    if (ManaPool.Instance == null) return "error: no ManaPool";
                    ManaPool.Instance.Refill();
                    return "ok: mp=" + MpText();
                case "mp_restore":
                    if (ManaPool.Instance == null) return "error: no ManaPool";
                    ManaPool.Instance.Restore(value > 0f ? value : 20f);
                    return "ok: mp=" + MpText();
                case "give_weapon": return Give(ItemDatabase.RollWeapon(), flag);
                case "give_material": return Give(ItemDatabase.RollMaterial(), false);
                case "give_drop": return Give(ItemDatabase.RollDrop(), flag);
                case "spawn_enemy": return SpawnEnemy(Mathf.RoundToInt(value));
                case "damage_nearest": return DamageNearest(value > 0f ? value : 9999f);
                case "regenerate_dungeon":
                    DungeonBootstrap.Regenerate(value != 0f ? Mathf.RoundToInt(value)
                        : Random.Range(1, int.MaxValue));
                    return "ok: regenerate requested";
                case "set_timescale":
                    Time.timeScale = Mathf.Clamp(value, 0.05f, 4f);
                    return "ok: timeScale=" + Time.timeScale.ToString("0.00");
                case "save_info": return SaveInfo();
                case "restore_backup": return RestoreBackup();
                default:
                    return "error: unknown debug action: " + name;
            }
        }

        // ---------- 各アクション ----------

        private static PlayerController Player
        {
            get { return FindAnyObjectByType<PlayerController>(); }
        }

        private string Swing()
        {
            var vm = WeaponViewmodel.Instance;
            if (vm == null) return "error: no WeaponViewmodel";
            return vm.DebugSwing() ? "ok: swing started" : "error: swing blocked (already swinging or durability 0)";
        }

        private string Interact()
        {
            var player = Player;
            if (player == null) return "error: no player";

            // 宝箱（近接2.5m、ChestInteractorと同じ条件）
            TreasureChest best = null;
            float bestSq = 2.5f * 2.5f;
            foreach (var c in TreasureChest.All)
            {
                if (c == null || c.IsOpened || !c.isActiveAndEnabled) continue;
                Vector3 d = c.transform.position - player.transform.position;
                d.y = 0f;
                if (d.sqrMagnitude <= bestSq) { bestSq = d.sqrMagnitude; best = c; }
            }
            if (best != null)
            {
                best.Open();
                return "ok: chest opened";
            }

            // ドロップ拾い（照準中）
            var drop = FindAnyObjectByType<DropInteractor>();
            if (drop != null && DropInteractor.Target != null)
            {
                return drop.DebugPickup() ? "ok: picked up" : "error: pickup failed (inventory full?)";
            }

            // 鍛冶（テスト部屋で鍛冶台を狙っているとき）
            var forge = FindAnyObjectByType<ForgeUI>();
            if (forge != null && !ForgeUI.IsOpen && !DungeonBootstrap.IsDungeonActive)
            {
                forge.Open();
                return "ok: forge opened";
            }
            return "error: nothing to interact with";
        }

        private string Move(Vector2 dir, float seconds)
        {
            if (dir.sqrMagnitude < 0.0001f) return "error: move direction is zero";
            float dur = seconds > 0f ? Mathf.Min(seconds, 30f) : 1f;
            PlayerController.DebugMoveInput = Vector2.ClampMagnitude(dir, 1f);
            PlayerController.DebugMoveUntil = Time.unscaledTime + dur;
            return "ok: moving " + dir + " for " + dur.ToString("0.00") + "s";
        }

        private string Look(float yaw, float pitch)
        {
            var look = FindAnyObjectByType<PlayerLook>();
            if (look == null) return "error: no PlayerLook";
            look.DebugLook(yaw, pitch);
            return "ok: yaw=" + look.transform.eulerAngles.y.ToString("0.0")
                + " pitch=" + look.DebugPitch.ToString("0.0");
        }

        private string LookAt(Vector3 point)
        {
            var look = FindAnyObjectByType<PlayerLook>();
            if (look == null) return "error: no PlayerLook";
            look.DebugLookAt(point);
            return "ok: looking at " + point + " yaw=" + look.transform.eulerAngles.y.ToString("0.0")
                + " pitch=" + look.DebugPitch.ToString("0.0");
        }

        private string Inventory(int mode)
        {
            var ui = FindAnyObjectByType<InventoryUI>();
            if (ui == null) return "error: no InventoryUI";
            if (mode > 0) ui.DebugOpen();
            else if (mode < 0) ui.DebugClose();
            else ui.DebugToggle();
            return "ok: inventory open=" + InventoryUI.IsOpen;
        }

        private string SpellWheelHold(float seconds)
        {
            float dur = seconds > 0f ? Mathf.Min(seconds, 30f) : 2f;
            SpellWheel.DebugHold = true;
            wheelHoldUntil = Time.unscaledTime + dur;
            return "ok: spell wheel held " + dur.ToString("0.00") + "s";
        }

        private string SpellToggle(int index)
        {
            if (!SpellWheel.DebugToggleSpell(index))
                return "error: spell index out of range: " + index;
            var list = WeaponSpellResolver.AvailableSpells;
            return "ok: toggled " + list[index].JapaneseName
                + " enabled=" + SpellWheel.IsEnabled(list[index])
                + " totalCost=" + SpellWheel.EnabledTotalCost.ToString("0");
        }

        private string Teleport(Vector3 pos, string label)
        {
            var player = Player;
            if (player == null) return "error: no player";
            player.Teleport(pos, player.transform.rotation);
            return "ok: teleported to " + label + " " + pos;
        }

        private string TeleportToBoss()
        {
            var boss = BossBootstrap.CurrentBoss;
            if (boss == null) return "error: no boss";
            Vector3 p = boss.transform.position;
            var player = Player;
            Vector3 dir = player != null ? player.transform.position - p : Vector3.back;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            Vector3 dest = p + dir.normalized * 6f + Vector3.up * 0.1f;
            string r = Teleport(dest, "boss");
            if (r.StartsWith("ok")) LookAt(p + Vector3.up * 1.5f);
            return r;
        }

        private string TeleportToChest()
        {
            var player = Player;
            if (player == null) return "error: no player";
            TreasureChest best = null;
            float bestSq = float.MaxValue;
            foreach (var c in TreasureChest.All)
            {
                if (c == null || c.IsOpened) continue;
                float sq = (c.transform.position - player.transform.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = c; }
            }
            if (best == null) return "error: no unopened chest";
            Vector3 p = best.transform.position;
            Vector3 dir = player.transform.position - p;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            string r = Teleport(p + dir.normalized * 1.8f + Vector3.up * 0.1f, "chest");
            if (r.StartsWith("ok")) LookAt(p + Vector3.up * 0.5f);
            return r;
        }

        private string Give(ItemData item, bool equip)
        {
            var inv = PlayerInventory.Instance;
            if (inv == null) return "error: no PlayerInventory";
            if (item == null) return "error: item roll failed";
            if (!inv.Add(item)) return "error: inventory full";
            string msg = "ok: gave " + item.DisplayName + " ★" + item.Rarity;
            if (equip && item.IsWeapon)
            {
                msg += inv.Equip(item) ? " (equipped)" : " (equip failed)";
            }
            return msg;
        }

        private string SpawnEnemy(int kind)
        {
            var player = Player;
            if (player == null) return "error: no player";
            Vector3 pos = player.transform.position + player.transform.forward * 4f;
            pos.y = player.transform.position.y;
            string[] names = { "Slime", "Skeleton", "Goblin", "Bat", "SkeletonArcher", "ChargerGoblin", "DarkMage" };
            if (kind < 0 || kind >= names.Length) return "error: enemy kind 0..6";
            if (kind == 3) pos.y += EnemyBat.HoverHeight;
            var go = new GameObject(names[kind]);
            go.transform.position = pos; // Awakeがhomeを記録するのでAddComponentより先に置く
            go.transform.rotation = Quaternion.LookRotation(-player.transform.forward);
            switch (kind)
            {
                case 0: go.AddComponent<EnemySlime>(); break;
                case 1: go.AddComponent<EnemySkeleton>(); break;
                case 2: go.AddComponent<EnemyGoblin>(); break;
                case 4: go.AddComponent<EnemySkeletonArcher>(); break;
                case 5: go.AddComponent<EnemyGoblinCharger>(); break;
                case 6: go.AddComponent<EnemyDarkMage>(); break;
                default: go.AddComponent<EnemyBat>(); break;
            }
            return "ok: spawned " + names[kind] + " at " + pos;
        }

        private string DamageNearest(float amount)
        {
            var player = Player;
            if (player == null) return "error: no player";
            IDamageable best = null;
            string bestName = "";
            float bestSq = float.MaxValue;
            foreach (var e in EnemyBase.All)
            {
                if (e == null) continue;
                float sq = (e.transform.position - player.transform.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = e; bestName = e.name; }
            }
            foreach (var s in FindObjectsByType<EnemySlime>())
            {
                float sq = (s.transform.position - player.transform.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = s; bestName = s.name; }
            }
            var boss = BossBootstrap.CurrentBoss;
            if (boss != null)
            {
                float sq = (boss.transform.position - player.transform.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = boss; bestName = boss.name; }
            }
            if (best == null) return "error: no enemy";
            var mb = best as MonoBehaviour;
            Vector3 point = mb != null ? mb.transform.position + Vector3.up : player.transform.position;
            best.TakeDamage(new DamageInfo(amount, DamageType.Physical, point,
                player.transform.forward, player.gameObject));
            return "ok: dealt " + amount.ToString("0") + " to " + bestName
                + " dist=" + Mathf.Sqrt(bestSq).ToString("0.0");
        }

        // ---------- セーブ復旧 ----------

        [System.Serializable]
        private class SavePeekItem { public string id; }

        [System.Serializable]
        private class SavePeek
        {
            public int version, coins, clearCount;
            public List<SavePeekItem> items;
        }

        private static string DescribeSave(string key)
        {
            string json = PlayerPrefs.GetString(key, "");
            if (json.Length == 0) return key + ": empty";
            try
            {
                var d = JsonUtility.FromJson<SavePeek>(json);
                if (d == null) return key + ": len=" + json.Length + " parse=null";
                return key + ": len=" + json.Length + " version=" + d.version
                    + " items=" + (d.items != null ? d.items.Count : -1)
                    + " coins=" + d.coins + " clearCount=" + d.clearCount;
            }
            catch (System.Exception e)
            {
                return key + ": len=" + json.Length + " parse error: " + e.Message;
            }
        }

        private string SaveInfo()
        {
            return "ok: " + DescribeSave("KazGame.Save") + " | " + DescribeSave("KazGame.Save.bak")
                + " | " + DescribeSave("KazGame.Save.before_restore");
        }

        private string RestoreBackup()
        {
            string bak = PlayerPrefs.GetString("KazGame.Save.bak", "");
            if (bak.Length == 0) return "error: backup empty";
            string current = PlayerPrefs.GetString("KazGame.Save", "");
            if (current.Length > 0) PlayerPrefs.SetString("KazGame.Save.before_restore", current);
            PlayerPrefs.SetString("KazGame.Save", bak);
            PlayerPrefs.Save();
            // 注意: キャンプで再生を続けると自動セーブが現状態で上書きする。呼び出し側は直後に停止すること。
            return "ok: restored backup len=" + bak.Length + " (stop play immediately, autosave will overwrite)";
        }

        // ---------- 状態ダンプ ----------

        private static string HpText()
        {
            var h = PlayerHealth.Instance;
            return h == null ? "?" : h.CurrentHp.ToString("0") + "/" + h.MaxHp.ToString("0");
        }

        private static string MpText()
        {
            var m = ManaPool.Instance;
            return m == null ? "?" : m.Current.ToString("0") + "/" + m.Max.ToString("0");
        }

        private string StateDump()
        {
            var sb = new StringBuilder();
            var player = Player;
            if (player != null)
            {
                Vector3 p = player.transform.position;
                sb.Append("pos=(").Append(p.x.ToString("0.0")).Append(',')
                  .Append(p.y.ToString("0.0")).Append(',').Append(p.z.ToString("0.0")).Append(')');
                sb.Append(" yaw=").Append(player.transform.eulerAngles.y.ToString("0"));
                sb.Append(" grounded=").Append(player.IsGrounded);
                sb.Append(" speed=").Append(player.HorizontalSpeed.ToString("0.0"));
            }
            else sb.Append("pos=?");
            sb.Append(" hp=").Append(HpText());
            sb.Append(" mp=").Append(MpText());
            sb.Append(" dead=").Append(PlayerHealth.IsDead);

            var inv = PlayerInventory.Instance;
            if (inv != null)
            {
                sb.Append(" items=").Append(inv.Items.Count).Append('/').Append(inv.Capacity);
                sb.Append(" equipped=").Append(inv.EquippedWeapon != null
                    ? inv.EquippedWeapon.DisplayName + " ★" + inv.EquippedWeapon.Rarity
                      + " dur=" + inv.EquippedWeapon.Durability
                    : "none");
            }

            var spells = WeaponSpellResolver.AvailableSpells;
            sb.Append(" spells=[");
            for (int i = 0; i < spells.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(i).Append(':').Append(spells[i].JapaneseName)
                  .Append(SpellWheel.IsEnabled(spells[i]) ? "(ON)" : "(off)");
            }
            sb.Append("] wheelOpen=").Append(SpellWheel.IsOpen);
            sb.Append(" inventoryOpen=").Append(InventoryUI.IsOpen);
            sb.Append(" forgeOpen=").Append(ForgeUI.IsOpen);

            int slimes = FindObjectsByType<EnemySlime>().Length;
            sb.Append(" enemies=").Append(EnemyBase.All.Count + slimes)
              .Append(" (slime=").Append(slimes).Append(')');
            sb.Append(" boss=").Append(BossBootstrap.CurrentBoss != null ? "alive" : "none");
            int chests = 0;
            foreach (var c in TreasureChest.All) if (c != null && !c.IsOpened) chests++;
            sb.Append(" chests=").Append(chests);
            sb.Append(" dungeon=").Append(DungeonBootstrap.IsDungeonActive
                ? "seed" + DungeonBootstrap.CurrentSeed + " rooms" + DungeonBootstrap.RoomCount
                : "off");
            sb.Append(" timeScale=").Append(Time.timeScale.ToString("0.00"));
            sb.Append(" cursorLocked=").Append(Cursor.lockState == CursorLockMode.Locked);
            return sb.ToString();
        }
    }
}
