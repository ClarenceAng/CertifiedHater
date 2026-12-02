using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater.EditorTools
{
    /// <summary>Small uGUI construction kit used by the builder. Dark "forum" theme.</summary>
    public static class UIKit
    {
        public static readonly Color Bg = BuildUtil.Hex("#0E0F17");
        public static readonly Color Panel = BuildUtil.Hex("#171A27");
        public static readonly Color Panel2 = BuildUtil.Hex("#1F2333");
        public static readonly Color Accent = BuildUtil.Hex("#FF5287");
        public static readonly Color Yellow = BuildUtil.Hex("#FFD54A");
        public static readonly Color Green = BuildUtil.Hex("#5CE08A");
        public static readonly Color TextCol = BuildUtil.Hex("#E8EAF2");
        public static readonly Color Muted = BuildUtil.Hex("#9AA0AE");
        public static readonly Color Dim = new Color(0.02f, 0.02f, 0.05f, 0.82f);

        public static Sprite Rounded, RoundedSmall, Circle, FadeV, Glow;
        public static TMP_FontAsset TitleFont, BodyFont;
        public static Material ShadowMat;

        public static void Init()
        {
            Rounded = BuildUtil.Load<Sprite>("Assets/UI/Sprites/RoundedPanel.png");
            RoundedSmall = BuildUtil.Load<Sprite>("Assets/UI/Sprites/RoundedSmall.png");
            Circle = BuildUtil.Load<Sprite>("Assets/UI/Sprites/Circle.png");
            FadeV = BuildUtil.Load<Sprite>("Assets/UI/Sprites/FadeVertical.png");
            Glow = BuildUtil.Load<Sprite>("Assets/UI/Sprites/SoftGlow.png");
            TitleFont = AssetSetup.TitleFont;
            BodyFont = AssetSetup.BodyFont;
            ShadowMat = BuildUtil.Load<Material>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Drop Shadow.mat");
        }

        // ---------------------------------------------------------------- rect helpers
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Anchor at a point (0..1), place with pivot at 'pos' offset and fixed size.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Full-width strip anchored to the top of the parent.</summary>
        public static RectTransform TopStrip(RectTransform rt, float top, float height, float left = 0, float right = 0)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(left, -top - height);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Full-width strip anchored to the bottom of the parent.</summary>
        public static RectTransform BottomStrip(RectTransform rt, float bottom, float height, float left = 0, float right = 0)
        {
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, bottom + height);
            return rt;
        }

        // ---------------------------------------------------------------- widgets
        public static Image Img(Transform parent, string name, Color color, Sprite sprite = null, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.raycastTarget = raycast;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool title = false, bool shadow = false)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = title ? TitleFont : BodyFont;
            if (shadow && !title) t.fontSharedMaterial = ShadowMat;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }

        public static Button Button(Transform parent, string name, string label, Color color, out TextMeshProUGUI labelText,
            float fontSize = 26, bool titleFont = true)
        {
            var img = Img(parent, name, color, RoundedSmall, true);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.6f);
            colors.colorMultiplier = 1.2f;
            b.colors = colors;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            labelText = Text(img.transform, "Label", label, fontSize, Color.white, TextAlignmentOptions.Center, titleFont);
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(labelText.rectTransform, 10, 4, 10, 4);
            return b;
        }

        public static Button Button(Transform parent, string name, string label, Color color, float fontSize = 26)
            => Button(parent, name, label, color, out _, fontSize);

        public static Slider Slider(Transform parent, string name)
        {
            var root = Rect(name, parent);
            var slider = root.gameObject.AddComponent<Slider>();
            var bg = Img(root, "Background", Panel2, RoundedSmall, true);
            Stretch(bg.rectTransform, 0, 8, 0, 8);
            var fillArea = Rect("Fill Area", root);
            Stretch(fillArea, 6, 8, 6, 8);
            var fill = Img(fillArea, "Fill", Accent, RoundedSmall);
            Stretch(fill.rectTransform);
            var handleArea = Rect("Handle Slide Area", root);
            Stretch(handleArea, 14, 0, 14, 0);
            var handle = Img(handleArea, "Handle", Color.white, Circle, true);
            handle.rectTransform.sizeDelta = new Vector2(30, 0);
            handle.rectTransform.anchorMin = new Vector2(0, 0);
            handle.rectTransform.anchorMax = new Vector2(0, 1);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0;
            slider.maxValue = 1;
            var nav = slider.navigation;
            nav.mode = Navigation.Mode.None;
            slider.navigation = nav;
            return slider;
        }

        public static ScrollRect Scroll(Transform parent, string name, out RectTransform content, float spacing = 10, int padding = 10)
        {
            var root = Rect(name, parent);
            var sr = root.gameObject.AddComponent<ScrollRect>();
            var bgImg = root.gameObject.AddComponent<Image>();
            bgImg.color = new Color(0, 0, 0, 0.001f); // catch scroll wheel
            var viewport = Rect("Viewport", root);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing;
            vl.padding = new RectOffset(padding, padding, padding, padding);
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = content;
            sr.viewport = viewport;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;
            return sr;
        }

        public static OptionSelector Selector(Transform parent, string name)
        {
            var root = Rect(name, parent);
            var bg = Img(root, "Background", Panel2, RoundedSmall);
            Stretch(bg.rectTransform);
            var prev = Button(root, "Prev", "<", Panel, 28);
            Place((RectTransform)prev.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(56, 44));
            var next = Button(root, "Next", ">", Panel, 28);
            Place((RectTransform)next.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-4, 0), new Vector2(56, 44));
            var value = Text(root, "Value", "-", 24, TextCol, TextAlignmentOptions.Center, true);
            Stretch(value.rectTransform, 64, 0, 64, 0);
            var sel = root.gameObject.AddComponent<OptionSelector>();
            BuildUtil.Set(sel, "previousButton", prev);
            BuildUtil.Set(sel, "nextButton", next);
            BuildUtil.Set(sel, "valueText", (TMP_Text)value);
            return sel;
        }

        public static Canvas Canvas(string name, int sortOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static LayoutElement LE(Component c, float prefW = -1, float prefH = -1, float flexW = -1, float flexH = -1, float minH = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = prefW;
            le.preferredHeight = prefH;
            le.flexibleWidth = flexW;
            le.flexibleHeight = flexH;
            le.minHeight = minH;
            return le;
        }

        public static void SelfClickSound(Button b)
        {
            var hook = b.gameObject.AddComponent<ClickSoundHooked>();
            BuildUtil.Set(hook, "selfHook", true);
        }

        /// <summary>Full-screen dimmer that blocks clicks to whatever is underneath.</summary>
        public static Image Dimmer(Transform parent, string name, Color? color = null)
        {
            var img = Img(parent, name, color ?? Dim, null, true);
            Stretch(img.rectTransform);
            return img;
        }

        public static Image Card(Transform parent, string name, Vector2 size, Color? color = null)
        {
            var img = Img(parent, name, color ?? Bg, Rounded, true);
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.32f, 0.53f, 0.35f);
            outline.effectDistance = new Vector2(2, -2);
            return img;
        }

        public static GameObject SavePrefab(GameObject go, string path)
        {
            BuildUtil.EnsureFolder(System.IO.Path.GetDirectoryName(path));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
