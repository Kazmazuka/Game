using System.Collections.Generic;
using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Enemies;
using KazGame.Floors;
using KazGame.Forge;
using KazGame.Items;
using KazGame.Magic;
using KazGame.Player;
using KazGame.UI;
using UnityEngine;

namespace KazGame.GameLoop
{
    /// <summary>キャンプ⇔ダンジョンの進行。出発ゲート、回復の泉、死亡帰還、目的表示。シーン編集不要。</summary>
    [DefaultExecutionOrder(-700)]
    public sealed class GameLoopManager : MonoBehaviour
    {
        static readonly Vector3 CampStart = new Vector3(0f, 0.1f, -16f);
        static readonly Vector3 GatePosition = new Vector3(0f, 0f, -11f);
        static readonly Vector3 SpringPosition = new Vector3(-3f, 0f, -14f);
        const float UseDistance = 3.5f;

        readonly VoxelMaterialFactory materials = new VoxelMaterialFactory();
        readonly List<GameObject> hiddenSlimes = new List<GameObject>();
        GameObject camp, gate, spring;
        GameObject aimed;
        DungeonSelectMenu menu;
        bool startPending = true;
        bool diedInDungeon;
        bool portalOpen;
        bool wasDungeon;
        float nextPortalCheck, toastUntil;
        string toast;
        GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (FindAnyObjectByType<GameLoopManager>() != null) return;
            var go = new GameObject("[GameLoop]");
            DontDestroyOnLoad(go);
            go.AddComponent<GameLoopManager>();
        }

        void Awake()
        {
            BuildCamp();
            menu = gameObject.AddComponent<DungeonSelectMenu>();
            DungeonBootstrap.DungeonGenerated += OnDungeonGenerated;
            PlayerHealth.Died += OnDied;
            PlayerHealth.Respawned += OnRespawned;
        }

        void OnDestroy()
        {
            DungeonBootstrap.DungeonGenerated -= OnDungeonGenerated;
            PlayerHealth.Died -= OnDied;
            PlayerHealth.Respawned -= OnRespawned;
            materials.DestroyAll();
            if (camp != null) Destroy(camp);
        }

        void OnDungeonGenerated() { ClearDrops(); portalOpen = false; }

        void OnDied() { diedInDungeon = DungeonBootstrap.IsDungeonActive; }

        void OnRespawned()
        {
            if (!diedInDungeon) return;
            diedInDungeon = false;
            FloorRunManager.SuppressNextInterruptToast = true; // 死亡帰還は中断トーストと重ねない
            ReturnToCamp();
            Toast("力尽きた… キャンプに運ばれた");
        }

        // 起動直後の自動ダンジョン入場を、描画前にキャンプへ差し戻す
        void LateUpdate()
        {
            if (!startPending || !DungeonBootstrap.IsDungeonActive) return;
            startPending = false;
            FloorRunManager.SuppressNextInterruptToast = true; // 起動直後の差し戻しは中断ではない
            ReturnToCamp();
        }

        void Update()
        {
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            if (wasDungeon && !dungeon) ArriveAtCamp(); // 脱出ポータル・F8で戻った場合
            wasDungeon = dungeon;
            if (camp.activeSelf == dungeon) camp.SetActive(!dungeon);

            if (dungeon) ShowSlimes();
            else if (!startPending) HideSlimes(); // F8や脱出ポータルで戻った場合もここで処理

            if (Time.unscaledTime >= nextPortalCheck)
            {
                nextPortalCheck = Time.unscaledTime + 0.25f;
                bool open = dungeon && (GameObject.Find("StairsPortal") != null || GameObject.Find("EscapePortal") != null);
                portalOpen = open;
            }

            aimed = dungeon || !CanInteract() ? null : Aim();
            if (aimed == null || InteractClick.ConsumedThisFrame || !InteractClick.TapThisFrame) return;

            InteractClick.Consume();
            if (aimed == gate) menu.Open(Depart);
            else Rest();
        }

        static bool CanInteract()
        {
            return CursorLockController.IsLocked && !PlayerHealth.IsDead
                && !InventoryUI.IsOpen && !ForgeUI.IsOpen && !SpellWheel.IsOpen && !DungeonSelectMenu.IsOpen;
        }

        GameObject Aim()
        {
            Camera cam = Camera.main;
            if (cam == null) return null;
            RaycastHit hit;
            if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, UseDistance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
            if (hit.transform.IsChildOf(gate.transform)) return gate;
            return hit.transform.IsChildOf(spring.transform) ? spring : null;
        }

        void Depart()
        {
            ShowSlimes(); // 生成処理がスライムを配置できるよう、先に戻す
            int seed = Random.Range(1, int.MaxValue);
            DungeonBootstrap.Regenerate(seed);
            KazGame.Records.ClearTimes.Begin();
            Toast("ダンジョン 地下1階");
        }

