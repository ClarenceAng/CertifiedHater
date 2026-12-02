using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CertifiedHater.EditorTools
{
    /// <summary>Shared helpers for the one-time project builder (asset creation, reflection wiring, model placement).</summary>
    public static class BuildUtil
    {
        // ---------------------------------------------------------------- folders / assets
        public static void EnsureFolder(string path)
        {
            path = path.Replace("\\", "/").TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Create or overwrite a ScriptableObject asset in place (keeps GUID so references survive rebuilds).</summary>
        public static T CreateOrReplaceSO<T>(string path) where T : ScriptableObject
        {
            EnsureFolder(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var so = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(so, path);
            return so;
        }

        public static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) throw new Exception("Missing asset: " + path);
            return a;
        }

        public static T LoadOptional<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        // ---------------------------------------------------------------- reflection wiring
        /// <summary>Assign a (possibly private [SerializeField]) field by name. Throws if the field does not exist.</summary>
        public static void Set(Object target, string field, object value)
        {
            if (target == null) throw new ArgumentNullException(nameof(target), "Set " + field);
            var type = target.GetType();
            FieldInfo fi = null;
            while (type != null && fi == null)
            {
                fi = type.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                type = type.BaseType;
            }
            if (fi == null) throw new Exception($"Field '{field}' not found on {target.GetType().Name}");
            fi.SetValue(target, value);
            EditorUtility.SetDirty(target);
        }

        // ---------------------------------------------------------------- hierarchy
        public static GameObject Go(string name, Transform parent, Vector3 localPos = default, Vector3 euler = default)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = euler;
            return go;
        }

        public static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        public static Transform Need(Transform root, string name)
        {
            var t = FindDeep(root, name);
            if (t == null) throw new Exception($"Child '{name}' not found under {root.name}");
            return t;
        }

        // ---------------------------------------------------------------- models
        /// <summary>
        /// Place an imported model so that the wrapper's origin is the bottom-centre of the model.
        /// Kenney models face local -Z; 'facing' is the world direction the model's front should point.
        /// </summary>
        public static GameObject PlaceModel(string modelPath, string name, Transform parent, Vector3 bottomCenter, Vector3 facing, float scale)
        {
            var model = Load<GameObject>(modelPath);
            var wrapper = new GameObject(name);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = bottomCenter;
            wrapper.transform.localRotation = facing == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(-facing.normalized, Vector3.up);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, wrapper.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            // Multiply (not replace): some FBX roots carry their own import scale.
            inst.transform.localScale = inst.transform.localScale * scale;

            var b = LocalBounds(wrapper.transform, inst);
            inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            SetStatic(inst, true);
            return wrapper;
        }

        /// <summary>Bounds of all renderers under 'of', expressed in 'space' local coordinates.</summary>
        public static Bounds LocalBounds(Transform space, GameObject of)
        {
            bool init = false;
            var b = new Bounds();
            foreach (var r in of.GetComponentsInChildren<Renderer>())
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var m = space.worldToLocalMatrix * r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    if (!init) { b = new Bounds(p, Vector3.zero); init = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        public static BoxCollider AddBoxFromBounds(GameObject go, float shrink = 0f, float minSize = 0.04f)
        {
            var b = LocalBounds(go.transform, go);
            var col = go.AddComponent<BoxCollider>();
            col.center = b.center;
            var s = b.size - Vector3.one * shrink;
            col.size = new Vector3(Mathf.Max(minSize, s.x), Mathf.Max(minSize, s.y), Mathf.Max(minSize, s.z));
            return col;
        }

        public static void SetStatic(GameObject go, bool on)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                t.gameObject.isStatic = on;
        }

        public static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
        }

        /// <summary>Replace materials by name on every renderer under root (e.g. "_defaultMat" -> wall paint).</summary>
        public static void RemapMaterial(GameObject root, string materialName, Material replacement)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name == materialName)
                    {
                        mats[i] = replacement;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        public static void SetAllMaterials(GameObject root, Material m)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c);
            return c;
        }
    }
}
