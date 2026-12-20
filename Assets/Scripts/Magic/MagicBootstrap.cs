using UnityEngine;

namespace KazGame.Magic
{
    /// <summary>
    /// 再生開始時に魔法システム一式（MP・HUD・スペルホイール・発動・エフェクト）を自動生成する。
    /// シーン編集・アタッチ不要。
    /// </summary>
    public static class MagicBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Enter Play Mode のドメインリロード無効時に、前回の static 状態を持ち越さないため
            ManaPool.ResetStatics();
            SpellWheel.ResetStatics();
            VoxelFx.ResetStatics();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (ManaPool.Instance != null)
            {
                return;
            }

            GameObject root = new GameObject("KazMagicSystems");
            Object.DontDestroyOnLoad(root);

            root.AddComponent<ManaPool>();
            root.AddComponent<VoxelFx>();
            root.AddComponent<ManaHud>();
            root.AddComponent<SpellWheel>();
            root.AddComponent<SpellCaster>();
            root.AddComponent<MagicDebug>();
        }
    }
}
