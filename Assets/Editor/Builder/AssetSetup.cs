using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

namespace CertifiedHater.EditorTools
{
    /// <summary>Import settings, layers, materials, fonts and post-processing profile.</summary>
    public static class AssetSetup
    {
        public const int PlayerLayer = 6;
        /// <summary>Held items are drawn by an overlay camera on this layer (see InventoryManager).</summary>
        public const int HeldItemLayer = 7;
        public const string MatDir = "Assets/Art/Materials";

        // Materials created by EnsureMaterials()
        public static Material WallPaint, AccentWall, Ceiling, Exterior, SkyMat, SkylineMat, MonitorGlow, LampBulb,
            PosterFrame, PaperBall, BigBinGreen, TowerBody, TowerLed, Baseboard, CarpetDark, Poster1, Poster2, Poster3, Poster4, WindowGlass;

        public static TMP_FontAsset TitleFont, BodyFont;
        public static VolumeProfile PostProfile;

        public static void Run()
        {
            EnsureLayers();
            ConfigureImporters();
            EnsureMaterials();
            EnsureFonts();
            EnsureVolumeProfile();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- layers
        static void EnsureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            bool changed = false;
            var p = layers.GetArrayElementAtIndex(PlayerLayer);
            if (p.stringValue != "Player") { p.stringValue = "Player"; changed = true; }
            var h = layers.GetArrayElementAtIndex(HeldItemLayer);
            if (h.stringValue != "HeldItem") { h.stringValue = "HeldItem"; changed = true; }
            if (changed) tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- importers
        static void ConfigureImporters()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI/Sprites", "Assets/Art/Textures/Covers" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                bool changed = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; changed = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
                Vector4 border = Vector4.zero;
                if (path.EndsWith("RoundedPanel.png")) border = new Vector4(20, 20, 20, 20);
                else if (path.EndsWith("RoundedSmall.png")) border = new Vector4(9, 9, 9, 9);
                else if (path.Contains("button_") || path.Contains("slide_")) border = new Vector4(12, 12, 12, 12);
                if (ti.spriteBorder != border) { ti.spriteBorder = border; changed = true; }
                if (changed) ti.SaveAndReimport();
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Textures/Posters" }))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (ti.maxTextureSize != 1024 || ti.wrapMode != TextureWrapMode.Clamp)
                {
                    ti.maxTextureSize = 1024;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.SaveAndReimport();
                }
            }

