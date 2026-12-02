using UnityEditor;
using UnityEngine;

namespace CertifiedHater.EditorTools
{
    /// <summary>
    /// One-time project generator. Creates all materials, ScriptableObjects, prefabs and scenes as real assets.
    /// Menu: Certified Hater > Build Project Assets. Batch mode: -executeMethod CertifiedHater.EditorTools.CertifiedHaterBuilder.BuildAll
    /// Re-running is safe: assets are overwritten in place (GUIDs are preserved for ScriptableObjects and materials).
    /// </summary>
    public static class CertifiedHaterBuilder
    {
        [MenuItem("Certified Hater/Build Project Assets")]
        public static void BuildAll()
        {
            try
            {
                Step("Asset setup", AssetSetup.Run);
                UIKit.Init();
                Step("Content", ContentBuilder.BuildCore);
                Step("Item prefabs", ItemPrefabBuilder.Build);
                Step("Distractions", () => ContentBuilder.BuildDistractions(ItemPrefabBuilder.TrashEventPrefabs, ItemPrefabBuilder.Cola, ItemPrefabBuilder.Burger, ItemPrefabBuilder.Pizza));
                Step("Campaign", ContentBuilder.BuildCampaign);
                Step("UI prefabs", UIPrefabBuilder.Build);
                Step("Room prefab", RoomBuilder.Build);
                Step("Scenes", SceneBuilder.BuildAll);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[CertifiedHater] BUILD COMPLETE");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void Step(string name, System.Action action)
        {
            Debug.Log("[CertifiedHater] " + name + "...");
            EditorUtility.DisplayProgressBar("Certified Hater", name, 0.5f);
            action();
        }
    }
}
