using KazGame.Dungeon;
using KazGame.Floors;
using KazGame.Player;
using UnityEngine;

namespace KazGame.Blessing
{
    public enum BlessingKind { Attack, MaxHp, Speed }

    /// <summary>周回中だけのバフ。セーブしない。帰還・脱出・死亡・マップの作り直しで消える。</summary>
    public class BlessingBuffs : MonoBehaviour
    {
        public const float AttackPerStack = 0.20f;
        public const float HpPerStack = 20f;
        public const float SpeedPerStack = 0.10f;

        static int attack, hp, speed;
        static float appliedHp; // PlayerHealth に足した分。解除時に同じだけ引く
        int floor;

        public static float AttackMultiplier { get { return 1f + AttackPerStack * attack; } }
        public static float SpeedMultiplier { get { return 1f + SpeedPerStack * speed; } }
        public static bool Any { get { return attack + hp + speed > 0; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { attack = hp = speed = 0; appliedHp = 0f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() { DontDestroyOnLoad(new GameObject("BlessingBuffs").AddComponent<BlessingBuffs>().gameObject); }

        public static void Add(BlessingKind kind)
        {
            if (kind == BlessingKind.Attack) attack++;
            else if (kind == BlessingKind.Speed) speed++;
            else if (PlayerHealth.Instance != null)
            {
                hp++;
                appliedHp += HpPerStack;
                PlayerHealth.Instance.AdjustMaxHp(HpPerStack);
            }
        }

        public static void Clear()
        {
            if (appliedHp > 0f && PlayerHealth.Instance != null) PlayerHealth.Instance.AdjustMaxHp(-appliedHp);
            appliedHp = 0f;
            attack = hp = speed = 0;
        }

        public static string Summary()
        {
            string s = "祝福";
            if (attack > 0) s += "\n攻撃力 +" + Mathf.RoundToInt(attack * AttackPerStack * 100f) + "%";
            if (hp > 0) s += "\n最大HP +" + Mathf.RoundToInt(hp * HpPerStack);
            if (speed > 0) s += "\n移動速度 +" + Mathf.RoundToInt(speed * SpeedPerStack * 100f) + "%";
            return s;
        }

        void OnEnable()
        {
            PlayerHealth.Died += Clear;
            DungeonBootstrap.DungeonGenerated += OnGenerated;
        }

        void OnDisable()
        {
            PlayerHealth.Died -= Clear;
            DungeonBootstrap.DungeonGenerated -= OnGenerated;
        }

        // 下り階段では生成前に階が1つ増えている。それ以外の作り直し（F7など）は新しい周回
        void OnGenerated()
        {
            if (FloorRunManager.CurrentFloor != floor + 1) Clear();
            floor = FloorRunManager.CurrentFloor;
        }

        void Update()
        {
            if (!DungeonBootstrap.IsDungeonActive)
            {
                if (Any) Clear();
                floor = 0;
            }
        }
    }
}