            var sky = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/Textures/Skyline.png");
            if (sky != null && (!sky.alphaIsTransparency || sky.wrapMode != TextureWrapMode.Clamp))
            {
                sky.alphaIsTransparency = true;
                sky.wrapMode = TextureWrapMode.Clamp;
                sky.SaveAndReimport();
            }

            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var ai = (AudioImporter)AssetImporter.GetAtPath(path);
                var s = ai.defaultSampleSettings;
                bool longClip = path.Contains("/Music/ChillLofi") || path.Contains("/Ambience/");
                var load = longClip ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                if (s.loadType != load)
                {
                    s.loadType = load;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.7f;
                    ai.defaultSampleSettings = s;
                    ai.SaveAndReimport();
                }
            }
        }

        // ---------------------------------------------------------------- materials
        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");
        static Shader Unlit => Shader.Find("Universal Render Pipeline/Unlit");

        static Material Mat(string name, Shader shader, Color color, float smoothness = 0.2f, Texture tex = null)
        {
            BuildUtil.EnsureFolder(MatDir);
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void EnsureMaterials()
        {
            WallPaint = Mat("WallPaint", Lit, BuildUtil.Hex("#5E5A86"), 0.1f);
            AccentWall = Mat("AccentWall", Lit, BuildUtil.Hex("#3E4A7A"), 0.1f);
            Ceiling = Mat("Ceiling", Lit, BuildUtil.Hex("#C9C4D6"), 0.05f);
            Exterior = Mat("Exterior", Lit, BuildUtil.Hex("#2A2C38"), 0.1f);
            Baseboard = Mat("Baseboard", Lit, BuildUtil.Hex("#EDE6DA"), 0.3f);
            CarpetDark = Mat("CarpetDark", Lit, BuildUtil.Hex("#2E2A44"), 0.05f);
            SkyMat = Mat("WindowSky", Unlit, BuildUtil.Hex("#9ED0FF"));
            WindowGlass = Mat("WindowGlass", Lit, new Color(0.7f, 0.85f, 1f, 1f), 0.95f);
            MakeTransparent(WindowGlass, 0.18f);

            var skylineTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Skyline.png");
            SkylineMat = Mat("Skyline", Unlit, Color.white, 0f, skylineTex);
            SkylineMat.SetFloat("_AlphaClip", 1f);
            SkylineMat.SetFloat("_Cutoff", 0.5f);
            SkylineMat.EnableKeyword("_ALPHATEST_ON");
            SkylineMat.renderQueue = (int)RenderQueue.AlphaTest;

            MonitorGlow = Mat("MonitorGlow", Unlit, new Color(0.35f, 0.55f, 1.4f));
            LampBulb = Mat("LampBulb", Unlit, new Color(2.2f, 2f, 1.5f));
            PosterFrame = Mat("PosterFrame", Lit, BuildUtil.Hex("#1B1B24"), 0.4f);
            PaperBall = Mat("PaperBall", Lit, BuildUtil.Hex("#ECEAE2"), 0.1f);
            BigBinGreen = Mat("BigBinGreen", Lit, BuildUtil.Hex("#2F7A4A"), 0.35f);
            TowerBody = Mat("TowerBody", Lit, BuildUtil.Hex("#15161D"), 0.6f);
            TowerLed = Mat("TowerLed", Unlit, new Color(2.4f, 0.4f, 1.6f));

            Poster1 = Mat("Poster_EternalWaifu", Lit, Color.white, 0.25f, BuildUtil.Load<Texture2D>("Assets/Art/Textures/Posters/Poster_EternalWaifu.png"));
            Poster2 = Mat("Poster_ShonenClash", Lit, Color.white, 0.25f, BuildUtil.Load<Texture2D>("Assets/Art/Textures/Posters/Poster_ShonenClash.png"));
            Poster3 = Mat("Poster_IdolPanic", Lit, Color.white, 0.25f, BuildUtil.Load<Texture2D>("Assets/Art/Textures/Posters/Poster_IdolPanic.png"));
            Poster4 = Mat("Poster_MechaPilot", Lit, Color.white, 0.25f, BuildUtil.Load<Texture2D>("Assets/Art/Textures/Posters/Poster_MechaPilot.png"));
        }

        static void MakeTransparent(Material m, float alpha)
        {
            var c = m.GetColor("_BaseColor");
            c.a = alpha;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        // ---------------------------------------------------------------- fonts
        static void EnsureFonts()
        {
            BodyFont = BuildUtil.Load<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            const string path = "Assets/UI/Fonts/KenneyFuture SDF.asset";
            TitleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (TitleFont == null)
            {
                var ttf = BuildUtil.Load<Font>("Assets/UI/Fonts/Kenney Future.ttf");
                TitleFont = TMP_FontAsset.CreateFontAsset(ttf, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                TitleFont.name = "KenneyFuture SDF";
                AssetDatabase.CreateAsset(TitleFont, path);
                TitleFont.material.name = "KenneyFuture SDF Material";
                AssetDatabase.AddObjectToAsset(TitleFont.material, TitleFont);
                foreach (var tex in TitleFont.atlasTextures)
                {
                    tex.name = "KenneyFuture SDF Atlas";
                    AssetDatabase.AddObjectToAsset(tex, TitleFont);
                }
            }
            TitleFont.fallbackFontAssetTable = new List<TMP_FontAsset> { BodyFont };
            EditorUtility.SetDirty(TitleFont);
        }

        // ---------------------------------------------------------------- post processing
        static void EnsureVolumeProfile()
        {
            const string path = "Assets/Art/PostProcessing.asset";
            PostProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (PostProfile != null) return;
            PostProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(PostProfile, path);

            var bloom = PostProfile.Add<Bloom>(true);
            bloom.intensity.Override(0.55f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.65f);
            var tone = PostProfile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var vig = PostProfile.Add<Vignette>(true);
            vig.intensity.Override(0.28f);
            vig.smoothness.Override(0.45f);
            var ca = PostProfile.Add<ColorAdjustments>(true);
            ca.saturation.Override(12f);
            ca.contrast.Override(8f);

            foreach (var comp in PostProfile.components)
            {
                comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(comp, PostProfile);
            }
            EditorUtility.SetDirty(PostProfile);
        }
    }
}
