using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CertifiedHater.EditorTools
{
    /// <summary>
    /// Builds the bedroom environment prefab from Kenney models: walls, window, furniture, desk setup,
    /// lights, posters, bins, anchors and spawn points. Saved as Assets/Prefabs/Environment/Bedroom.prefab.
    /// </summary>
    public static class RoomBuilder
    {
        const string Furn = "Assets/Art/Models/Furniture/";
        const string Food = "Assets/Art/Models/Food/";
        const float S = 0.19f;          // Kenney furniture kit -> metres
        const float Half = 2.85f;       // interior half-extent (5.7 m room)
        const float Height = 2.45f;
        const float DeskTop = 0.73f;
        const int TempLayer = 31;

        public const string PrefabPath = "Assets/Prefabs/Environment/Bedroom.prefab";
        public static GameObject Prefab;

        static Transform root;
        static readonly List<GameObject> ghosts = new List<GameObject>();

        public static void Build()
        {
            var go = new GameObject("Bedroom");
            root = go.transform;
            ghosts.Clear();

            var structure = BuildUtil.Go("Structure", root).transform;
            var furniture = BuildUtil.Go("Furniture", root).transform;
            var desk = BuildUtil.Go("DeskSetup", root).transform;
            var deco = BuildUtil.Go("Decor", root).transform;
            var lights = BuildUtil.Go("Lights", root).transform;
            var outside = BuildUtil.Go("Outside", root).transform;
            var interact = BuildUtil.Go("Interactables", root).transform;
            var anchors = BuildUtil.Go("Anchors", root).transform;
            var spawns = BuildUtil.Go("SpawnPoints", root).transform;
            var audio = BuildUtil.Go("Ambience", root).transform;

            BuildStructure(structure, outside);
            BuildFurniture(furniture, deco, interact);
            BuildDesk(desk, interact, anchors, lights, audio);
            BuildLights(lights);
            BuildPosters(deco, interact);
            BuildBins(interact);
            BuildSpawnPoints(spawns);
            BuildFlavor(interact);

            foreach (var g in ghosts) Object.DestroyImmediate(g);
            ghosts.Clear();

            Prefab = UIKit.SavePrefab(go, PrefabPath);
        }

        // ---------------------------------------------------------------- helpers
        static GameObject Model(string file, string name, Transform parent, Vector3 pos, Vector3 facing, float scale = S, bool collider = true, bool ghost = true)
        {
            var w = BuildUtil.PlaceModel(file, name, parent, pos, facing, scale);
            if (collider) BuildUtil.AddBoxFromBounds(w, 0f);
            if (ghost) AddGhost(w);
            return w;
        }

        /// <summary>Temporary mesh colliders used only for builder raycasts (shelf / mattress heights).</summary>
        static void AddGhost(GameObject w)
        {
            foreach (var mf in w.GetComponentsInChildren<MeshFilter>())
            {
                var g = new GameObject("Ghost");
                g.layer = TempLayer;
                g.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
                g.transform.localScale = mf.transform.lossyScale;
                g.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                ghosts.Add(g);
            }
        }

        static float SurfaceY(float x, float z, float fromY)
        {
            Physics.SyncTransforms();
            if (Physics.Raycast(new Vector3(x, fromY, z), Vector3.down, out var hit, 5f, 1 << TempLayer, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return 0f;
        }

        static List<float> ShelfHeights(float x, float z, float top)
        {
            var list = new List<float>();
            float y = top + 0.1f;
            Physics.SyncTransforms();
            for (int i = 0; i < 8; i++)
            {
                if (!Physics.Raycast(new Vector3(x, y, z), Vector3.down, out var hit, 3f, 1 << TempLayer)) break;
                if (hit.point.y < 0.05f) break;
                list.Add(hit.point.y);
                y = hit.point.y - 0.06f;
            }
            return list;
        }

        static GameObject Quad(string name, Transform parent, Vector3 pos, Vector3 facing, Vector2 size, Material mat, bool shadows = false)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.LookRotation(-facing);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return q;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool collider = true)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            c.transform.localScale = size;
            c.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(c.GetComponent<Collider>());
            return c;
        }

        // ---------------------------------------------------------------- structure
        static void BuildStructure(Transform parent, Transform outside)
        {
            // floor
            for (int ix = -1; ix <= 1; ix++)
                for (int iz = -1; iz <= 1; iz++)
                    Model(Furn + "floorFull.fbx", $"Floor_{ix}_{iz}", parent, new Vector3(ix * 1.9f, -0.095f, iz * 1.9f), Vector3.zero, S, false, false);
            var floorCol = BuildUtil.Go("FloorCollider", parent, new Vector3(0, -0.25f, 0));
            floorCol.AddComponent<BoxCollider>().size = new Vector3(6.4f, 0.5f, 6.4f);

            // ceiling
            var ceiling = Box("Ceiling", parent, new Vector3(0, Height + 0.05f, 0), new Vector3(6.1f, 0.1f, 6.1f), AssetSetup.Ceiling);
            ceiling.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;

            float w = Half + 0.05f;
            // north: window near the desk
            Wall(Furn + "wallWindow.fbx", "Wall_N_Window", parent, new Vector3(-1.9f, 0, w), Vector3.back, AssetSetup.WallPaint);
            Wall(Furn + "wall.fbx", "Wall_N_Mid", parent, new Vector3(0, 0, w), Vector3.back, AssetSetup.WallPaint);
            Wall(Furn + "wall.fbx", "Wall_N_East", parent, new Vector3(1.9f, 0, w), Vector3.back, AssetSetup.WallPaint);
            // south: door
            Wall(Furn + "wall.fbx", "Wall_S_West", parent, new Vector3(-1.9f, 0, -w), Vector3.forward, AssetSetup.WallPaint);
            Wall(Furn + "wall.fbx", "Wall_S_Mid", parent, new Vector3(0, 0, -w), Vector3.forward, AssetSetup.WallPaint);
            Wall(Furn + "wallDoorway.fbx", "Wall_S_Door", parent, new Vector3(1.9f, 0, -w), Vector3.forward, AssetSetup.WallPaint);
            // west: desk wall (accent colour)
            for (int i = -1; i <= 1; i++)
                Wall(Furn + "wall.fbx", "Wall_W_" + i, parent, new Vector3(-w, 0, i * 1.9f), Vector3.right, AssetSetup.AccentWall);
            // east: bed wall
            for (int i = -1; i <= 1; i++)
                Wall(Furn + "wall.fbx", "Wall_E_" + i, parent, new Vector3(w, 0, i * 1.9f), Vector3.left, AssetSetup.WallPaint);
            // corner posts hide tile seams
            foreach (var c in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(-1, -1) })
                Box("Corner", parent, new Vector3(c.x * (Half + 0.04f), Height / 2f, c.y * (Half + 0.04f)), new Vector3(0.16f, Height, 0.16f), c.x < 0 ? AssetSetup.AccentWall : AssetSetup.WallPaint);

            // outside the window: sky + skyline
            Quad("Sky", outside, new Vector3(-1.9f, 1.4f, Half + 1.4f), Vector3.back, new Vector2(6f, 4f), AssetSetup.SkyMat);
            Quad("Skyline", outside, new Vector3(-1.9f, 0.95f, Half + 1.2f), Vector3.back, new Vector2(4.2f, 2.1f), AssetSetup.SkylineMat);
        }

        static void Wall(string model, string name, Transform parent, Vector3 pos, Vector3 facing, Material paint)
        {
            var wall = Model(model, name, parent, pos, facing, S, true, false);
            BuildUtil.RemapMaterial(wall, "_defaultMat", paint);
            BuildUtil.RemapMaterial(wall, "metalDark", AssetSetup.Exterior);
            BuildUtil.RemapMaterial(wall, "glass", AssetSetup.WindowGlass);
            foreach (var r in wall.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterials.Length == 1 && r.sharedMaterial == AssetSetup.WindowGlass) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------------------------------------------------------------- furniture
        static void BuildFurniture(Transform parent, Transform deco, Transform interact)
        {
            // bed against the east wall, head at the north wall
            var bed = Model(Furn + "bedSingle.fbx", "Bed", interact, new Vector3(Half - 0.56f, 0, Half - 1.1f), Vector3.back);
            var bedI = bed.AddComponent<BedInteractable>();
            BuildUtil.Set(bedI, "promptText", "Sleep (end the day)");
            BuildUtil.Set(bedI, "interactionRange", 2.6f);

            Model(Furn + "cabinetBedDrawer.fbx", "Nightstand", parent, new Vector3(1.45f, 0, Half - 0.27f), Vector3.back);
            Model(Furn + "bookcaseOpen.fbx", "Bookcase", parent, new Vector3(0.15f, 0, Half - 0.26f), Vector3.back);
            Model(Furn + "rugRectangle.fbx", "Rug", parent, new Vector3(0.35f, 0.002f, -0.35f), Vector3.back, S, false, false);
            Model(Furn + "lampRoundFloor.fbx", "FloorLamp", parent, new Vector3(Half - 0.3f, 0, 0.25f), Vector3.left);
            Model(Furn + "cardboardBoxClosed.fbx", "Box_A", deco, new Vector3(-Half + 0.25f, 0, -Half + 0.25f), Vector3.forward);
            Model(Furn + "cardboardBoxClosed.fbx", "Box_B", deco, new Vector3(-Half + 0.27f, 0.535f, -Half + 0.27f), new Vector3(0.3f, 0, 1f));
            Model(Furn + "cardboardBoxOpen.fbx", "Box_Open", deco, new Vector3(-Half + 0.8f, 0, -Half + 0.25f), Vector3.forward);
            Model(Furn + "pottedPlant.fbx", "Plant", deco, new Vector3(-0.6f, 0, Half - 0.28f), Vector3.back, 0.15f);

            var fan = Model(Furn + "ceilingFan.fbx", "CeilingFan", deco, new Vector3(0.2f, Height - 0.26f, -0.2f), Vector3.back, S, false, false);
            BuildUtil.SetStatic(fan, false);
            var spin = fan.transform.GetChild(0).gameObject.AddComponent<Spinner>(); // rotate around the model's own hub
            BuildUtil.Set(spin, "degreesPerSecond", new Vector3(0, 140f, 0));

            // bulbs glow with the lamp state
            foreach (var n in new[] { "FloorLamp", "CeilingFan" })
            {
                var t = BuildUtil.FindDeep(root, n);
                if (t != null) BuildUtil.RemapMaterial(t.gameObject, "lamp", AssetSetup.LampBulb);
            }

            // stuff on the shelves (heights found by raycast)
            var shelves = ShelfHeights(0.15f, Half - 0.26f, 1.9f);
            string[] shelfItems = { "books.fbx", "plantSmall2.fbx", "books.fbx", "radio.fbx" };
            for (int i = 0; i < shelves.Count && i < shelfItems.Length; i++)
            {
                float scale = shelfItems[i].StartsWith("radio") ? 0.09f : S;
                Model(Furn + shelfItems[i], "Shelf_" + i, deco, new Vector3(0.15f + (i % 2 == 0 ? -0.1f : 0.1f), shelves[i], Half - 0.28f), Vector3.back, scale, false, false);
            }
            // nightstand top
            float standTop = SurfaceY(1.45f, Half - 0.27f, 2f);
            Model(Furn + "plantSmall1.fbx", "Nightstand_Plant", deco, new Vector3(1.38f, standTop, Half - 0.3f), Vector3.back, S, false, false);
            Model(Food + "mug.fbx", "Nightstand_Mug", deco, new Vector3(1.58f, standTop, Half - 0.25f), Vector3.left, 0.3f, false, false);

            // plush on the bed
            float bedTop = SurfaceY(Half - 0.45f, Half - 0.75f, 2f);
            Model(Furn + "bear.fbx", "Plush", deco, new Vector3(Half - 0.4f, bedTop, Half - 0.65f), new Vector3(-1, 0, -1), 0.07f, false, false);
        }

        // ---------------------------------------------------------------- desk
        static void BuildDesk(Transform parent, Transform interact, Transform anchors, Transform lights, Transform audio)
        {
            float deskX = -Half + 0.39f;
            Model(Furn + "desk.fbx", "Desk", parent, new Vector3(deskX, 0, 0.3f), Vector3.right);

            // monitor = computer interactable
            var monitor = Model(Furn + "computerScreen.fbx", "Monitor", interact, new Vector3(-Half + 0.23f, DeskTop, 0.3f), Vector3.right);
            var comp = monitor.AddComponent<ComputerInteractable>();
            BuildUtil.Set(comp, "promptText", "Use computer");
            BuildUtil.Set(comp, "interactionRange", 2.8f);
            BuildMonitorScreen(monitor, anchors, lights);

            Model(Furn + "computerKeyboard.fbx", "Keyboard", parent, new Vector3(-2.3f, DeskTop, 0.3f), Vector3.right, S, false, false);
            Model(Furn + "computerMouse.fbx", "Mouse", parent, new Vector3(-2.28f, DeskTop, 0.68f), Vector3.right, S, false, false);
            Model(Furn + "speakerSmall.fbx", "Speaker", parent, new Vector3(-2.68f, DeskTop, 0.86f), new Vector3(1, 0, -0.3f), 0.11f, true, false);
            var lamp = Model(Furn + "lampSquareTable.fbx", "DeskLamp", parent, new Vector3(-2.7f, DeskTop, -0.3f), new Vector3(1, 0, 0.4f), 0.17f, true, false);
            BuildUtil.RemapMaterial(lamp, "lamp", AssetSetup.LampBulb);

            // PC tower under the desk with RGB strip
            var tower = Box("PC_Tower", parent, new Vector3(-2.55f, 0.23f, 0.82f), new Vector3(0.21f, 0.46f, 0.44f), AssetSetup.TowerBody);
            Box("PC_LED", tower.transform, new Vector3(0.51f, 0.05f, 0f), new Vector3(0.04f, 0.75f, 0.06f), AssetSetup.TowerLed, false);
            Box("PC_LED2", tower.transform, new Vector3(0.51f, 0.42f, 0.3f), new Vector3(0.04f, 0.05f, 0.25f), AssetSetup.TowerLed, false);
            var fanSrc = BuildUtil.Go("ComputerFan", audio, new Vector3(-2.5f, 0.3f, 0.82f));
            AmbientSource(fanSrc, "Assets/Audio/Ambience/ComputerFan.ogg", 0.18f, 3.5f);

            // chair = sit interactable
            var chair = Model(Furn + "chairDesk.fbx", "Chair", interact, new Vector3(-1.62f, 0, 0.3f), Vector3.left);
            var ci = chair.AddComponent<ChairInteractable>();
            BuildUtil.Set(ci, "promptText", "Sit down");
            BuildUtil.Set(ci, "interactionRange", 2.4f);

            var seat = BuildUtil.Go("SeatAnchor", anchors, new Vector3(-1.66f, 1.12f, 0.3f));
            seat.transform.rotation = Quaternion.LookRotation(Vector3.left);
            BuildUtil.Go("StandAnchor", anchors, new Vector3(-0.95f, 0f, 0.3f));
            var start = BuildUtil.Go("PlayerStart", anchors, new Vector3(0.6f, 0f, -0.7f));
            start.transform.rotation = Quaternion.LookRotation(new Vector3(-1, 0, 0.35f));
            var menuCam = BuildUtil.Go("MenuCamera", anchors, new Vector3(1.75f, 1.55f, -2.0f));
            menuCam.transform.rotation = Quaternion.LookRotation(new Vector3(-2.35f, 0.95f, 0.45f) - menuCam.transform.position);
        }

        static void BuildMonitorScreen(GameObject monitor, Transform anchors, Transform lights)
        {
            // Measure the (tilted) screen panel by raycasting the monitor mesh from the front.
            // Wrapper local space: the screen faces -Z.
            var w = monitor.transform;
            var b = BuildUtil.LocalBounds(w, monitor);
            Physics.SyncTransforms();
            int mask = 1 << TempLayer;
            float x0 = b.center.x;
            var samples = new List<Vector2>(); // (y, z)
            for (float y = b.min.y + 0.03f; y <= b.max.y; y += 0.004f)
            {
                var origin = w.TransformPoint(new Vector3(x0, y, b.min.z - 0.4f));
                if (Physics.Raycast(origin, w.forward, out var hit, 1.2f, mask))
                    samples.Add(new Vector2(y, w.InverseTransformPoint(hit.point).z));
            }
            // Walk down from the top while the surface stays continuous: that is the panel face.
            int top = samples.Count - 1, bottom = top;
            while (bottom > 0 && Mathf.Abs(samples[bottom - 1].y - samples[bottom].y) < 0.006f && Mathf.Abs(samples[bottom - 1].x - samples[bottom].x) < 0.006f) bottom--;
            // least squares z = a + k*y
            double sy = 0, sz = 0, syy = 0, syz = 0; int n = 0;
            for (int i = bottom; i <= top; i++) { var v = samples[i]; sy += v.x; sz += v.y; syy += v.x * v.x; syz += v.x * v.y; n++; }
            float k = n > 1 ? (float)((n * syz - sy * sz) / System.Math.Max(1e-9, n * syy - sy * sy)) : 0f;
            float a0 = n > 0 ? (float)((sz - k * sy) / n) : b.min.z;
            float yBot = samples.Count > 0 ? samples[bottom].x : b.min.y;
            float yTop = samples.Count > 0 ? samples[top].x : b.max.y;
            float cy = (yBot + yTop) / 2f;
            float cz = a0 + k * cy;
            // panel width at mid-height
            float xMin = float.MaxValue, xMax = float.MinValue;
            for (float x = b.min.x; x <= b.max.x; x += 0.004f)
            {
                var origin = w.TransformPoint(new Vector3(x, cy, b.min.z - 0.4f));
                if (Physics.Raycast(origin, w.forward, out var hit, 1.2f, mask) && Mathf.Abs(w.InverseTransformPoint(hit.point).z - cz) < 0.02f)
                { xMin = Mathf.Min(xMin, x); xMax = Mathf.Max(xMax, x); }
            }
            if (xMin > xMax) { xMin = b.min.x; xMax = b.max.x; }
            float tilt = Mathf.Atan(k) * Mathf.Rad2Deg;           // +tilt: top leans back
            var panelRot = Quaternion.Euler(tilt, 0f, 0f);
            var normal = panelRot * Vector3.back;                  // points out of the screen
            var center = new Vector3((xMin + xMax) / 2f, cy, cz);
            float height = (yTop - yBot) / Mathf.Cos(tilt * Mathf.Deg2Rad);
            var size = new Vector2((xMax - xMin) * 0.9f, height * 0.86f);
            Debug.Log($"[CertifiedHater] Monitor panel: tilt {tilt:0.0} deg, size {size}, centre {center}");

            var glow = Quad("ScreenGlow", w, center + normal * 0.003f, Vector3.back, size, AssetSetup.MonitorGlow);
            glow.transform.localRotation = panelRot;

            // World-space canvas showing the review from across the room
            var canvasGo = new GameObject("ScreenCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(w, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var crt = (RectTransform)canvasGo.transform;
            crt.sizeDelta = new Vector2(size.x * 1000f, size.y * 1000f);
            crt.localScale = Vector3.one * 0.001f;
            crt.localPosition = center + normal * 0.007f;
            crt.localRotation = panelRot;
            var group = canvasGo.AddComponent<CanvasGroup>();
            var bg = UIKit.Img(crt, "Bg", new Color(0.05f, 0.06f, 0.1f, 0.92f));
            UIKit.Stretch(bg.rectTransform);
            var bar = UIKit.Img(crt, "TopBar", UIKit.Accent);
            UIKit.TopStrip(bar.rectTransform, 0, 44);
            var header = UIKit.Text(crt, "Header", "MySmallAnimeList", 28, Color.white, TextAlignmentOptions.Left, true);
            UIKit.TopStrip(header.rectTransform, 6, 36, 14, 14);
            header.textWrappingMode = TextWrappingModes.NoWrap;
            header.overflowMode = TextOverflowModes.Ellipsis;
            var body = UIKit.Text(crt, "Body", "", 24, UIKit.TextCol, TextAlignmentOptions.BottomLeft);
            UIKit.Stretch(body.rectTransform, 16, 56, 16, 40);
            body.overflowMode = TextOverflowModes.Truncate;
            var pbg = UIKit.Img(crt, "ProgressBg", UIKit.Panel2);
            UIKit.BottomStrip(pbg.rectTransform, 12, 14, 16, 16);
            var pfill = UIKit.Img(pbg.transform, "Fill", UIKit.Accent);
            pfill.rectTransform.anchorMin = Vector2.zero;
            pfill.rectTransform.anchorMax = new Vector2(0.3f, 1);
            pfill.rectTransform.offsetMin = Vector2.zero;
            pfill.rectTransform.offsetMax = Vector2.zero;
            var disp = canvasGo.AddComponent<MonitorScreenDisplay>();
            BuildUtil.Set(disp, "headerText", (TMP_Text)header);
            BuildUtil.Set(disp, "bodyText", (TMP_Text)body);
            BuildUtil.Set(disp, "progressFill", pfill.rectTransform);
            BuildUtil.Set(disp, "group", group);

            // Camera pose used when "on the computer"
            var view = BuildUtil.Go("ComputerViewAnchor", anchors);
            view.transform.position = w.TransformPoint(center + normal * 0.42f);
            view.transform.rotation = w.rotation * Quaternion.LookRotation(-normal, Vector3.up);

            // Monitor glow light
            var lightGo = BuildUtil.Go("MonitorLight", lights);
            lightGo.transform.position = w.TransformPoint(center + normal * 0.3f + Vector3.down * 0.05f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.45f, 0.62f, 1f);
            l.range = 2.6f;
            l.intensity = 0.4f;
            l.shadows = LightShadows.None;
        }

        // ---------------------------------------------------------------- lights
        static void BuildLights(Transform lights)
        {
            var ceiling = BuildUtil.Go("CeilingLight", lights, new Vector3(0.2f, Height - 0.4f, -0.2f));
            var cl = ceiling.AddComponent<Light>();
            cl.type = LightType.Point;
            cl.color = new Color(1f, 0.86f, 0.68f);
            cl.range = 7.5f;
            cl.intensity = 2.2f;
            cl.shadows = LightShadows.Soft;
            cl.shadowStrength = 0.7f;

            var desk = BuildUtil.Go("DeskLampLight", lights, new Vector3(-2.66f, 1.25f, -0.28f));
            var dl = desk.AddComponent<Light>();
            dl.type = LightType.Point;
            dl.color = new Color(1f, 0.72f, 0.45f);
            dl.range = 2.2f;
            dl.intensity = 0.35f;
            dl.shadows = LightShadows.None;

            var floor = BuildUtil.Go("FloorLampLight", lights, new Vector3(Half - 0.3f, 1.5f, 0.25f));
            var fl = floor.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1f, 0.5f, 0.8f);
            fl.range = 3f;
            fl.intensity = 0.9f;
            fl.shadows = LightShadows.None;
        }

        // ---------------------------------------------------------------- posters
        static void BuildPosters(Transform deco, Transform interact)
        {
            Poster("Poster_EternalWaifu", AssetSetup.Poster1, new Vector3(-Half + 0.015f, 1.72f, 0.3f), Vector3.right, interact,
                new[] { "Eternal Waifu poster. You've never played it. You hate it anyway.", "She is watching you type. She is disappointed." });
            Poster("Poster_ShonenClash", AssetSetup.Poster2, new Vector3(Half - 0.015f, 1.55f, Half - 1.1f), Vector3.left, interact,
                new[] { "BELIEVE IN THE ME THAT BELIEVES... in hating this game.", "You bought this poster ironically. Probably." });
            Poster("Poster_IdolPanic", AssetSetup.Poster3, new Vector3(-1.3f, 1.55f, -Half + 0.015f), Vector3.forward, interact,
                new[] { "Signed by all 48 members. Allegedly.", "You review their game 1/10 every year. Tradition." });
            Poster("Poster_MechaPilot", AssetSetup.Poster4, new Vector3(0.95f, 1.6f, Half - 0.015f), Vector3.back, interact,
                new[] { "GET IN THE ROBOT. ...Fine, get in the chair then.", "Relatable protagonist. Also refuses to do his job." });
        }

        static void Poster(string name, Material mat, Vector3 pos, Vector3 facing, Transform parent, string[] lines)
        {
            var holder = BuildUtil.Go(name, parent, pos);
            holder.transform.rotation = Quaternion.LookRotation(-facing);
            var frame = Box("Frame", holder.transform, new Vector3(0, 0, 0.012f), new Vector3(0.56f, 0.77f, 0.02f), AssetSetup.PosterFrame, false);
            frame.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var q = Quad("Art", holder.transform, Vector3.zero, Vector3.back, new Vector2(0.5f, 0.707f), mat);
            q.transform.localRotation = Quaternion.identity;
            var col = holder.AddComponent<BoxCollider>();
            col.size = new Vector3(0.56f, 0.77f, 0.05f);
            var fi = holder.AddComponent<FlavorInteractable>();
            BuildUtil.Set(fi, "promptText", "Admire the poster");
            BuildUtil.Set(fi, "notificationTitle", "WAIFU APPRECIATION");
            BuildUtil.Set(fi, "messages", lines);
            BuildUtil.Set(fi, "reputationReward", 1);
            BuildUtil.Set(fi, "highlightRenderers", new Renderer[] { q.GetComponent<Renderer>() });
        }

        // ---------------------------------------------------------------- bins
        static void BuildBins(Transform interact)
        {
            var small = (GameObject)PrefabUtility.InstantiatePrefab(ItemPrefabBuilder.SmallBin, interact);
            small.name = "TrashBin_Small";
            small.transform.localPosition = new Vector3(-2.45f, 0f, -0.78f);
            small.transform.localRotation = Quaternion.LookRotation(Vector3.left);

            var big = (GameObject)PrefabUtility.InstantiatePrefab(ItemPrefabBuilder.BigBin, interact);
            big.name = "TrashBin_Big";
            big.transform.localPosition = new Vector3(0.55f, 0f, -Half + 0.32f);
            big.transform.localRotation = Quaternion.LookRotation(Vector3.back);
        }

        // ---------------------------------------------------------------- spawn points
        static void BuildSpawnPoints(Transform spawns)
        {
            var desk = BuildUtil.Go("DeskSpawnPoints", spawns).transform;
            Vector2[] deskPts = { new Vector2(-2.2f, -0.27f), new Vector2(-2.44f, -0.1f), new Vector2(-2.18f, 0.9f), new Vector2(-2.42f, 0.8f), new Vector2(-2.17f, -0.02f) };
            for (int i = 0; i < deskPts.Length; i++)
                BuildUtil.Go("DeskPoint_" + i, desk, new Vector3(deskPts[i].x, DeskTop + 0.005f, deskPts[i].y));

            var floor = BuildUtil.Go("FloorSpawnPoints", spawns).transform;
            Vector2[] floorPts = { new Vector2(-1.0f, -1.3f), new Vector2(0.0f, -1.6f), new Vector2(1.2f, -0.9f), new Vector2(-0.4f, 1.5f), new Vector2(0.7f, 0.8f), new Vector2(-1.9f, -1.5f), new Vector2(1.5f, -1.9f), new Vector2(-1.1f, 1.0f) };
            for (int i = 0; i < floorPts.Length; i++)
                BuildUtil.Go("FloorPoint_" + i, floor, new Vector3(floorPts[i].x, 0.01f, floorPts[i].y));
        }

        // ---------------------------------------------------------------- flavour + ambience
        static void BuildFlavor(Transform interact)
        {
            var door = Model(Furn + "doorway.fbx", "Door", interact, new Vector3(1.9f, 0, -Half - 0.02f), Vector3.forward);
            var di = door.AddComponent<FlavorInteractable>();
            BuildUtil.Set(di, "promptText", "Leave the room");
            BuildUtil.Set(di, "notificationTitle", "NICE TRY");
            BuildUtil.Set(di, "messages", new[]
            {
                "The door is locked from the inside. By you. On purpose.",
                "Outside has no Wi-Fi. Absolutely not.",
                "The reviews won't write themselves. Get back to the PC.",
            });

            var window = BuildUtil.Go("WindowLook", interact, new Vector3(-1.9f, 1.35f, Half - 0.02f));
            window.AddComponent<BoxCollider>().size = new Vector3(0.95f, 1.15f, 0.08f);
            var wi = window.AddComponent<FlavorInteractable>();
            BuildUtil.Set(wi, "promptText", "Look outside");
            BuildUtil.Set(wi, "notificationTitle", "THE OUTSIDE");
            BuildUtil.Set(wi, "messages", new[]
            {
                "Grass detected. Disgusting.",
                "People are touching grass out there. Willingly.",
                "The sun is staring at you. Close the curtains.",
            });
            BuildUtil.Set(wi, "highlightRenderers", new Renderer[0]);

            var rain = BuildUtil.Go("OutsideAmbience", root.Find("Ambience"), new Vector3(-1.9f, 1.4f, Half + 0.3f));
            AmbientSource(rain, "Assets/Audio/Ambience/RainLoop.ogg", 0.22f, 9f);
        }

        static void AmbientSource(GameObject go, string clipPath, float volume, float maxDistance)
        {
            var src = go.AddComponent<AudioSource>();
            src.clip = BuildUtil.Load<AudioClip>(clipPath);
            src.loop = true;
            src.playOnAwake = true;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 0.8f;
            src.maxDistance = maxDistance;
            var loop = go.AddComponent<AmbientLoop>();
            BuildUtil.Set(loop, "baseVolume", volume);
        }
    }
}
