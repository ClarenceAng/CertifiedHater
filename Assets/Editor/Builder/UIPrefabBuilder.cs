using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater.EditorTools
{
    /// <summary>Reusable UI prefabs: cards, forum posts, reply buttons, toasts, task rows, settings, confirm dialog.</summary>
    public static class UIPrefabBuilder
    {
        const string Dir = "Assets/Prefabs/UI";

        public static GameCardUI GameCard;
        public static ForumMessageUI ForumMessage;
        public static ResponseButtonUI ResponseButton;
        public static ToastUI Toast;
        public static TaskEntryUI TaskEntry;
        public static GameObject SettingsPanel;
        public static GameObject ConfirmDialog;

        public static void Build()
        {
            GameCard = BuildGameCard().GetComponent<GameCardUI>();
            ForumMessage = BuildForumMessage().GetComponent<ForumMessageUI>();
            ResponseButton = BuildResponseButton().GetComponent<ResponseButtonUI>();
            Toast = BuildToast().GetComponent<ToastUI>();
            TaskEntry = BuildTaskEntry().GetComponent<TaskEntryUI>();
            SettingsPanel = BuildSettings();
            ConfirmDialog = BuildConfirm();
        }

        static RectTransform NewRoot(string name, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            return rt;
        }

        // ---------------------------------------------------------------- game card
        static GameObject BuildGameCard()
        {
            var root = NewRoot("GameCard", new Vector2(340, 716));
            var bg = root.gameObject.AddComponent<Image>();
            bg.sprite = UIKit.Rounded;
            bg.type = Image.Type.Sliced;
            bg.color = UIKit.Panel;

            var accent = UIKit.Img(root, "Accent", UIKit.Accent, UIKit.RoundedSmall);
            UIKit.TopStrip(accent.rectTransform, 0, 8);
            var coverBg = UIKit.Img(root, "CoverBg", UIKit.Bg, UIKit.RoundedSmall);
            UIKit.TopStrip(coverBg.rectTransform, 18, 330, 14, 14);
            var cover = UIKit.Img(coverBg.transform, "Cover", Color.white);
            cover.preserveAspect = true;
            UIKit.Stretch(cover.rectTransform, 4, 4, 4, 4);

            var title = UIKit.Text(root, "Title", "Game Title", 24, Color.white);
            title.fontStyle = FontStyles.Bold;
            UIKit.TopStrip(title.rectTransform, 356, 86, 16, 16);
            title.overflowMode = TextOverflowModes.Ellipsis;
            var genre = UIKit.Text(root, "Genre", "Genre", 17, UIKit.Muted);
            UIKit.TopStrip(genre.rectTransform, 444, 26, 16, 16);
            genre.overflowMode = TextOverflowModes.Ellipsis;
            var rating = UIKit.Text(root, "Rating", "Score", 21, UIKit.Yellow);
            UIKit.TopStrip(rating.rectTransform, 474, 30, 16, 16);
            var detail = UIKit.Text(root, "Detail", "Detail", 17, UIKit.Muted);
            UIKit.TopStrip(detail.rectTransform, 508, 26, 16, 16);
            var status = UIKit.Text(root, "Status", "Status", 18, UIKit.Muted);
            status.fontStyle = FontStyles.Bold;
            UIKit.TopStrip(status.rectTransform, 540, 30, 16, 16);

            var button = UIKit.Button(root, "Button", "WRITE REVIEW", UIKit.Accent, out var label, 22);
            UIKit.BottomStrip((RectTransform)button.transform, 16, 60, 16, 16);
            UIKit.SelfClickSound(button);

            var card = root.gameObject.AddComponent<GameCardUI>();
            BuildUtil.Set(card, "cover", cover);
            BuildUtil.Set(card, "accentBar", accent);
            BuildUtil.Set(card, "titleText", (TMP_Text)title);
            BuildUtil.Set(card, "genreText", (TMP_Text)genre);
            BuildUtil.Set(card, "ratingText", (TMP_Text)rating);
            BuildUtil.Set(card, "detailText", (TMP_Text)detail);
            BuildUtil.Set(card, "statusText", (TMP_Text)status);
            BuildUtil.Set(card, "button", button);
            BuildUtil.Set(card, "buttonLabel", (TMP_Text)label);
            return UIKit.SavePrefab(root.gameObject, $"{Dir}/GameCard.prefab");
        }

        // ---------------------------------------------------------------- forum message
        static GameObject BuildForumMessage()
        {
            var root = NewRoot("ForumMessage", new Vector2(1000, 90));
            var bg = root.gameObject.AddComponent<Image>();
            bg.sprite = UIKit.RoundedSmall;
            bg.type = Image.Type.Sliced;
            bg.color = UIKit.Panel2;
            var hl = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(14, 16, 12, 12);
            hl.spacing = 14;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = false;
            hl.childAlignment = TextAnchor.UpperLeft;

            var avatar = UIKit.Img(root, "Avatar", Color.white, UIKit.Circle);
            UIKit.LE(avatar, 54, 54, 0, 0, 54);
            avatar.GetComponent<LayoutElement>().minWidth = 54;
            var initial = UIKit.Text(avatar.transform, "Initial", "?", 26, UIKit.Bg, TextAlignmentOptions.Center, true);
            UIKit.Stretch(initial.rectTransform);

            var body = UIKit.Rect("Body", root);
            var vl = body.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 2;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            UIKit.LE(body, -1, -1, 1, -1);
            var author = UIKit.Text(body, "Author", "user", 20, UIKit.Accent);
            author.fontStyle = FontStyles.Bold;
            var text = UIKit.Text(body, "Text", "message", 23, UIKit.TextCol);

            var msg = root.gameObject.AddComponent<ForumMessageUI>();
            BuildUtil.Set(msg, "background", bg);
            BuildUtil.Set(msg, "avatar", avatar);
            BuildUtil.Set(msg, "avatarInitial", (TMP_Text)initial);
            BuildUtil.Set(msg, "authorText", (TMP_Text)author);
            BuildUtil.Set(msg, "bodyText", (TMP_Text)text);
            return UIKit.SavePrefab(root.gameObject, $"{Dir}/ForumMessage.prefab");
        }

        // ---------------------------------------------------------------- response button
        static GameObject BuildResponseButton()
        {
            var root = NewRoot("ResponseButton", new Vector2(900, 98));
            var img = root.gameObject.AddComponent<Image>();
            img.sprite = UIKit.RoundedSmall;
            img.type = Image.Type.Sliced;
            img.color = UIKit.Panel2;
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.5f);
            colors.colorMultiplier = 1.5f;
            b.colors = colors;

            var bar = UIKit.Img(root, "StyleBar", UIKit.Accent, UIKit.RoundedSmall);
            bar.rectTransform.anchorMin = new Vector2(0, 0);
            bar.rectTransform.anchorMax = new Vector2(0, 1);
            bar.rectTransform.pivot = new Vector2(0, 0.5f);
            bar.rectTransform.offsetMin = new Vector2(0, 0);
            bar.rectTransform.offsetMax = new Vector2(8, 0);
            var tag = UIKit.Text(root, "Tag", "SARCASTIC", 15, UIKit.Yellow);
            tag.fontStyle = FontStyles.Bold;
            UIKit.TopStrip(tag.rectTransform, 8, 22, 22, 14);
            var label = UIKit.Text(root, "Label", "Reply", 22, Color.white, TextAlignmentOptions.Left);
            UIKit.Stretch(label.rectTransform, 22, 30, 14, 6);
            label.overflowMode = TextOverflowModes.Ellipsis;
            UIKit.SelfClickSound(b);

            var rb = root.gameObject.AddComponent<ResponseButtonUI>();
            BuildUtil.Set(rb, "button", b);
            BuildUtil.Set(rb, "label", (TMP_Text)label);
            BuildUtil.Set(rb, "styleTag", (TMP_Text)tag);
            BuildUtil.Set(rb, "styleBar", bar);
            return UIKit.SavePrefab(root.gameObject, $"{Dir}/ResponseButton.prefab");
        }

        // ---------------------------------------------------------------- toast
        static GameObject BuildToast()
        {
            var root = NewRoot("Toast", new Vector2(470, 108));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            UIKit.LE(root, 470, 108);
            var content = UIKit.Img(root, "Content", new Color(0.07f, 0.075f, 0.11f, 0.94f), UIKit.RoundedSmall);
            UIKit.Stretch(content.rectTransform);
            var accent = UIKit.Img(content.transform, "Accent", UIKit.Accent, UIKit.RoundedSmall);
            accent.rectTransform.anchorMin = new Vector2(0, 0);
            accent.rectTransform.anchorMax = new Vector2(0, 1);
            accent.rectTransform.pivot = new Vector2(0, 0.5f);
            accent.rectTransform.offsetMin = Vector2.zero;
            accent.rectTransform.offsetMax = new Vector2(8, 0);
            var title = UIKit.Text(content.transform, "Title", "TITLE", 19, UIKit.Accent, TextAlignmentOptions.TopLeft, true);
            UIKit.TopStrip(title.rectTransform, 10, 28, 24, 14);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            var body = UIKit.Text(content.transform, "Body", "Body", 18, UIKit.TextCol);
            UIKit.Stretch(body.rectTransform, 24, 40, 14, 8);
            body.overflowMode = TextOverflowModes.Ellipsis;

            var toast = root.gameObject.AddComponent<ToastUI>();
            BuildUtil.Set(toast, "group", group);
            BuildUtil.Set(toast, "accent", accent);
            BuildUtil.Set(toast, "titleText", (TMP_Text)title);
            BuildUtil.Set(toast, "bodyText", (TMP_Text)body);
            BuildUtil.Set(toast, "content", content.rectTransform);
            return UIKit.SavePrefab(root.gameObject, $"{Dir}/Toast.prefab");
        }

        // ---------------------------------------------------------------- task entry
        static GameObject BuildTaskEntry()
        {
            var root = NewRoot("TaskEntry", new Vector2(420, 60));
            UIKit.LE(root, 420, 60);
            var bg = root.gameObject.AddComponent<Image>();
            bg.sprite = UIKit.RoundedSmall;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.07f, 0.075f, 0.11f, 0.88f);
            var label = UIKit.Text(root, "Label", "Task", 19, Color.white, TextAlignmentOptions.Left, false, true);
            UIKit.TopStrip(label.rectTransform, 8, 26, 16, 70);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            var time = UIKit.Text(root, "Time", "30s", 19, UIKit.Yellow, TextAlignmentOptions.Right, true);
            UIKit.TopStrip(time.rectTransform, 8, 26, 300, 14);
            var barBg = UIKit.Img(root, "BarBg", UIKit.Panel2, UIKit.RoundedSmall);
            UIKit.BottomStrip(barBg.rectTransform, 10, 10, 16, 16);
            var fill = UIKit.Img(barBg.transform, "Fill", new Color(1f, 0.6f, 0.2f), UIKit.RoundedSmall);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            var task = root.gameObject.AddComponent<TaskEntryUI>();
            BuildUtil.Set(task, "label", (TMP_Text)label);
            BuildUtil.Set(task, "timeText", (TMP_Text)time);
            BuildUtil.Set(task, "fill", fill.rectTransform);
            BuildUtil.Set(task, "fillImage", fill);
            return UIKit.SavePrefab(root.gameObject, $"{Dir}/TaskEntry.prefab");
        }

        // ---------------------------------------------------------------- settings
        static GameObject BuildSettings()
        {
            var root = NewRoot("SettingsPanel", new Vector2(1920, 1080));
            UIKit.Stretch(root);
            var panel = root.gameObject.AddComponent<SettingsPanel>();
            var dim = UIKit.Dimmer(root, "Root");
            var card = UIKit.Card(dim.transform, "Card", new Vector2(1000, 860));
            var title = UIKit.Text(card.transform, "Title", "SETTINGS", 54, Color.white, TextAlignmentOptions.Center, true);
            UIKit.TopStrip(title.rectTransform, 34, 70);

            float y = 140;
            Slider SliderRow(string label, out TMP_Text value)
            {
                var l = UIKit.Text(card.transform, label + "Label", label, 26, UIKit.TextCol, TextAlignmentOptions.Left);
                UIKit.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(70, -y), new Vector2(330, 50));
                var s = UIKit.Slider(card.transform, label + "Slider");
                UIKit.Place((RectTransform)s.transform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(400, -y), new Vector2(400, 40));
                var v = UIKit.Text(card.transform, label + "Value", "100%", 24, UIKit.Yellow, TextAlignmentOptions.Right, true);
                UIKit.Place(v.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(820, -y), new Vector2(110, 50));
                value = v;
                y += 78;
                return s;
            }
            OptionSelector SelectorRow(string label)
            {
                var l = UIKit.Text(card.transform, label + "Label", label, 26, UIKit.TextCol, TextAlignmentOptions.Left);
                UIKit.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(70, -y), new Vector2(330, 50));
                var sel = UIKit.Selector(card.transform, label + "Selector");
                UIKit.Place((RectTransform)sel.transform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(400, -y), new Vector2(530, 54));
                y += 78;
                return sel;
            }

            var master = SliderRow("Master Volume", out var masterV);
            var music = SliderRow("Music Volume", out var musicV);
            var sfx = SliderRow("SFX Volume", out var sfxV);
            var sens = SliderRow("Mouse Sensitivity", out var sensV);
            var invert = SelectorRow("Invert Y Axis");
            var quality = SelectorRow("Graphics Quality");
            var full = SelectorRow("Display Mode");

            var back = UIKit.Button(card.transform, "Back", "BACK", UIKit.Accent, 28);
            UIKit.Place((RectTransform)back.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(360, 72));
            var hint = UIKit.Text(card.transform, "Hint", "Settings are saved automatically.", 18, UIKit.Muted, TextAlignmentOptions.Center);
            UIKit.BottomStrip(hint.rectTransform, 118, 30);

            BuildUtil.Set(panel, "root", dim.gameObject);
            BuildUtil.Set(panel, "masterSlider", master);
            BuildUtil.Set(panel, "musicSlider", music);
            BuildUtil.Set(panel, "sfxSlider", sfx);
            BuildUtil.Set(panel, "sensitivitySlider", sens);
            BuildUtil.Set(panel, "masterValue", masterV);
            BuildUtil.Set(panel, "musicValue", musicV);
            BuildUtil.Set(panel, "sfxValue", sfxV);
            BuildUtil.Set(panel, "sensitivityValue", sensV);
            BuildUtil.Set(panel, "invertYSelector", invert);
            BuildUtil.Set(panel, "qualitySelector", quality);
            BuildUtil.Set(panel, "fullscreenSelector", full);
            BuildUtil.Set(panel, "backButton", back);
            return UIKit.SavePrefab(root.gameObject, $"{Dir}/SettingsPanel.prefab");
        }

        // ---------------------------------------------------------------- confirm
        static GameObject BuildConfirm()
        {
            var root = NewRoot("ConfirmDialog", new Vector2(1920, 1080));
            UIKit.Stretch(root);
            var dlg = root.gameObject.AddComponent<ConfirmDialog>();
            var dim = UIKit.Dimmer(root, "Root", new Color(0.02f, 0.02f, 0.05f, 0.75f));
            var card = UIKit.Card(dim.transform, "Card", new Vector2(860, 400));
            var msg = UIKit.Text(card.transform, "Message", "Are you sure?", 30, Color.white, TextAlignmentOptions.Center);
            UIKit.Stretch(msg.rectTransform, 50, 50, 50, 140);
            var yes = UIKit.Button(card.transform, "Yes", "YES", UIKit.Accent, out var yesL, 28);
            UIKit.Place((RectTransform)yes.transform, new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(-14, 40), new Vector2(300, 72));
            var no = UIKit.Button(card.transform, "No", "NO", UIKit.Panel2, out var noL, 28);
            UIKit.Place((RectTransform)no.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(14, 40), new Vector2(300, 72));

            BuildUtil.Set(dlg, "root", dim.gameObject);
            BuildUtil.Set(dlg, "messageText", (TMP_Text)msg);
            BuildUtil.Set(dlg, "yesButton", yes);
            BuildUtil.Set(dlg, "noButton", no);
            BuildUtil.Set(dlg, "yesLabel", (TMP_Text)yesL);
            BuildUtil.Set(dlg, "noLabel", (TMP_Text)noL);
            return UIKit.SavePrefab(root.gameObject, $"{Dir}/ConfirmDialog.prefab");
        }
    }
}