        void Rest()
        {
            PlayerHealth hp = PlayerHealth.Instance;
            if (hp == null) return;
            hp.Heal(hp.MaxHp);
            Toast("HPが全回復した");
        }

        void ReturnToCamp()
        {
            DungeonBootstrap.ExitToTestRoom();
            ArriveAtCamp();
            wasDungeon = false;
        }

        void ArriveAtCamp()
        {
            ClearDrops();
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null) player.Teleport(CampStart, Quaternion.identity);
        }

        static void ClearDrops()
        {
            foreach (DroppedItem item in FindObjectsByType<DroppedItem>()) Destroy(item.gameObject);
        }

        void HideSlimes()
        {
            foreach (EnemySlime slime in FindObjectsByType<EnemySlime>())
            {
                hiddenSlimes.Add(slime.gameObject);
                slime.gameObject.SetActive(false);
            }
        }

        void ShowSlimes()
        {
            foreach (GameObject go in hiddenSlimes) if (go != null) go.SetActive(true);
            hiddenSlimes.Clear();
        }

        void Toast(string message) { toast = message; toastUntil = Time.unscaledTime + 3f; }

        void BuildCamp()
        {
            camp = new GameObject("CampStations");

            gate = Station("DepartureGate", GatePosition);
            Color stone = new Color(0.3f, 0.3f, 0.34f);
            Color portal = new Color(0.45f, 0.2f, 0.85f);
            Box(gate, stone, -1.2f, 1.4f, 0f, 0.5f, 2.8f, 0.5f);
            Box(gate, stone, 1.2f, 1.4f, 0f, 0.5f, 2.8f, 0.5f);
            Box(gate, stone, 0f, 3.05f, 0f, 2.9f, 0.5f, 0.5f);
            Box(gate, portal, 0f, 1.4f, 0f, 1.9f, 2.8f, 0.1f);

            spring = Station("HealSpring", SpringPosition);
            Box(spring, stone, 0f, 0.3f, 0f, 1.4f, 0.6f, 1.4f);
            Box(spring, new Color(0.2f, 0.75f, 0.9f), 0f, 0.63f, 0f, 1.1f, 0.08f, 1.1f);
            Box(spring, new Color(0.5f, 1f, 0.8f), 0f, 1.1f, 0f, 0.25f, 0.5f, 0.25f);
        }

        GameObject Station(string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(camp.transform, false);
            go.transform.position = position;
            return go;
        }

        void Box(GameObject parent, Color color, float x, float y, float z, float sx, float sy, float sz)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(parent.transform, false);
            cube.transform.localPosition = new Vector3(x, y, z);
            cube.transform.localScale = new Vector3(sx, sy, sz);
            cube.GetComponent<Renderer>().sharedMaterial = materials.Get(color);
        }

        string Objective()
        {
            if (!DungeonBootstrap.IsDungeonActive) return "現在地: キャンプ\n目的: 準備して出発ゲート（紫）へ";
            string place = "現在地: ダンジョン 地下" + FloorRunManager.CurrentFloor + "階\n目的: ";
            if (portalOpen) return place + (FloorRunManager.IsFinalFloor ? "脱出ゲートでキャンプに帰る" : "下り階段で次の階へ");
            Transform p = DungeonBootstrap.PlayerTransform;
            string distance = "";
            if (p != null) distance = "（残り約" + Mathf.RoundToInt(Vector3.Distance(p.position, DungeonBootstrap.DeepestRoomCenter)) + "m）";
            return place + "最深部のボスを倒す" + distance;
        }

        void OnGUI()
        {
            if (InventoryUI.IsOpen || ForgeUI.IsOpen || DungeonSelectMenu.IsOpen) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            float k = Mathf.Max(0.75f, Screen.height / 1080f);

            style.alignment = TextAnchor.UpperLeft;
            Draw(new Rect(14f, 16f + 32f * k, 520f * k, 64f * k), Objective(), 19f * k);

            style.alignment = TextAnchor.MiddleCenter;
            if (aimed != null)
                Draw(new Rect(0f, Screen.height * 0.56f, Screen.width, 36f * k),
                    aimed == gate ? "[右クリック] 行き先を選ぶ" : "[右クリック] 泉で回復", 22f * k);
            if (Time.unscaledTime < toastUntil)
                Draw(new Rect(0f, Screen.height * 0.3f, Screen.width, 50f * k), toast, 28f * k);
        }

        void Draw(Rect r, string text, float size)
        {
            style.fontSize = Mathf.RoundToInt(size);
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            style.normal.textColor = Color.white;
            GUI.Label(r, text, style);
        }
    }
}
