using TMPro;
using UnityEditor;
using UnityEngine;

namespace CertifiedHater.EditorTools
{
    /// <summary>Builds the interactable prefabs: trash pieces, food/drink, leftovers and the big bin (the small bin is in TrashBinBuilder).</summary>
    public static class ItemPrefabBuilder
    {
        const string Dir = "Assets/Prefabs/Interactables";
        const string Food = "Assets/Art/Models/Food/";
        const string Furn = "Assets/Art/Models/Furniture/";

        public static GameObject[] TrashEventPrefabs;
        public static GameObject[] ClutterPrefabs;
        public static GameObject Cola, Burger, Pizza, CrushedCan, BurgerWrapper, PizzaBox;
        public static GameObject SmallBin, BigBin;

        public static void Build()
        {
            CrushedCan = Trash("Trash_CrushedCan", Food + "soda-can-crushed.fbx", 0.36f, "crushed Coke can");
            BurgerWrapper = Trash("Trash_BurgerWrapper", Food + "bag-flat.fbx", 0.32f, "greasy burger wrapper");
            PizzaBox = Trash("Trash_PizzaBox", Food + "pizza-box.fbx", 0.3f, "empty pizza box");
            var candy = Trash("Trash_CandyWrapper", Food + "candy-bar-wrapper.fbx", 0.55f, "candy wrapper");
            var choc = Trash("Trash_ChocolateWrapper", Food + "chocolate-wrapper.fbx", 0.55f, "chocolate wrapper");
            var fries = Trash("Trash_FriesBox", Food + "fries-empty.fbx", 0.5f, "empty fries box");
            var bag = Trash("Trash_PaperBag", Food + "bag.fbx", 0.32f, "takeout bag");
            var cup = Trash("Trash_CoffeeCup", Food + "cup-coffee.fbx", 0.5f, "cold coffee cup");
            TrashEventPrefabs = new[] { candy, choc, fries, bag, cup };
            ClutterPrefabs = new[] { CrushedCan, candy, choc, fries, BurgerWrapper };

            Cola = Consumable("Consumable_Coke", Food + "soda-can.fbx", 0.36f, ConsumableKind.Drink, "Coke", 3, CrushedCan, 1.5f, 25f);
            Burger = Consumable("Consumable_Burger", Food + "burger.fbx", 0.34f, ConsumableKind.Food, "burger", 3, BurgerWrapper, 1f, 0f);
            Pizza = Consumable("Consumable_Pizza", Food + "pizza.fbx", 0.3f, ConsumableKind.Food, "pizza", 4, PizzaBox, 1f, 0f);

            SmallBin = TrashBinBuilder.BuildPrefab();
            BigBin = BuildBigBin();
            AssetDatabase.SaveAssets();
        }

        static GameObject Trash(string name, string model, float scale, string display)
        {
            var root = new GameObject(name);
            var vis = BuildUtil.PlaceModel(model, "Model", root.transform, Vector3.zero, Vector3.zero, scale);
            BuildUtil.SetStatic(vis, false);
            WrapperModels.Apply(vis); // empty wrappers: no chocolate sticking out
            BuildUtil.AddBoxFromBounds(root, 0f, 0.05f);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.15f;
            rb.linearDamping = 0.3f;
            rb.angularDamping = 0.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var t = root.AddComponent<TrashItem>();
            BuildUtil.Set(t, "displayName", display);
            BuildUtil.Set(t, "promptText", "Pick up " + display);
            BuildUtil.Set(t, "interactionRange", 2.6f);
            return UIKit.SavePrefab(root, $"{Dir}/{name}.prefab");
        }

        static GameObject Consumable(string name, string model, float scale, ConsumableKind kind, string display, int bites, GameObject leftover, float boost, float boostSeconds)
        {
            var root = new GameObject(name);
            var vis = BuildUtil.PlaceModel(model, "Model", root.transform, Vector3.zero, Vector3.zero, scale);
            BuildUtil.SetStatic(vis, false);
            BuildUtil.AddBoxFromBounds(root, 0f, 0.06f);
            var c = root.AddComponent<Consumable>();
            BuildUtil.Set(c, "kind", kind);
            BuildUtil.Set(c, "displayName", display);
            BuildUtil.Set(c, "bites", bites);
            BuildUtil.Set(c, "leftoverPrefab", leftover);
            BuildUtil.Set(c, "typingBoostMultiplier", boost);
            BuildUtil.Set(c, "typingBoostSeconds", boostSeconds);
            BuildUtil.Set(c, "interactionRange", 2.6f);
            return UIKit.SavePrefab(root, $"{Dir}/{name}.prefab");
        }

        static GameObject BuildBigBin()
        {
            var root = new GameObject("BigBin");
            var vis = BuildUtil.PlaceModel(Furn + "trashcan.fbx", "Model", root.transform, Vector3.zero, Vector3.zero, 0.23f);
            BuildUtil.RemapMaterial(vis, "metal", AssetSetup.BigBinGreen);
            var b = BuildUtil.LocalBounds(root.transform, vis);
            var body = root.AddComponent<BoxCollider>();
            body.center = b.center;
            body.size = b.size;
            float h = b.size.y;

            var zone = BuildUtil.Go("CatchZone", root.transform, new Vector3(0, h + 0.15f, 0));
            var zc = zone.AddComponent<BoxCollider>();
            zc.isTrigger = true;
            zc.size = new Vector3(b.size.x + 0.2f, 0.3f, b.size.z + 0.2f);
            var catchZone = zone.AddComponent<BinCatchZone>();
            var dump = BuildUtil.Go("DumpPoint", root.transform, new Vector3(0, h + 0.38f, -0.12f));

            var label = BuildUtil.Go("Label", root.transform, new Vector3(0, h + 0.62f, 0));
            var tmp = label.AddComponent<TextMeshPro>();
            tmp.font = AssetSetup.TitleFont;
            tmp.text = "BIG BIN\n<size=55%>empty the small bin here</size>";
            tmp.fontSize = 1.1f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = BuildUtil.Hex("#7CFFA8");
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(1.2f, 0.5f);

            var big = root.AddComponent<DisposalBin>();
            BuildUtil.Set(catchZone, "owner", (MonoBehaviour)big);
            BuildUtil.Set(big, "dumpPoint", dump.transform);
            BuildUtil.Set(big, "interactionRange", 2.8f);
            BuildUtil.Set(big, "highlightRenderers", vis.GetComponentsInChildren<Renderer>());
            return UIKit.SavePrefab(root, $"{Dir}/TrashBin_Big.prefab");
        }
    }
}
