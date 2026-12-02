using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater.EditorTools
{
    /// <summary>Builds the scene canvases: HUD, computer desktop + apps, notifications, menus, main menu, fader.</summary>
    public static class GameUIBuilder
    {
        public class GameUIRefs
        {
            public DayIntroPanel intro;
            public DayResultsPanel results;
            public PauseMenu pause;
            public ConfirmDialog confirm;
        }

        // ================================================================ HUD
        public static void BuildHUD(Transform parent)
        {
            var canvas = UIKit.Canvas("HUDCanvas", 10, parent);
            var rootRt = (RectTransform)canvas.transform;
            var whole = canvas.gameObject.AddComponent<CanvasGroup>();
            whole.blocksRaycasts = false;
            whole.interactable = false;
            var hud = canvas.gameObject.AddComponent<HUD>();

            // status panel (+ score pop + buff) in one fadeable group
            var status = UIKit.Rect("Status", rootRt);
            UIKit.Stretch(status);
            var statusGroup = status.gameObject.AddComponent<CanvasGroup>();
            statusGroup.blocksRaycasts = false;
            var panel = UIKit.Img(status, "StatusPanel", new Color(0.055f, 0.06f, 0.09f, 0.82f), UIKit.Rounded);
            UIKit.Place(panel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -28), new Vector2(430, 206));
            var day = UIKit.Text(panel.transform, "Day", "DAY 1/5", 20, UIKit.Accent, TextAlignmentOptions.TopLeft, true);
            UIKit.TopStrip(day.rectTransform, 14, 28, 20, 16);
            var clock = UIKit.Text(panel.transform, "Clock", "08:00 AM", 50, Color.white, TextAlignmentOptions.TopLeft, true);
            UIKit.TopStrip(clock.rectTransform, 42, 60, 20, 16);
            var reviews = UIKit.Text(panel.transform, "Reviews", "Reviews 0/5", 24, UIKit.TextCol);
            UIKit.TopStrip(reviews.rectTransform, 108, 32, 20, 16);
            var barBg = UIKit.Img(panel.transform, "ReviewBarBg", UIKit.Panel2, UIKit.RoundedSmall);
            UIKit.TopStrip(barBg.rectTransform, 142, 10, 20, 20);
            var barFill = UIKit.Img(barBg.transform, "Fill", UIKit.Accent, UIKit.RoundedSmall);
            barFill.rectTransform.anchorMin = Vector2.zero;
            barFill.rectTransform.anchorMax = new Vector2(0, 1);
            barFill.rectTransform.offsetMin = Vector2.zero;
            barFill.rectTransform.offsetMax = Vector2.zero;
            var score = UIKit.Text(panel.transform, "Score", "Score 0", 22, UIKit.TextCol);
            UIKit.TopStrip(score.rectTransform, 162, 32, 20, 16);

            var pop = UIKit.Text(status, "ScorePop", "", 26, Color.white, TextAlignmentOptions.TopLeft, false, true);
            UIKit.Place(pop.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -240), new Vector2(600, 36));
            var buff = UIKit.Text(status, "Buff", "", 22, UIKit.Yellow, TextAlignmentOptions.TopLeft, true);
            UIKit.Place(buff.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -276), new Vector2(600, 32));

            // tasks
            var tasks = UIKit.Rect("Tasks", rootRt);
            UIKit.Place(tasks, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -318), new Vector2(420, 400));
            var tvl = tasks.gameObject.AddComponent<VerticalLayoutGroup>();
            tvl.spacing = 8;
            tvl.childControlWidth = false;
            tvl.childControlHeight = false;
            tvl.childForceExpandHeight = false;
            tvl.childAlignment = TextAnchor.UpperLeft;

            // room overlay
            var room = UIKit.Rect("RoomOverlay", rootRt);
            UIKit.Stretch(room);
            var roomGroup = room.gameObject.AddComponent<CanvasGroup>();
            roomGroup.blocksRaycasts = false;
            var reticle = UIKit.Img(room, "Reticle", Color.white, UIKit.Circle);
            UIKit.Place(reticle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6));
            var prompt = UIKit.Text(room, "Prompt", "", 30, Color.white, TextAlignmentOptions.Center, false, true);
            UIKit.Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(1100, 50));
            var hint = UIKit.Text(room, "Hint", "", 21, new Color(0.85f, 0.87f, 0.93f), TextAlignmentOptions.Center, false, true);
            UIKit.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1600, 40));

            BuildUtil.Set(hud, "clockText", (TMP_Text)clock);
            BuildUtil.Set(hud, "dayText", (TMP_Text)day);
            BuildUtil.Set(hud, "reviewsText", (TMP_Text)reviews);
            BuildUtil.Set(hud, "scoreText", (TMP_Text)score);
            BuildUtil.Set(hud, "reviewProgressFill", barFill.rectTransform);
            BuildUtil.Set(hud, "buffText", (TMP_Text)buff);
            BuildUtil.Set(hud, "scorePopText", (TMP_Text)pop);
            BuildUtil.Set(hud, "roomGroup", roomGroup);
            BuildUtil.Set(hud, "reticle", reticle);
            BuildUtil.Set(hud, "promptText", (TMP_Text)prompt);
            BuildUtil.Set(hud, "hintText", (TMP_Text)hint);
            BuildUtil.Set(hud, "taskContainer", tasks);
            BuildUtil.Set(hud, "taskPrefab", UIPrefabBuilder.TaskEntry);
            BuildUtil.Set(hud, "wholeGroup", whole);
            BuildUtil.Set(hud, "statusGroup", statusGroup);
        }

        // ================================================================ notifications
        public static void BuildNotifications(Transform parent)
        {
            var canvas = UIKit.Canvas("NotificationCanvas", 20, parent);
            var rt = (RectTransform)canvas.transform;
            var container = UIKit.Rect("Toasts", rt);
            UIKit.Place(container, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -28), new Vector2(470, 600));
            var vl = container.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 10;
            vl.childControlWidth = false;
            vl.childControlHeight = true;
            vl.childForceExpandHeight = false;
            vl.childAlignment = TextAnchor.UpperRight;
            var nm = canvas.gameObject.AddComponent<NotificationManager>();
            BuildUtil.Set(nm, "container", container);
            BuildUtil.Set(nm, "toastPrefab", UIPrefabBuilder.Toast);
        }

        // ================================================================ computer
        public static void BuildComputer(Transform parent)
        {
            var canvas = UIKit.Canvas("ComputerCanvas", 5, parent);
            var crt = (RectTransform)canvas.transform;
            var screen = UIKit.Img(crt, "Screen", BuildUtil.Hex("#06070B"), null, true);
            UIKit.Stretch(screen.rectTransform);
            var group = screen.gameObject.AddComponent<CanvasGroup>();

            var display = UIKit.Img(screen.transform, "Display", UIKit.Bg, UIKit.Rounded, true);
            UIKit.Stretch(display.rectTransform, 30, 26, 30, 26);
            var d = display.transform;

            // top bar
            var top = UIKit.Img(d, "TopBar", BuildUtil.Hex("#141624"), UIKit.Rounded);
            UIKit.TopStrip(top.rectTransform, 0, 72);
            var logo = UIKit.Text(top.transform, "Logo", "<color=#FF5287>My</color>SmallAnimeList", 34, Color.white, TextAlignmentOptions.Left, true);
            UIKit.Stretch(logo.rectTransform, 26, 0, 900, 0);
            var winTitle = UIKit.Text(top.transform, "WindowTitle", "", 22, UIKit.Muted, TextAlignmentOptions.Center);
            UIKit.Stretch(winTitle.rectTransform, 560, 0, 960, 0);
            // clock sits left of the notification column (toasts live in the top-right corner)
            var clock = UIKit.Text(top.transform, "Clock", "08:00 AM", 30, UIKit.Yellow, TextAlignmentOptions.Right, true);
            UIKit.Stretch(clock.rectTransform, 920, 0, 520, 0);

            // taskbar
            var bar = UIKit.Img(d, "Taskbar", BuildUtil.Hex("#141624"), UIKit.Rounded);
            UIKit.BottomStrip(bar.rectTransform, 0, 84);
            Button Tab(string name, string label, float x)
            {
                var b = UIKit.Button(bar.transform, name, label, UIKit.Panel2, 22);
                UIKit.Place((RectTransform)b.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(250, 58));
                return b;
            }
            var browseTab = Tab("Tab_List", "HIT LIST", 22);
            var editorTab = Tab("Tab_Editor", "REVIEW EDITOR", 286);
            var forumTab = Tab("Tab_Forum", "FORUM", 550);
            var profileTab = Tab("Tab_Profile", "PROFILE", 814);
            var badge = UIKit.Img(forumTab.transform, "Badge", BuildUtil.Hex("#FF3B4A"), UIKit.Circle);
            UIKit.Place(badge.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-10, -6), new Vector2(34, 34));
            var badgeText = UIKit.Text(badge.transform, "Count", "!", 20, Color.white, TextAlignmentOptions.Center, true);
            UIKit.Stretch(badgeText.rectTransform);
            var leave = UIKit.Button(bar.transform, "Leave", "LEAVE PC  [ESC]", UIKit.Accent, 22);
            UIKit.Place((RectTransform)leave.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(300, 58));
            var tip = UIKit.Text(bar.transform, "Tip", "Any key = type   |   Esc = leave PC", 18, UIKit.Muted, TextAlignmentOptions.Right);
            UIKit.Stretch(tip.rectTransform, 1080, 0, 340, 0);

            // content
            var content = UIKit.Rect("Content", d);
            UIKit.Stretch(content, 26, 90, 26, 100);

            var browse = BuildBrowse(content);
            var editor = BuildEditor(content);
            var forum = BuildForum(content);
            var profile = BuildProfile(content);

            var cm = canvas.gameObject.AddComponent<ComputerManager>();
            canvas.gameObject.AddComponent<KeyboardTypingInput>();
            BuildUtil.Set(cm, "screenGroup", group);
            BuildUtil.Set(cm, "browseApp", browse);
            BuildUtil.Set(cm, "editorApp", editor);
            BuildUtil.Set(cm, "forumApp", forum);
            BuildUtil.Set(cm, "profileApp", profile);
            BuildUtil.Set(cm, "browseTab", browseTab);
            BuildUtil.Set(cm, "editorTab", editorTab);
            BuildUtil.Set(cm, "forumTab", forumTab);
            BuildUtil.Set(cm, "profileTab", profileTab);
            BuildUtil.Set(cm, "leaveButton", leave);
            BuildUtil.Set(cm, "forumBadge", badge.gameObject);
            BuildUtil.Set(cm, "forumBadgeText", (TMP_Text)badgeText);
            BuildUtil.Set(cm, "clockText", (TMP_Text)clock);
            BuildUtil.Set(cm, "windowTitle", (TMP_Text)winTitle);
            canvas.gameObject.AddComponent<UIClickSounds>();
            foreach (var a in new[] { browse, editor, forum, profile }) a.SetActive(false);
        }

        static GameObject BuildBrowse(RectTransform content)
        {
            var app = UIKit.Rect("App_Browse", content);
            UIKit.Stretch(app);
            var header = UIKit.Text(app, "Header", "TODAY'S HIT LIST", 40, Color.white, TextAlignmentOptions.Left, true);
            UIKit.TopStrip(header.rectTransform, 0, 56);
            var quota = UIKit.Text(app, "Quota", "", 22, UIKit.TextCol, TextAlignmentOptions.Left);
            UIKit.TopStrip(quota.rectTransform, 58, 34);
            var cards = UIKit.Rect("Cards", app);
            UIKit.Stretch(cards, 0, 104, 0, 0);
            var hl = cards.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 20;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = true;
            hl.childForceExpandHeight = true;
            var b = app.gameObject.AddComponent<BrowseApp>();
            BuildUtil.Set(b, "cardContainer", cards);
            BuildUtil.Set(b, "cardPrefab", UIPrefabBuilder.GameCard);
            BuildUtil.Set(b, "headerText", (TMP_Text)header);
            BuildUtil.Set(b, "quotaText", (TMP_Text)quota);
            return app.gameObject;
        }

        static GameObject BuildEditor(RectTransform content)
        {
            var app = UIKit.Rect("App_Editor", content);
            UIKit.Stretch(app);

            // left info column
            var left = UIKit.Img(app, "Info", UIKit.Panel, UIKit.Rounded);
            left.rectTransform.anchorMin = new Vector2(0, 0);
            left.rectTransform.anchorMax = new Vector2(0, 1);
            left.rectTransform.pivot = new Vector2(0, 0.5f);
            left.rectTransform.offsetMin = new Vector2(0, 0);
            left.rectTransform.offsetMax = new Vector2(470, 0);
            var coverBg = UIKit.Img(left.transform, "CoverBg", UIKit.Bg, UIKit.RoundedSmall);
            UIKit.TopStrip(coverBg.rectTransform, 18, 400, 18, 18);
            var cover = UIKit.Img(coverBg.transform, "Cover", Color.white);
            cover.preserveAspect = true;
            UIKit.Stretch(cover.rectTransform, 6, 6, 6, 6);
            var title = UIKit.Text(left.transform, "Title", "Title", 28, Color.white);
            title.fontStyle = FontStyles.Bold;
            UIKit.TopStrip(title.rectTransform, 430, 76, 20, 20);
            var meta = UIKit.Text(left.transform, "Meta", "", 19, UIKit.Muted);
            UIKit.TopStrip(meta.rectTransform, 508, 56, 20, 20);
            var desc = UIKit.Text(left.transform, "Description", "", 19, UIKit.TextCol);
            UIKit.Stretch(desc.rectTransform, 20, 570, 20, 16);
            desc.overflowMode = TextOverflowModes.Ellipsis;

            // right editor column
            var right = UIKit.Rect("Editor", app);
            UIKit.Stretch(right, 494, 0, 0, 0);
            var label = UIKit.Text(right, "Label", "WRITE YOUR REVIEW  <size=70%><color=#9AA0AE>(the keyboard knows what you mean)</color></size>", 26, Color.white, TextAlignmentOptions.Left, true);
            UIKit.TopStrip(label.rectTransform, 0, 40);
            var box = UIKit.Img(right, "TextBox", BuildUtil.Hex("#08090E"), UIKit.Rounded);
            UIKit.Stretch(box.rectTransform, 0, 48, 0, 196);
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.32f, 0.53f, 0.25f);
            var mask = UIKit.Rect("Mask", box.transform);
            UIKit.Stretch(mask, 26, 22, 26, 22);
            mask.gameObject.AddComponent<RectMask2D>();
            var review = UIKit.Text(mask, "ReviewText", "", 27, UIKit.TextCol, TextAlignmentOptions.BottomLeft);
            UIKit.Stretch(review.rectTransform);
            review.lineSpacing = 6;

            var status = UIKit.Text(right, "Status", "", 22, UIKit.Muted, TextAlignmentOptions.Left);
            UIKit.BottomStrip(status.rectTransform, 150, 34);
            var pbg = UIKit.Img(right, "ProgressBg", UIKit.Panel2, UIKit.RoundedSmall);
            UIKit.BottomStrip(pbg.rectTransform, 98, 42);
            var pfill = UIKit.Img(pbg.transform, "Fill", UIKit.Accent, UIKit.RoundedSmall);
            pfill.rectTransform.anchorMin = Vector2.zero;
            pfill.rectTransform.anchorMax = new Vector2(0, 1);
            pfill.rectTransform.offsetMin = Vector2.zero;
            pfill.rectTransform.offsetMax = Vector2.zero;
            var ptext = UIKit.Text(pbg.transform, "ProgressText", "0 / 100", 22, Color.white, TextAlignmentOptions.Center, true);
            UIKit.Stretch(ptext.rectTransform);

            var back = UIKit.Button(right, "Back", "< BACK TO LIST", UIKit.Panel2, 22);
            UIKit.Place((RectTransform)back.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(330, 76));
            var submit = UIKit.Button(right, "Submit", "SUBMIT REVIEW", UIKit.Accent, 28);
            UIKit.Place((RectTransform)submit.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(440, 76));

            var e = app.gameObject.AddComponent<ReviewEditorApp>();
            BuildUtil.Set(e, "cover", cover);
            BuildUtil.Set(e, "titleText", (TMP_Text)title);
            BuildUtil.Set(e, "metaText", (TMP_Text)meta);
            BuildUtil.Set(e, "descriptionText", (TMP_Text)desc);
            BuildUtil.Set(e, "reviewText", (TMP_Text)review);
            BuildUtil.Set(e, "progressText", (TMP_Text)ptext);
            BuildUtil.Set(e, "statusText", (TMP_Text)status);
            BuildUtil.Set(e, "progressFill", pfill.rectTransform);
            BuildUtil.Set(e, "progressFillImage", pfill);
            BuildUtil.Set(e, "submitButton", submit);
            BuildUtil.Set(e, "backButton", back);
            return app.gameObject;
        }

        static GameObject BuildForum(RectTransform content)
        {
            var app = UIKit.Rect("App_Forum", content);
            UIKit.Stretch(app);

            // ---- feed
            var feed = UIKit.Rect("FeedView", app);
            UIKit.Stretch(feed);
            var feedTitle = UIKit.Text(feed, "Title", "NOTIFICATIONS  <size=60%><color=#9AA0AE>replies to your reviews show up here</color></size>", 36, Color.white, TextAlignmentOptions.Left, true);
            UIKit.TopStrip(feedTitle.rectTransform, 0, 54);
            var feedScroll = UIKit.Scroll(feed, "FeedScroll", out var feedContent, 10, 4);
            UIKit.Stretch((RectTransform)feedScroll.transform, 0, 64, 0, 0);
            var empty = UIKit.Text(feed, "Empty", "No drama yet. Go write a review and the haters will come.", 26, UIKit.Muted, TextAlignmentOptions.Center);
            UIKit.Stretch(empty.rectTransform, 0, 200, 0, 200);

            // ---- thread
            var thread = UIKit.Rect("ThreadView", app);
            UIKit.Stretch(thread);
            var threadTitle = UIKit.Text(thread, "ThreadTitle", "RE: Your review", 32, Color.white, TextAlignmentOptions.Left);
            threadTitle.fontStyle = FontStyles.Bold;
            UIKit.TopStrip(threadTitle.rectTransform, 0, 46);
            var pips = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                pips[i] = UIKit.Img(thread, "Pip_" + i, UIKit.Panel2, UIKit.RoundedSmall);
                UIKit.Place(pips[i].rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 78, -58), new Vector2(70, 16));
            }
            var esc = UIKit.Text(thread, "Escalation", "ESCALATION 1/5", 22, UIKit.TextCol, TextAlignmentOptions.Left, true);
            UIKit.Place(esc.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(410, -50), new Vector2(760, 34));
            var meterBg = UIKit.Img(thread, "MeterBg", UIKit.Panel2, UIKit.RoundedSmall);
            meterBg.rectTransform.anchorMin = new Vector2(1, 1);
            meterBg.rectTransform.anchorMax = new Vector2(1, 1);
            meterBg.rectTransform.pivot = new Vector2(1, 1);
            meterBg.rectTransform.anchoredPosition = new Vector2(-70, -54);
            meterBg.rectTransform.sizeDelta = new Vector2(520, 20);
            var meterFill = UIKit.Img(meterBg.transform, "Fill", UIKit.Accent, UIKit.RoundedSmall);
            meterFill.rectTransform.anchorMin = new Vector2(0.5f, 0);
            meterFill.rectTransform.anchorMax = new Vector2(0.5f, 1);
            meterFill.rectTransform.offsetMin = Vector2.zero;
            meterFill.rectTransform.offsetMax = Vector2.zero;
            var mid = UIKit.Img(meterBg.transform, "Mid", Color.white);
            UIKit.Place(mid.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3, 28));
            var them = UIKit.Text(thread, "ThemLabel", "THEM", 18, BuildUtil.Hex("#66A0FF"), TextAlignmentOptions.Right, true);
            UIKit.Place(them.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-598, -50), new Vector2(90, 28));
            var you = UIKit.Text(thread, "YouLabel", "YOU", 18, UIKit.Accent, TextAlignmentOptions.Left, true);
            UIKit.Place(you.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -50), new Vector2(62, 28));
            var meterText = UIKit.Text(thread, "MeterText", "", 18, UIKit.Muted, TextAlignmentOptions.Center);
            meterText.rectTransform.anchorMin = new Vector2(1, 1);
            meterText.rectTransform.anchorMax = new Vector2(1, 1);
            meterText.rectTransform.pivot = new Vector2(1, 1);
            meterText.rectTransform.anchoredPosition = new Vector2(-70, -78);
            meterText.rectTransform.sizeDelta = new Vector2(520, 26);

            var threadScroll = UIKit.Scroll(thread, "ThreadScroll", out var threadContent, 10, 4);
            UIKit.Stretch((RectTransform)threadScroll.transform, 0, 112, 0, 330);
            var typing = UIKit.Text(thread, "Typing", "", 20, UIKit.Muted, TextAlignmentOptions.Left);
            UIKit.BottomStrip(typing.rectTransform, 296, 30);

            var options = UIKit.Rect("Options", thread);
            UIKit.BottomStrip(options, 76, 216);
            var grid = options.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(903, 100);
            grid.spacing = new Vector2(14, 14);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            var timer = UIKit.Text(thread, "Timer", "", 20, UIKit.Muted, TextAlignmentOptions.Left);
            UIKit.BottomStrip(timer.rectTransform, 0, 64, 0, 460);
            timer.alignment = TextAlignmentOptions.MidlineLeft;
            var dis = UIKit.Button(thread, "Disengage", "IGNORE & DISENGAGE", UIKit.Panel2, out var disLabel, 22);
            UIKit.Place((RectTransform)dis.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(420, 64));

            // ---- ban
            var ban = UIKit.Rect("BanView", app);
            UIKit.Stretch(ban);
            var banBg = UIKit.Img(ban, "Bg", new Color(0.25f, 0.04f, 0.07f, 0.9f), UIKit.Rounded);
            UIKit.Stretch(banBg.rectTransform, 200, 120, 200, 120);
            var banText = UIKit.Text(banBg.transform, "BanText", "BANNED", 60, BuildUtil.Hex("#FF5C5C"), TextAlignmentOptions.Center, true);
            UIKit.Stretch(banText.rectTransform, 40, 40, 40, 40);

            var f = app.gameObject.AddComponent<ForumApp>();
            BuildUtil.Set(f, "feedView", feed.gameObject);
            BuildUtil.Set(f, "threadView", thread.gameObject);
            BuildUtil.Set(f, "banView", ban.gameObject);
            BuildUtil.Set(f, "feedContainer", feedContent);
            BuildUtil.Set(f, "feedEmptyText", (TMP_Text)empty);
            BuildUtil.Set(f, "threadTitle", (TMP_Text)threadTitle);
            BuildUtil.Set(f, "threadContainer", threadContent);
            BuildUtil.Set(f, "threadScroll", threadScroll);
            BuildUtil.Set(f, "optionsContainer", options);
            BuildUtil.Set(f, "optionPrefab", UIPrefabBuilder.ResponseButton);
            BuildUtil.Set(f, "disengageButton", dis);
            BuildUtil.Set(f, "disengageLabel", (TMP_Text)disLabel);
            BuildUtil.Set(f, "typingText", (TMP_Text)typing);
            BuildUtil.Set(f, "timerText", (TMP_Text)timer);
            BuildUtil.Set(f, "escalationText", (TMP_Text)esc);
            BuildUtil.Set(f, "escalationPips", pips);
            BuildUtil.Set(f, "meterFill", meterFill.rectTransform);
            BuildUtil.Set(f, "meterText", (TMP_Text)meterText);
            BuildUtil.Set(f, "banText", (TMP_Text)banText);
            BuildUtil.Set(f, "messagePrefab", UIPrefabBuilder.ForumMessage);
            return app.gameObject;
        }

        static GameObject BuildProfile(RectTransform content)
        {
            var app = UIKit.Rect("App_Profile", content);
            UIKit.Stretch(app);
            var banner = UIKit.Img(app, "Banner", BuildUtil.Hex("#2A1630"), UIKit.Rounded);
            UIKit.TopStrip(banner.rectTransform, 0, 200);
            var avatar = UIKit.Img(banner.transform, "Avatar", UIKit.Accent, UIKit.Circle);
            UIKit.Place(avatar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(150, 150));
            var initial = UIKit.Text(avatar.transform, "Initial", "X", 80, UIKit.Bg, TextAlignmentOptions.Center, true);
            UIKit.Stretch(initial.rectTransform);
            var name = UIKit.Text(banner.transform, "Name", "", 42, Color.white, TextAlignmentOptions.Left, true);
            UIKit.Stretch(name.rectTransform, 220, 30, 40, 30);
            name.alignment = TextAlignmentOptions.MidlineLeft;

            var today = UIKit.Img(app, "TodayPanel", UIKit.Panel, UIKit.Rounded);
            today.rectTransform.anchorMin = new Vector2(0, 0);
            today.rectTransform.anchorMax = new Vector2(0.5f, 1);
            today.rectTransform.offsetMin = new Vector2(0, 0);
            today.rectTransform.offsetMax = new Vector2(-12, -220);
            var todayText = UIKit.Text(today.transform, "Text", "", 25, UIKit.TextCol);
            UIKit.Stretch(todayText.rectTransform, 30, 24, 30, 20);
            todayText.lineSpacing = 12;

            var life = UIKit.Img(app, "LifetimePanel", UIKit.Panel, UIKit.Rounded);
            life.rectTransform.anchorMin = new Vector2(0.5f, 0);
            life.rectTransform.anchorMax = new Vector2(1, 1);
            life.rectTransform.offsetMin = new Vector2(12, 0);
            life.rectTransform.offsetMax = new Vector2(0, -220);
            var lifeText = UIKit.Text(life.transform, "Text", "", 25, UIKit.TextCol);
            UIKit.Stretch(lifeText.rectTransform, 30, 24, 30, 20);
            lifeText.lineSpacing = 12;

            var p = app.gameObject.AddComponent<ProfileApp>();
            BuildUtil.Set(p, "nameText", (TMP_Text)name);
            BuildUtil.Set(p, "todayText", (TMP_Text)todayText);
            BuildUtil.Set(p, "lifetimeText", (TMP_Text)lifeText);
            return app.gameObject;
        }

        // ================================================================ menus (bedroom scene)
        public static GameUIRefs BuildGameMenus(Transform parent)
        {
            var refs = new GameUIRefs();
            var canvas = UIKit.Canvas("MenuCanvas", 30, parent);
            var rt = (RectTransform)canvas.transform;

            // ---- day intro
            var introRoot = UIKit.Rect("DayIntro", rt);
            UIKit.Stretch(introRoot);
            var intro = introRoot.gameObject.AddComponent<DayIntroPanel>();
            var introDim = UIKit.Dimmer(introRoot, "Root", new Color(0.03f, 0.02f, 0.06f, 0.9f));
            var dayText = UIKit.Text(introDim.transform, "Day", "DAY 1", 120, Color.white, TextAlignmentOptions.Center, true);
            UIKit.Place(dayText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1400, 300));
            dayText.color = UIKit.Accent;
            var tagline = UIKit.Text(introDim.transform, "Tagline", "", 32, UIKit.TextCol, TextAlignmentOptions.Center);
            tagline.fontStyle = FontStyles.Italic;
            UIKit.Place(tagline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1400, 60));
            var objective = UIKit.Text(introDim.transform, "Objective", "", 28, Color.white, TextAlignmentOptions.Center);
            UIKit.Place(objective.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(1500, 260));
            var start = UIKit.Button(introDim.transform, "Start", "START THE DAY", UIKit.Accent, 34);
            UIKit.Place((RectTransform)start.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -330), new Vector2(480, 90));
            BuildUtil.Set(intro, "root", introDim.gameObject);
            BuildUtil.Set(intro, "dayText", (TMP_Text)dayText);
            BuildUtil.Set(intro, "taglineText", (TMP_Text)tagline);
            BuildUtil.Set(intro, "objectiveText", (TMP_Text)objective);
            BuildUtil.Set(intro, "startButton", start);
            refs.intro = intro;

            // ---- results
            var resRoot = UIKit.Rect("DayResults", rt);
            UIKit.Stretch(resRoot);
            var res = resRoot.gameObject.AddComponent<DayResultsPanel>();
            var resDim = UIKit.Dimmer(resRoot, "Root", new Color(0.03f, 0.02f, 0.06f, 0.92f));
            var card = UIKit.Card(resDim.transform, "Card", new Vector2(1560, 900));
            var header = UIKit.Text(card.transform, "Header", "DAY 1 - MIDNIGHT", 46, Color.white, TextAlignmentOptions.Center, true);
            UIKit.TopStrip(header.rectTransform, 36, 64);
            var outcome = UIKit.Text(card.transform, "Outcome", "VICTORY", 72, UIKit.Green, TextAlignmentOptions.Center, true);
            UIKit.TopStrip(outcome.rectTransform, 108, 150);
            var statsL = UIKit.Text(card.transform, "StatsLeft", "", 28, UIKit.TextCol);
            statsL.lineSpacing = 16;
            UIKit.Place(statsL.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(90, -300), new Vector2(520, 420));
            var statsR = UIKit.Text(card.transform, "StatsRight", "", 28, UIKit.TextCol);
            statsR.lineSpacing = 16;
            UIKit.Place(statsR.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(640, -300), new Vector2(420, 420));
            var rankBg = UIKit.Img(card.transform, "RankBg", UIKit.Panel, UIKit.Rounded);
            UIKit.Place(rankBg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70, -290), new Vector2(400, 440));
            var rank = UIKit.Text(rankBg.transform, "Rank", "", 52, Color.white, TextAlignmentOptions.Center, true);
            UIKit.Stretch(rank.rectTransform, 20, 24, 20, 20);
            var primary = UIKit.Button(card.transform, "Primary", "NEXT DAY", UIKit.Accent, out var primaryL, 30);
            UIKit.Place((RectTransform)primary.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(20, 50), new Vector2(440, 84));
            var menu = UIKit.Button(card.transform, "Menu", "MAIN MENU", UIKit.Panel2, 28);
            UIKit.Place((RectTransform)menu.transform, new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(-20, 50), new Vector2(360, 84));
            BuildUtil.Set(res, "root", resDim.gameObject);
            BuildUtil.Set(res, "headerText", (TMP_Text)header);
            BuildUtil.Set(res, "outcomeText", (TMP_Text)outcome);
            BuildUtil.Set(res, "statsLeftText", (TMP_Text)statsL);
            BuildUtil.Set(res, "statsRightText", (TMP_Text)statsR);
            BuildUtil.Set(res, "rankText", (TMP_Text)rank);
            BuildUtil.Set(res, "primaryButton", primary);
            BuildUtil.Set(res, "primaryLabel", (TMP_Text)primaryL);
            BuildUtil.Set(res, "menuButton", menu);
            refs.results = res;

            // ---- pause
            var pauseRoot = UIKit.Rect("PauseMenu", rt);
            UIKit.Stretch(pauseRoot);
            var pause = pauseRoot.gameObject.AddComponent<PauseMenu>();
            var pauseDim = UIKit.Dimmer(pauseRoot, "Root", new Color(0.03f, 0.02f, 0.06f, 0.8f));
            var pTitle = UIKit.Text(pauseDim.transform, "Title", "PAUSED", 96, UIKit.Accent, TextAlignmentOptions.Center, true);
            UIKit.Place(pTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1000, 130));
            var pSub = UIKit.Text(pauseDim.transform, "Sub", "The internet will still be wrong when you get back.", 26, UIKit.Muted, TextAlignmentOptions.Center);
            UIKit.Place(pSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1200, 40));
            Button PBtn(string n, string label, float y, Color c)
            {
                var b = UIKit.Button(pauseDim.transform, n, label, c, 30);
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(480, 80));
                return b;
            }
            var resume = PBtn("Resume", "RESUME", 140, UIKit.Accent);
            var settingsB = PBtn("Settings", "SETTINGS", 40, UIKit.Panel2);
            var restart = PBtn("Restart", "RESTART DAY", -60, UIKit.Panel2);
            var mainMenu = PBtn("MainMenu", "MAIN MENU", -160, UIKit.Panel2);
            var quit = PBtn("Quit", "QUIT GAME", -260, UIKit.Panel2);
            refs.pause = pause;

            // ---- settings + confirm (prefab instances, on top)
            var settings = ((GameObject)PrefabUtility.InstantiatePrefab(UIPrefabBuilder.SettingsPanel, rt)).GetComponent<SettingsPanel>();
            var confirm = ((GameObject)PrefabUtility.InstantiatePrefab(UIPrefabBuilder.ConfirmDialog, rt)).GetComponent<ConfirmDialog>();
            UIKit.Stretch((RectTransform)settings.transform);
            UIKit.Stretch((RectTransform)confirm.transform);
            refs.confirm = confirm;

            BuildUtil.Set(pause, "root", pauseDim.gameObject);
            BuildUtil.Set(pause, "resumeButton", resume);
            BuildUtil.Set(pause, "settingsButton", settingsB);
            BuildUtil.Set(pause, "restartButton", restart);
            BuildUtil.Set(pause, "mainMenuButton", mainMenu);
            BuildUtil.Set(pause, "quitButton", quit);
            BuildUtil.Set(pause, "settings", settings);
            BuildUtil.Set(pause, "confirm", confirm);

            canvas.gameObject.AddComponent<UIClickSounds>();
            return refs;
        }

        // ================================================================ fader
        public static void BuildFader(Transform parent)
        {
            var canvas = UIKit.Canvas("FaderCanvas", 100, parent);
            var img = UIKit.Img(canvas.transform, "Black", Color.black, null, true);
            UIKit.Stretch(img.rectTransform);
            var group = img.gameObject.AddComponent<CanvasGroup>();
            var fader = canvas.gameObject.AddComponent<ScreenFader>();
            BuildUtil.Set(fader, "group", group);
        }

        // ================================================================ main menu
        public static void BuildMainMenu(Transform parent, CampaignConfig campaign)
        {
            var canvas = UIKit.Canvas("MainMenuCanvas", 10, parent);
            var rt = (RectTransform)canvas.transform;

            var shade = UIKit.Img(rt, "LeftShade", new Color(0.03f, 0.02f, 0.07f, 0.78f));
            shade.rectTransform.anchorMin = new Vector2(0, 0);
            shade.rectTransform.anchorMax = new Vector2(0, 1);
            shade.rectTransform.pivot = new Vector2(0, 0.5f);
            shade.rectTransform.offsetMin = Vector2.zero;
            shade.rectTransform.offsetMax = new Vector2(900, 0);

            var title = UIKit.Text(rt, "Title", "CERTIFIED\nHATER", 128, UIKit.Accent, TextAlignmentOptions.TopLeft, true);
            UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -90), new Vector2(900, 320));
            title.lineSpacing = -18;
            var sub = UIKit.Text(rt, "Subtitle", "ANIME FORUM TROLLPOSTING SIMULATOR", 26, UIKit.Yellow, TextAlignmentOptions.TopLeft, true);
            UIKit.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(116, -400), new Vector2(900, 40));

            var buttons = UIKit.Rect("MainButtons", rt);
            UIKit.Place(buttons, new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 110), new Vector2(520, 470));
            var vl = buttons.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 14;
            vl.childControlWidth = true;
            vl.childControlHeight = false;
            vl.childForceExpandHeight = false;
            vl.childAlignment = TextAnchor.LowerLeft;
            Button MBtn(string n, string label, Color c, out TextMeshProUGUI l)
            {
                var b = UIKit.Button(buttons, n, label, c, out l, 30);
                ((RectTransform)b.transform).sizeDelta = new Vector2(520, 80);
                return b;
            }
            var cont = MBtn("Continue", "CONTINUE", UIKit.Panel2, out var contL);
            var start = MBtn("Start", "START GAME", UIKit.Accent, out _);
            var settingsB = MBtn("Settings", "SETTINGS", UIKit.Panel2, out _);
            var credits = MBtn("Credits", "CREDITS", UIKit.Panel2, out _);
            var exit = MBtn("Exit", "EXIT GAME", UIKit.Panel2, out _);

            var footer = UIKit.Text(rt, "Footer", "v1.0  |  A week of hate. 5 days. 25 games. 0 mercy.", 18, UIKit.Muted, TextAlignmentOptions.BottomRight);
            UIKit.Place(footer.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 24), new Vector2(900, 30));

            // credits
            var creditsRoot = UIKit.Dimmer(rt, "Credits", new Color(0.03f, 0.02f, 0.06f, 0.92f));
            var cc = UIKit.Card(creditsRoot.transform, "Card", new Vector2(1300, 880));
            var cTitle = UIKit.Text(cc.transform, "Title", "CREDITS", 56, UIKit.Accent, TextAlignmentOptions.Center, true);
            UIKit.TopStrip(cTitle.rectTransform, 30, 70);
            var cBody = UIKit.Text(cc.transform, "Body", CreditsText, 22, UIKit.TextCol, TextAlignmentOptions.Top);
            UIKit.Stretch(cBody.rectTransform, 60, 116, 60, 130);
            cBody.lineSpacing = 6;
            var cBack = UIKit.Button(cc.transform, "Back", "BACK", UIKit.Accent, 28);
            UIKit.Place((RectTransform)cBack.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(340, 74));

            var settings = ((GameObject)PrefabUtility.InstantiatePrefab(UIPrefabBuilder.SettingsPanel, rt)).GetComponent<SettingsPanel>();
            var confirm = ((GameObject)PrefabUtility.InstantiatePrefab(UIPrefabBuilder.ConfirmDialog, rt)).GetComponent<ConfirmDialog>();
            UIKit.Stretch((RectTransform)settings.transform);
            UIKit.Stretch((RectTransform)confirm.transform);

            var mm = canvas.gameObject.AddComponent<MainMenu>();
            BuildUtil.Set(mm, "campaign", campaign);
            BuildUtil.Set(mm, "mainButtons", buttons.gameObject);
            BuildUtil.Set(mm, "continueButton", cont);
            BuildUtil.Set(mm, "continueLabel", (TMP_Text)contL);
            BuildUtil.Set(mm, "startButton", start);
            BuildUtil.Set(mm, "settingsButton", settingsB);
            BuildUtil.Set(mm, "creditsButton", credits);
            BuildUtil.Set(mm, "exitButton", exit);
            BuildUtil.Set(mm, "creditsRoot", creditsRoot.gameObject);
            BuildUtil.Set(mm, "creditsBackButton", cBack);
            BuildUtil.Set(mm, "settings", settings);
            BuildUtil.Set(mm, "confirm", confirm);
            canvas.gameObject.AddComponent<UIClickSounds>();
        }

        const string CreditsText =
            "<b>CERTIFIED HATER: Anime Forum Trollposting Simulator</b>\n" +
            "A game about writing terrible reviews of games that do not exist.\n\n" +
            "<color=#FFD54A>3D MODELS, UI & SOUND EFFECTS</color>\n" +
            "Kenney (www.kenney.nl) - Furniture Kit, Food Kit, UI Pack, Interface Sounds,\nImpact Sounds, RPG Audio, Music Jingles  -  CC0\n\n" +
            "<color=#FFD54A>AUDIO (OpenGameArt.org, CC0)</color>\n" +
            "Keyboard Soundpack #1 - unicaegames  |  7 Eating Crunches - StarNinjas\n" +
            "8 Wet Squish, Slurp Impacts - qubodup  |  Chill Lofi Inspired (music) - omfgdude\n" +
            "AMB Rain Loop 1 - Kresiek The Furry  |  30 CC0 SFX Loops - rubberduck\n\n" +
            "<color=#FFD54A>FONTS</color>\n" +
            "Kenney Future (CC0)  |  Liberation Sans (SIL OFL, via TextMesh Pro)\n\n" +
            "<color=#FFD54A>ORIGINAL ART</color>\n" +
            "Game covers, posters and skyline generated for this project (Tools/generate_art.py)\n\n" +
            "<color=#FFD54A>ENGINE</color>\n" +
            "Unity 6 - Universal Render Pipeline, Input System, TextMesh Pro\n\n" +
            "<color=#9AA0AE>All games, studios and usernames are fictional. No anime was harmed.</color>";
    }
}
