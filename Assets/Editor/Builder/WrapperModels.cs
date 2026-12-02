using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CertifiedHater.EditorTools
{
    /// <summary>
    /// The Kenney candy-bar and chocolate wrappers are half unwrapped: a bare chocolate bar sticks out of them.
    /// Trash should be an empty wrapper, so this builds copies of those meshes without the chocolate
    /// (every triangle whose colour-map texel is chocolate brown), double-sided so you can see into the
    /// open end, and centred where the whole model used to be. The builders swap them in with Apply().
    /// </summary>
    public static class WrapperModels
    {
        const string Food = "Assets/Art/Models/Food/";
        const string ColorMap = Food + "Textures/colormap.png";
        const string OutDir = "Assets/Art/Models/Generated";
        static readonly string[] Sources = { Food + "candy-bar-wrapper.fbx", Food + "chocolate-wrapper.fbx" };

        static readonly string[] PrefabsToFix =
        {
            "Assets/Prefabs/Interactables/Trash_CandyWrapper.prefab",
            "Assets/Prefabs/Interactables/Trash_ChocolateWrapper.prefab",
            "Assets/Prefabs/Interactables/BinFill/BinFill_0.prefab",
            "Assets/Prefabs/Interactables/BinFill/BinFill_1.prefab",
            "Assets/Prefabs/Interactables/BinFill/BinFill_2.prefab",
            "Assets/Prefabs/Interactables/BinFill/BinFill_3.prefab",
            "Assets/Prefabs/Interactables/BinFill/BinFill_4.prefab",
            "Assets/Prefabs/Interactables/BinFill/BinFill_5.prefab",
        };

        static Dictionary<Mesh, Mesh> map;

        /// <summary>Swap any wrapper mesh under root for its empty version. Returns how many were swapped.</summary>
        public static int Apply(GameObject root)
        {
            var m = Map();
            int swapped = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null && m.TryGetValue(mf.sharedMesh, out var empty))
                {
                    mf.sharedMesh = empty;
                    swapped++;
                }
            }
            return swapped;
        }

        /// <summary>Fix the existing prefabs in place (GUIDs and the scene are untouched).</summary>
        [MenuItem("Certified Hater/Fix Wrapper Models (no candy inside)")]
        public static void FixPrefabsInPlace()
        {
            map = null;
            int total = 0;
            foreach (var path in PrefabsToFix)
            {
                if (!File.Exists(path)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                int n = Apply(root);
                if (n > 0)
                {
                    // Trash items: refit the pick-up/physics box to the empty wrapper (same rules as ItemPrefabBuilder).
                    var box = root.GetComponent<BoxCollider>();
                    if (box != null)
                    {
                        var b = BuildUtil.LocalBounds(root.transform, root);
                        box.center = b.center;
                        box.size = new Vector3(Mathf.Max(0.05f, b.size.x), Mathf.Max(0.05f, b.size.y), Mathf.Max(0.05f, b.size.z));
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                PrefabUtility.UnloadPrefabContents(root);
                total += n;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[CertifiedHater] Wrapper models fixed: {total} wrapper mesh(es) swapped for empty wrappers.");
        }

        static Dictionary<Mesh, Mesh> Map()
        {
            if (map != null) return map;
            map = new Dictionary<Mesh, Mesh>();
            var colors = new Texture2D(2, 2);
            colors.LoadImage(File.ReadAllBytes(ColorMap)); // readable copy, whatever the import settings
            BuildUtil.EnsureFolder(OutDir);
            foreach (var src in Sources)
            {
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(src))
                {
                    if (!(obj is Mesh mesh)) continue;
                    string outPath = $"{OutDir}/{Path.GetFileNameWithoutExtension(src)}-empty.asset";
                    map[mesh] = BuildEmpty(mesh, colors, outPath);
                }
            }
            Object.DestroyImmediate(colors);
            return map;
        }

        static bool IsChocolate(Color c) => c.r > 0.45f && c.r < 0.72f && c.b < 0.32f && c.r - c.g > 0.15f;

        static Mesh BuildEmpty(Mesh src, Texture2D colors, string path)
        {
            var v = src.vertices;
            var n = src.normals;
            var uv = src.uv;
            var tris = src.triangles;
            var srcBounds = src.bounds;

            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var tex = new List<Vector2>();
            var front = new List<int>();
            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                Vector2 mid = (uv[a] + uv[b] + uv[c]) / 3f;
                if (IsChocolate(colors.GetPixelBilinear(mid.x, mid.y))) continue;
                // front face, then the same triangle facing inward (the wrapper is open at one end)
                foreach (bool inside in new[] { false, true })
                {
                    int i0 = pos.Count;
                    foreach (int k in inside ? new[] { a, c, b } : new[] { a, b, c })
                    {
                        pos.Add(v[k]);
                        nor.Add(n.Length > 0 ? (inside ? -n[k] : n[k]) : Vector3.up);
                        tex.Add(uv[k]);
                    }
                    front.Add(i0);
                    front.Add(i0 + 1);
                    front.Add(i0 + 2);
                }
            }

            // Keep it centred where the whole model was, so prefabs built around the original stay centred.
            var kept = new Bounds(pos.Count > 0 ? pos[0] : Vector3.zero, Vector3.zero);
            foreach (var p in pos) kept.Encapsulate(p);
            var shift = new Vector3(srcBounds.center.x - kept.center.x, 0f, srcBounds.center.z - kept.center.z);
            for (int i = 0; i < pos.Count; i++) pos[i] += shift;

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = mesh == null;
            if (created) mesh = new Mesh();
            mesh.Clear();
            mesh.name = Path.GetFileNameWithoutExtension(path);
            mesh.SetVertices(pos);
            mesh.SetNormals(nor);
            mesh.SetUVs(0, tex);
            mesh.SetTriangles(front, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (created) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
