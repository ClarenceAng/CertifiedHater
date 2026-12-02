using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace CertifiedHater.EditorTools
{
    /// <summary>
    /// The small open-top trash bin:
    ///  - Assets/Art/Models/Generated/OpenTrashBin.asset (generated mesh: tapered open bin with a rolled rim)
    ///  - Assets/Prefabs/Interactables/BinFill/BinFill_0..5.prefab (what the bin looks like at 0/5 ... 5/5)
    ///  - Assets/Prefabs/Interactables/TrashBin_Small.prefab (the interactable bin using both)
    /// Menu "Certified Hater/Rebuild Trash Bin" updates the existing bin prefab in place, so the scene keeps its references.
    /// </summary>
    public static class TrashBinBuilder
    {
        const string Dir = "Assets/Prefabs/Interactables";
        const string FillDir = Dir + "/BinFill";
        const string MeshPath = "Assets/Art/Models/Generated/OpenTrashBin.asset";
        const string BinPrefabPath = Dir + "/TrashBin_Small.prefab";
        const string Food = "Assets/Art/Models/Food/";

        // Bin dimensions (metres)
        const float H = 0.36f;        // height of the wall
        const float RBottom = 0.115f;
        const float RTop = 0.145f;
        const float Wall = 0.008f;
        const float Lip = 0.006f;     // rolled rim overhang
        const float RimH = 0.02f;     // rim band height
        const int Segments = 36;
        public const int Capacity = 5;

        [MenuItem("Certified Hater/Rebuild Trash Bin")]
        public static void RebuildInPlace()
        {
            var root = PrefabUtility.LoadPrefabContents(BinPrefabPath);
            try
            {
                Configure(root);
                PrefabUtility.SaveAsPrefabAsset(root, BinPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[CertifiedHater] Trash bin rebuilt: open bin + fill states 0/5..5/5");
        }

        /// <summary>Used by the full project build: creates the bin prefab from scratch.</summary>
        public static GameObject BuildPrefab()
        {
            var root = new GameObject("TrashBin");
            Configure(root);
            return UIKit.SavePrefab(root, BinPrefabPath);
        }

        // ---------------------------------------------------------------- bin
        static void Configure(GameObject root)
        {
            // Remove the previous visuals / helpers (the root and its TrashBin component are kept).
            var old = new List<GameObject>();
            foreach (Transform c in root.transform) old.Add(c.gameObject);
            foreach (var go in old) Object.DestroyImmediate(go);

            var plastic = Mat("BinPlastic", BuildUtil.Hex("#E0577F"), 0.45f);
            var inside = Mat("BinInside", BuildUtil.Hex("#6E2440"), 0.2f);

            // Body
            var bodyGo = BuildUtil.Go("Body", root.transform);
            bodyGo.AddComponent<MeshFilter>().sharedMesh = BinMesh();
            var bodyRenderer = bodyGo.AddComponent<MeshRenderer>();
            bodyRenderer.sharedMaterials = new[] { plastic, inside };

            float top = H + RimH * 0.5f;
            var box = root.GetComponent<BoxCollider>();
            if (box == null) box = root.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = new Vector3(0f, top * 0.5f, 0f);
            box.size = new Vector3((RTop + Lip) * 2f, top, (RTop + Lip) * 2f);

            // Trash that physically falls in from above still counts.
            var zone = BuildUtil.Go("CatchZone", root.transform, new Vector3(0f, top + 0.06f, 0f));
            var zc = zone.AddComponent<BoxCollider>();
            zc.isTrigger = true;
            zc.size = new Vector3(RTop * 2f, 0.1f, RTop * 2f);
            var catchZone = zone.AddComponent<BinCatchZone>();

            var mouth = BuildUtil.Go("MouthPoint", root.transform, new Vector3(0f, top + 0.05f, 0f));

            // Fill states 0/5 .. 5/5
            var fillRoot = BuildUtil.Go("FillStates", root.transform);
            var states = new GameObject[Capacity + 1];
            for (int i = 0; i <= Capacity; i++)
            {
                var prefab = FillPrefab(i);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, fillRoot.transform);
                inst.name = $"Fill_{i}of{Capacity}";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.SetActive(i == 0);
                states[i] = inst;
            }

            var label = CountLabel(root.transform);

            var bin = root.GetComponent<TrashBin>();
            if (bin == null) bin = root.AddComponent<TrashBin>();
            BuildUtil.Set(catchZone, "owner", (MonoBehaviour)bin);
            BuildUtil.Set(bin, "capacity", Capacity);
            BuildUtil.Set(bin, "mouthPoint", mouth.transform);
            BuildUtil.Set(bin, "fillStates", states);
            BuildUtil.Set(bin, "countLabel", (TMP_Text)label);
            BuildUtil.Set(bin, "holdOffset", new Vector3(-0.2f, -0.36f, 0.35f));
            BuildUtil.Set(bin, "holdEuler", new Vector3(10f, 0f, 0f));
            BuildUtil.Set(bin, "interactionRange", 2.6f);
            BuildUtil.Set(bin, "highlightRenderers", new Renderer[] { bodyRenderer });
            BuildUtil.SetStatic(root, false);
        }

        /// <summary>"2/5" sticker on the side of the bin that faces the room (local -Z).</summary>
        static TextMeshPro CountLabel(Transform parent)
        {
            const float y = 0.2f;
            float r = RBottom + (RTop - RBottom) * (y / H) + 0.004f;
            var go = BuildUtil.Go("CountLabel", parent, new Vector3(0f, y, -r));
            float slope = RTop - RBottom;
            var forward = new Vector3(0f, slope, H).normalized;  // into the wall
            var up = new Vector3(0f, H, -slope).normalized;      // along the tapered wall
            go.transform.localRotation = Quaternion.LookRotation(forward, up);

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = BuildUtil.Load<TMP_FontAsset>("Assets/UI/Fonts/KenneyFuture SDF.asset");
            tmp.text = $"0/{Capacity}";
            tmp.fontSize = 0.55f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = BuildUtil.Hex("#FFD54A");
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(0.2f, 0.12f);
            return tmp;
        }

        // ---------------------------------------------------------------- fill states
        struct Piece
        {
            public string model;    // null = crumpled paper ball
            public Vector3 pos;
            public Vector3 euler;
            public float size;
            public Piece(string model, Vector3 pos, Vector3 euler, float size) { this.model = model; this.pos = pos; this.euler = euler; this.size = size; }
        }

        // Each entry is what one more piece of trash adds; fill state N shows the first N entries (cumulative).
        static readonly Piece[][] Layers =
        {
            new[] { new Piece(null, new Vector3(-0.035f, 0.045f, 0.025f), new Vector3(20, 40, 10), 0.085f),
                    new Piece(Food + "soda-can-crushed.fbx", new Vector3(0.04f, 0.04f, -0.03f), new Vector3(80, 30, 0), 0.1f) },
            new[] { new Piece(Food + "candy-bar-wrapper.fbx", new Vector3(0f, 0.11f, 0.01f), new Vector3(15, 40, 25), 0.13f),
                    new Piece(null, new Vector3(0.05f, 0.12f, 0.04f), new Vector3(60, 10, 30), 0.08f) },
            new[] { new Piece(Food + "fries-empty.fbx", new Vector3(-0.03f, 0.18f, -0.02f), new Vector3(20, 0, 15), 0.12f),
                    new Piece(null, new Vector3(0.05f, 0.19f, 0.035f), new Vector3(5, 70, 40), 0.085f) },
            new[] { new Piece(Food + "bag-flat.fbx", new Vector3(0.01f, 0.255f, 0.02f), new Vector3(25, 70, 10), 0.14f),
                    new Piece(null, new Vector3(-0.05f, 0.26f, -0.035f), new Vector3(30, 20, 80), 0.08f) },
            new[] { new Piece(Food + "cup-coffee.fbx", new Vector3(0.03f, 0.345f, -0.02f), new Vector3(35, 0, -20), 0.13f),
                    new Piece(null, new Vector3(-0.045f, 0.35f, 0.04f), new Vector3(10, 50, 20), 0.085f),
                    new Piece(null, new Vector3(0.0f, 0.39f, 0.02f), new Vector3(70, 30, 0), 0.08f) },
        };

        static GameObject FillPrefab(int level)
        {
            var root = new GameObject($"BinFill_{level}");
            var paper = BuildUtil.Load<Material>(AssetSetup.MatDir + "/PaperBall.mat");
            for (int l = 0; l < level && l < Layers.Length; l++)
                foreach (var p in Layers[l])
                {
                    if (p.model == null) PaperBall(root.transform, p, paper);
                    else FitModel(root.transform, p);
                }
            BuildUtil.SetStatic(root, false);
            return UIKit.SavePrefab(root, $"{FillDir}/BinFill_{level}.prefab");
        }

        static void PaperBall(Transform parent, Piece p, Material mat)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.name = "PaperBall";
            ball.transform.SetParent(parent, false);
            ball.transform.localPosition = p.pos;
            ball.transform.localRotation = Quaternion.Euler(p.euler);
            ball.transform.localScale = new Vector3(p.size, p.size * 0.86f, p.size * 0.93f); // a bit crumpled
            ball.GetComponent<Renderer>().sharedMaterial = mat;
        }

        /// <summary>Place a model so its largest dimension equals 'size', centred on 'pos'.</summary>
        static void FitModel(Transform parent, Piece p)
        {
            var wrapper = BuildUtil.Go(System.IO.Path.GetFileNameWithoutExtension(p.model), parent);
            wrapper.transform.localRotation = Quaternion.Euler(p.euler);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(BuildUtil.Load<GameObject>(p.model), wrapper.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            WrapperModels.Apply(inst); // empty wrappers: no chocolate sticking out
            var b = BuildUtil.LocalBounds(wrapper.transform, inst);
            float max = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (max > 0.0001f) inst.transform.localScale = inst.transform.localScale * (p.size / max);
            b = BuildUtil.LocalBounds(wrapper.transform, inst);
            inst.transform.localPosition -= b.center;
            wrapper.transform.localPosition = p.pos;
        }

        // ---------------------------------------------------------------- mesh
        static Mesh BinMesh()
        {
            BuildUtil.EnsureFolder(System.IO.Path.GetDirectoryName(MeshPath).Replace('\\', '/'));
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            bool create = mesh == null;
            if (create) mesh = new Mesh { name = "OpenTrashBin" };
            mesh.Clear();

            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var outer = new List<int>();
            var inner = new List<int>();
            float rimBottom = H - RimH * 0.5f, rimTop = H + RimH * 0.5f;

            // outside
            Band(v, uv, outer, RBottom, 0f, RTop, rimBottom, false);                 // outer wall
            Band(v, uv, outer, RTop, rimBottom, RTop + Lip, rimBottom, false);        // rim underside (faces down)
            Band(v, uv, outer, RTop + Lip, rimBottom, RTop + Lip, rimTop, false);     // rim outer band
            Band(v, uv, outer, RTop - Wall, rimTop, RTop + Lip, rimTop, true);        // rim top (faces up)
            Disc(v, uv, outer, RBottom, 0f, false);                                   // underside
            // inside
            Band(v, uv, inner, RBottom - Wall, Wall, RTop - Wall, rimTop, true);      // inner wall (faces inward)
            Disc(v, uv, inner, RBottom - Wall, Wall, true);                           // floor

            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(outer, 0);
            mesh.SetTriangles(inner, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            if (create) AssetDatabase.CreateAsset(mesh, MeshPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>
        /// Ring strip from (r0, y0) to (r1, y1) all the way round. Default winding faces outward/down;
        /// 'flip' faces inward/up.
        /// </summary>
        static void Band(List<Vector3> v, List<Vector2> uv, List<int> tris, float r0, float y0, float r1, float y1, bool flip)
        {
            int start = v.Count;
            for (int i = 0; i <= Segments; i++)
            {
                float a = i / (float)Segments * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                v.Add(new Vector3(c * r0, y0, s * r0));
                v.Add(new Vector3(c * r1, y1, s * r1));
                uv.Add(new Vector2(i / (float)Segments, 0f));
                uv.Add(new Vector2(i / (float)Segments, 1f));
            }
            for (int i = 0; i < Segments; i++)
            {
                int a = start + i * 2, b = a + 1, c = a + 2, d = a + 3;
                if (!flip) { tris.Add(a); tris.Add(b); tris.Add(d); tris.Add(a); tris.Add(d); tris.Add(c); }
                else { tris.Add(a); tris.Add(d); tris.Add(b); tris.Add(a); tris.Add(c); tris.Add(d); }
            }
        }

        static void Disc(List<Vector3> v, List<Vector2> uv, List<int> tris, float r, float y, bool faceUp)
        {
            int center = v.Count;
            v.Add(new Vector3(0f, y, 0f));
            uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i <= Segments; i++)
            {
                float a = i / (float)Segments * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                uv.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }
            for (int i = 0; i < Segments; i++)
            {
                int p = center + 1 + i, q = p + 1;
                if (faceUp) { tris.Add(center); tris.Add(q); tris.Add(p); }
                else { tris.Add(center); tris.Add(p); tris.Add(q); }
            }
        }

        static Material Mat(string name, Color color, float smoothness)
        {
            BuildUtil.EnsureFolder(AssetSetup.MatDir);
            string path = $"{AssetSetup.MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
