using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CertifiedHater.EditorTools
{
    /// <summary>Creates and saves the MainMenu and Bedroom scenes and registers them in Build Settings.</summary>
    public static class SceneBuilder
    {
        public const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        public const string BedroomPath = "Assets/Scenes/Bedroom.unity";

        public static void BuildAll()
        {
            BuildUtil.EnsureFolder("Assets/Scenes");
            BuildBedroom();
            BuildMainMenu();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(BedroomPath, true),
            };
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SampleScene.unity") != null)
                AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
        }

        static void SetupRenderSettings()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.3f, 0.35f);
            RenderSettings.reflectionIntensity = 0.3f;
            RenderSettings.fog = false;
        }

        static GameObject Room()
        {
            var room = (GameObject)PrefabUtility.InstantiatePrefab(RoomBuilder.Prefab);
            room.name = "Bedroom";
            return room;
        }

        static Light Sun()
        {
            var go = new GameObject("Sun");
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.5f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.85f;
            l.color = new Color(1f, 0.95f, 0.85f);
            go.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            return l;
        }

        static void PostProcess()
        {
            var go = new GameObject("PostProcessVolume");
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = AssetSetup.PostProfile;
        }

        static void EventSystemGo()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        static void SetupCamera(Camera cam)
        {
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 60f;
            cam.gameObject.tag = "MainCamera";
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }

        static DayNightController DayNight(Transform room, Light sun, float preview)
        {
            var go = new GameObject("DayNight");
            var dn = go.AddComponent<DayNightController>();
            BuildUtil.Set(dn, "sun", sun);
            BuildUtil.Set(dn, "skyRenderers", new Renderer[] { BuildUtil.Need(room, "Sky").GetComponent<Renderer>() });
            BuildUtil.Set(dn, "skylineRenderers", new Renderer[] { BuildUtil.Need(room, "Skyline").GetComponent<Renderer>() });
            BuildUtil.Set(dn, "ceilingLight", BuildUtil.Need(room, "CeilingLight").GetComponent<Light>());
            BuildUtil.Set(dn, "deskLamp", BuildUtil.Need(room, "DeskLampLight").GetComponent<Light>());
            BuildUtil.Set(dn, "monitorLight", BuildUtil.Need(room, "MonitorLight").GetComponent<Light>());
            var bulbs = new List<Renderer>();
            foreach (var r in room.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                    if (m == AssetSetup.LampBulb) { bulbs.Add(r); break; }
            BuildUtil.Set(dn, "lampBulbRenderers", bulbs.ToArray());
            BuildUtil.Set(dn, "bulbMaterial", AssetSetup.LampBulb);
            BuildUtil.Set(dn, "previewTime", preview);
            return dn;
        }

        // ---------------------------------------------------------------- Bedroom
        static void BuildBedroom()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupRenderSettings();
            var room = Room().transform;
            var sun = Sun();
            PostProcess();
            DayNight(room, sun, 0f);

            // ---- player
            var start = BuildUtil.Need(room, "PlayerStart");
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(start.position, start.rotation);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0, 0.8f, 0);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.02f;
            var pc = player.AddComponent<PlayerController>();
            var inv = player.AddComponent<InventoryManager>();
            var im = player.AddComponent<InteractionManager>();
            var camRoot = BuildUtil.Go("CameraRoot", player.transform, new Vector3(0, 1.4f, 0));
            var camGo = BuildUtil.Go("PlayerCamera", camRoot.transform);
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            SetupCamera(cam);
            var hold = BuildUtil.Go("HoldPoint", camGo.transform, new Vector3(0.24f, -0.22f, 0.5f));
            var mouth = BuildUtil.Go("MouthPoint", camGo.transform, new Vector3(0f, -0.1f, 0.24f));
            BuildUtil.SetLayer(player, AssetSetup.PlayerLayer);

            BuildUtil.Set(pc, "cameraRoot", camRoot.transform);
            BuildUtil.Set(pc, "playerCamera", cam);
            BuildUtil.Set(pc, "seatAnchor", BuildUtil.Need(room, "SeatAnchor"));
            BuildUtil.Set(pc, "standAnchor", BuildUtil.Need(room, "StandAnchor"));
            BuildUtil.Set(pc, "computerViewAnchor", BuildUtil.Need(room, "ComputerViewAnchor"));
            BuildUtil.Set(inv, "holdPoint", hold.transform);
            BuildUtil.Set(inv, "mouthPoint", mouth.transform);
            BuildUtil.Set(im, "rayCamera", cam);
            BuildUtil.Set(im, "interactionMask", (LayerMask)~((1 << AssetSetup.PlayerLayer) | (1 << 2)));

            // ---- systems
            var systems = new GameObject("Systems");
            var gm = systems.AddComponent<GameManager>();
            var tm = systems.AddComponent<TimeManager>();
            var sm = systems.AddComponent<ScoreManager>();
            var rm = systems.AddComponent<ReviewManager>();
            var dm = systems.AddComponent<DistractionManager>();
            var am = systems.AddComponent<ArgumentManager>();
            var audio = systems.AddComponent<AudioManager>();
            var spawner = systems.AddComponent<ConsumableSpawner>();
            var spawned = new GameObject("Spawned");

            BuildUtil.Set(sm, "scoring", ContentBuilder.Scoring);
            BuildUtil.Set(rm, "phraseSet", ContentBuilder.Phrases);
            BuildUtil.Set(am, "config", ContentBuilder.Arguments);
            BuildUtil.Set(audio, "library", ContentBuilder.Audio);
            BuildUtil.Set(audio, "isMenuScene", false);

            var deskPts = new List<Transform>();
            foreach (Transform t in BuildUtil.Need(room, "DeskSpawnPoints")) deskPts.Add(t);
            var floorPts = new List<Transform>();
            foreach (Transform t in BuildUtil.Need(room, "FloorSpawnPoints")) floorPts.Add(t);
            if (deskPts.Count == 0 || floorPts.Count == 0) throw new System.Exception("Spawn points missing");
            BuildUtil.Set(spawner, "deskPoints", deskPts.ToArray());
            BuildUtil.Set(spawner, "floorPoints", floorPts.ToArray());
            BuildUtil.Set(spawner, "clutterPrefabs", ItemPrefabBuilder.ClutterPrefabs);
            BuildUtil.Set(spawner, "spawnedRoot", spawned.transform);

            var bin = BuildUtil.Need(room, "TrashBin_Small").GetComponent<TrashBin>();
            BuildUtil.Set(dm, "randomEvents", ContentBuilder.RandomDistractions);
            BuildUtil.Set(dm, "emptyBinEvent", (DistractionEventDefinition)ContentBuilder.EmptyBin);
            BuildUtil.Set(dm, "spawner", spawner);
            BuildUtil.Set(dm, "trashBin", bin);

            // ---- UI
            var ui = new GameObject("UI").transform;
            GameUIBuilder.BuildHUD(ui);
            GameUIBuilder.BuildComputer(ui);
            GameUIBuilder.BuildNotifications(ui);
            var menus = GameUIBuilder.BuildGameMenus(ui);
            GameUIBuilder.BuildFader(ui);
            EventSystemGo();

            BuildUtil.Set(gm, "campaign", ContentBuilder.Campaign);
            BuildUtil.Set(gm, "trashBinCapacity", 5);
            BuildUtil.Set(gm, "timeManager", tm);
            BuildUtil.Set(gm, "scoreManager", sm);
            BuildUtil.Set(gm, "reviewManager", rm);
            BuildUtil.Set(gm, "distractionManager", dm);
            BuildUtil.Set(gm, "argumentManager", am);
            BuildUtil.Set(gm, "spawner", spawner);
            BuildUtil.Set(gm, "introPanel", menus.intro);
            BuildUtil.Set(gm, "resultsPanel", menus.results);
            BuildUtil.Set(gm, "pauseMenu", menus.pause);
            BuildUtil.Set(gm, "confirmDialog", menus.confirm);

            Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
            EditorSceneManager.SaveScene(scene, BedroomPath);
        }

        // ---------------------------------------------------------------- Main menu
        static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupRenderSettings();
            var room = Room().transform;
            var sun = Sun();
            PostProcess();
            DayNight(room, sun, 0.8f);

            var anchor = BuildUtil.Need(room, "MenuCamera");
            var camGo = new GameObject("MenuCamera");
            camGo.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            SetupCamera(cam);
            cam.fieldOfView = 55f;
            camGo.AddComponent<MenuCameraDrift>();

            var systems = new GameObject("Systems");
            var audio = systems.AddComponent<AudioManager>();
            BuildUtil.Set(audio, "library", ContentBuilder.Audio);
            BuildUtil.Set(audio, "isMenuScene", true);

            var ui = new GameObject("UI").transform;
            GameUIBuilder.BuildMainMenu(ui, ContentBuilder.Campaign);
            GameUIBuilder.BuildFader(ui);
            EventSystemGo();
            EditorSceneManager.SaveScene(scene, MainMenuPath);
        }
    }
}
