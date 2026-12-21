using System.Collections.Generic;
using KazGame.Core;
using KazGame.Dungeon;
using KazGame.Items;
using KazGame.Magic;
using KazGame.Player;
using KazGame.UI;
using KazGame.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KazGame.Forge
{
    /// <summary>鍛冶台の生成、左クリックでの操作、耐久消費、デバッグキー。シーン編集不要。</summary>
    [DefaultExecutionOrder(-800)]
    public class ForgeBootstrap : MonoBehaviour
    {
        private static readonly Vector3 AnvilPosition = new Vector3(3f, 0f, -14f);
        private const float UseDistance = 3f;

        private readonly VoxelMaterialFactory materials = new VoxelMaterialFactory();
        private readonly List<Material> glowMaterials = new List<Material>();
        private GameObject station;
        private ForgeUI ui;
        private bool aiming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            new GameObject("ForgeSystem").AddComponent<ForgeBootstrap>();
        }

        private void Awake()
        {
            ui = gameObject.AddComponent<ForgeUI>();
            BuildStation();
        }

        private void OnEnable() { WeaponViewmodel.SwingStarted += OnSwing; }
        private void OnDisable() { WeaponViewmodel.SwingStarted -= OnSwing; }

        private void OnDestroy()
        {
            materials.DestroyAll();
            foreach (Material m in glowMaterials) Destroy(m);
        }

        private void OnSwing()
        {
            PlayerInventory inv = PlayerInventory.Instance;
            ItemData w = inv != null ? inv.EquippedWeapon : null;
            if (w != null && w.Durability > 0) w.Durability--;
        }

        private void Update()
        {
            bool dungeon = DungeonBootstrap.IsDungeonActive;
            if (station.activeSelf == dungeon) station.SetActive(!dungeon);
            if (dungeon && ForgeUI.IsOpen) ui.Close();

            aiming = !dungeon && !ForgeUI.IsOpen && !InventoryUI.IsOpen && !SpellWheel.IsOpen
                && CursorLockController.IsLocked && IsAimingAtStation();

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            Mouse mouse = Mouse.current;
            if (aiming && !InteractClick.ConsumedThisFrame
                && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                InteractClick.Consume();
                ui.Open();
            }
            if (kb.f4Key.wasPressedThisFrame) GiveTestItems();
            if (kb.f5Key.wasPressedThisFrame && !dungeon && !ForgeUI.IsOpen && !InventoryUI.IsOpen)
            {
                PlayerController player = FindAnyObjectByType<PlayerController>();
                if (player != null)
                    player.Teleport(AnvilPosition + new Vector3(0f, 0.1f, -1.8f), Quaternion.identity);
            }
        }

        private bool IsAimingAtStation()
        {
            Camera cam = Camera.main;
            if (cam == null) return false;
            RaycastHit hit;
            return Physics.Raycast(cam.transform.position, cam.transform.forward, out hit,
                    UseDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.transform.IsChildOf(station.transform);
        }

        private static void GiveTestItems()
        {
            PlayerInventory inv = PlayerInventory.Instance;
            if (inv == null) return;
            inv.Add(ItemDatabase.RollWeapon());

            // 公開APIだけで作るため、必要な素材が出るまで抽選する
            int basics = 2;
            var specials = new List<string>(ForgeService.SpecialIds);
            for (int i = 0; i < 10000 && (basics > 0 || specials.Count > 0); i++)
            {
                ItemData m = ItemDatabase.RollMaterial();
                if (basics > 0 && System.Array.IndexOf(ForgeService.BasicIds, m.Id) >= 0)
                {
                    inv.Add(m);
                    basics--;
                }
                else if (specials.Remove(m.Id))
                {
                    inv.Add(m);
                }
            }
            if (basics > 0 || specials.Count > 0) Debug.LogWarning("Forge F4: 一部の素材が抽選されませんでした。");
        }

        private void BuildStation()
        {
            station = new GameObject("ForgeStation");
            station.transform.position = AnvilPosition;
            Color iron = new Color(0.22f, 0.23f, 0.26f);
            Color steel = new Color(0.42f, 0.44f, 0.48f);
            Color stone = new Color(0.34f, 0.29f, 0.26f);
            Color wood = new Color(0.35f, 0.21f, 0.1f);

            // 金床（台・脚・首・上面・角）
            Box(wood, 0f, 0.2f, 0f, 0.7f, 0.4f, 0.55f);
            Box(iron, 0f, 0.46f, 0f, 0.55f, 0.12f, 0.4f);
            Box(iron, 0f, 0.62f, 0f, 0.3f, 0.2f, 0.25f);
            Box(steel, 0f, 0.81f, 0f, 0.75f, 0.18f, 0.36f);
            Box(steel, 0.48f, 0.83f, 0f, 0.22f, 0.11f, 0.2f);

            // 炉
            Box(stone, 1.25f, 0.4f, 0.1f, 0.9f, 0.8f, 0.8f);
            Box(stone, 1.25f, 1.35f, 0.25f, 0.4f, 1.1f, 0.4f);
            GameObject fire = Box(new Color(1f, 0.4f, 0.05f), 1.25f, 0.42f, -0.31f, 0.46f, 0.3f, 0.05f);
            var renderer = fire.GetComponent<Renderer>();
            var glow = new Material(renderer.sharedMaterial);
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(3f, 1.1f, 0.15f));
            renderer.sharedMaterial = glow;
            glowMaterials.Add(glow);

            var lightObject = new GameObject("ForgeLight");
            lightObject.transform.SetParent(station.transform, false);
            lightObject.transform.localPosition = new Vector3(1.25f, 0.7f, -0.7f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.2f);
            light.range = 4f;
            light.intensity = 2.5f;
        }

        private GameObject Box(Color color, float x, float y, float z, float sx, float sy, float sz)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(station.transform, false);
            cube.transform.localPosition = new Vector3(x, y, z);
            cube.transform.localScale = new Vector3(sx, sy, sz);
            cube.GetComponent<Renderer>().sharedMaterial = materials.Get(color);
            return cube;
        }

        private void OnGUI()
        {
            if (ForgeUI.IsOpen) return;
            float cx = Screen.width * 0.5f;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            if (aiming) GUI.Label(new Rect(cx - 150f, Screen.height * 0.5f + 30f, 300f, 34f), "[左クリック] 鍛冶", style);

            PlayerInventory inv = PlayerInventory.Instance;
            ItemData w = inv != null ? inv.EquippedWeapon : null;
            if (w != null && w.Durability <= 0 && !InventoryUI.IsOpen)
            {
                style.normal.textColor = new Color(1f, 0.35f, 0.3f);
                GUI.Label(new Rect(cx - 250f, Screen.height * 0.72f, 500f, 34f), "使用不可：耐久0（拠点の鍛冶で修理）", style);
            }
        }
    }
}
