using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CertifiedHater.Tests
{
    /// <summary>
    /// End-to-end play mode tests that drive the real Bedroom scene.
    /// Set the CH_SCREENSHOT_DIR environment variable to also capture screenshots.
    /// </summary>
    public class GameplayTests
    {
        Keyboard keyboard;

        // ---------------------------------------------------------------- setup
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            GameSession.NewCampaign();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameSession.ClearSave();
            GameSession.ResetBonusDay();
            yield return null;
        }

        IEnumerator LoadBedroomAndStart()
        {
            SceneManager.LoadScene(SceneLoader.GameScene);
            yield return null;
            yield return null;
            var gm = GameManager.Instance;
            Assert.IsNotNull(gm, "GameManager missing");
            Assert.AreEqual(GamePhase.Intro, gm.Phase, "Day should begin on the intro card");
            Assert.IsFalse(TimeManager.Instance.Running, "Clock must not run during the intro");
            var intro = Object.FindAnyObjectByType<DayIntroPanel>();
            F<Button>(intro, "startButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual(GamePhase.Playing, gm.Phase);
            Assert.IsTrue(TimeManager.Instance.Running);
        }

        // ---------------------------------------------------------------- tests
        [UnityTest]
        public IEnumerator ReviewLoop_TypeWithAnyKeys_SubmitAndLeavePc()
        {
            SceneManager.LoadScene(SceneLoader.GameScene);
            yield return null;
            yield return null;
            yield return Shot("01_day_intro");
            var intro = Object.FindAnyObjectByType<DayIntroPanel>();
            F<Button>(intro, "startButton").onClick.Invoke();
            yield return null;

            var tm = TimeManager.Instance;
            float m0 = tm.CurrentMinutes;
            yield return new WaitForSeconds(1f);
            Assert.Greater(tm.CurrentMinutes, m0, "Clock should advance while playing");
            yield return Shot("02_room");

            var player = PlayerController.Instance;
            player.SitDown(true);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(player.IsOnComputer, "Player should be on the computer");
            Assert.IsTrue(ComputerManager.Instance.IsOpen);
            Assert.AreEqual(ComputerApp.Browse, ComputerManager.Instance.CurrentApp);
            yield return null;
            yield return Shot("03_browse");

            var cards = Object.FindObjectsByType<GameCardUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Assert.AreEqual(5, cards.Length, "5 games per day");
            var rm = ReviewManager.Instance;
            Button first = null;
            foreach (var c in cards) if (F<TMPro.TMP_Text>(c, "titleText").text == rm.Reviews[0].game.title) first = F<Button>(c, "button");
            first.onClick.Invoke();
            yield return null;
            Assert.AreEqual(0, rm.ActiveIndex);
            Assert.AreEqual(ComputerApp.Editor, ComputerManager.Instance.CurrentApp);

            // Typing: the actual key does not matter. Tab/Escape are excluded.
            int required = rm.Active.required;
            Key[] keys = { Key.A, Key.Q, Key.Z, Key.Space, Key.Digit7, Key.Enter, Key.E, Key.M, Key.LeftArrow, Key.Slash };
            for (int i = 0; i < required + 3; i++)
            {
                yield return Press(keys[i % keys.Length]);
                if (i == 40) yield return Shot("04_editor_typing");
            }
            Assert.IsTrue(rm.Active.Ready, $"Review should be ready after {required + 3} keypresses (progress {rm.Active.progress})");
            Assert.Greater(rm.Active.text.Length, required, "Generated review text should grow with each keypress");
            Assert.GreaterOrEqual(ScoreManager.Instance.Stats.keyPresses, required);
            yield return Shot("05_editor_ready");

            var editor = Object.FindAnyObjectByType<ReviewEditorApp>();
            F<Button>(editor, "submitButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual(1, rm.CompletedCount);
            Assert.AreEqual(1, ScoreManager.Instance.Stats.reviewsCompleted);
            Assert.IsTrue(rm.Reviews[0].submitted);
            Assert.AreEqual(ComputerApp.Browse, ComputerManager.Instance.CurrentApp);
            yield return Shot("06_browse_after_submit");

            // Escape leaves the PC (back to seated) without pausing, Space stands up
            yield return Press(Key.Escape);
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(player.IsSeated, "Escape should leave the PC");
            Assert.AreEqual(GamePhase.Playing, GameManager.Instance.Phase, "Leaving the PC must not open the pause menu");
            yield return Shot("07_seated");
            yield return Press(Key.Space);
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(player.IsFreeRoam, "Space should stand up");

            // Escape away from the PC pauses
            yield return Press(Key.Escape);
            Assert.AreEqual(GamePhase.Paused, GameManager.Instance.Phase, "Escape in free roam should pause");
            GameManager.Instance.Resume();
        }

        [UnityTest]
        public IEnumerator Placeholders_AlwaysFilled_EvenInCaps()
        {
            yield return LoadBedroomAndStart();

            // Any case works, the value follows the token's case, {game} == {title}, unknown tokens lose their brackets
            Assert.AreEqual("ETERNAL WAIFU / Eternal Waifu / Eternal Waifu / Studio Mid / xX_Bob_Xx / mystery",
                TextTokens.Fill("{TITLE} / {title} / {Game} / {studio} / {user} / {mystery}", "Eternal Waifu", "Studio Mid", "xX_Bob_Xx"));

            // The bug: heated review phrases are shouted in caps, which turned {title} into {TITLE}
            var rm = ReviewManager.Instance;
            var nextPhrase = typeof(ReviewManager).GetMethod("NextPhrase", BindingFlags.Instance | BindingFlags.NonPublic);
            int checkedRoasts = 0;
            foreach (var day in GameManager.Instance.Campaign.days)
            foreach (var game in day.games)
            {
                for (int i = 0; i < game.signatureRoasts.Length; i++)
                {
                    // cursor % 3 == 1 picks signature roast (cursor / 3); progress 95 % shouts it in caps
                    var st = new ReviewState { game = game, required = 100, progress = 95, phraseCursor = i * 3 + 1 };
                    string phrase = (string)nextPhrase.Invoke(rm, new object[] { st });
                    StringAssert.DoesNotContain("{", phrase, game.title);
                    StringAssert.DoesNotContain("}", phrase, game.title);
                    if (game.signatureRoasts[i].Contains("{title}"))
                    {
                        StringAssert.Contains(game.title.ToUpperInvariant(), phrase, "Shouted phrase names the game");
                        checkedRoasts++;
                    }
                }
            }
            Assert.Greater(checkedRoasts, 0, "Some roasts use {title}");

            // All content only uses placeholders the game knows how to fill
            var assets = new List<object>();
            foreach (var day in GameManager.Instance.Campaign.days) assets.AddRange(day.games);
            assets.Add(F<ScriptableObject>(rm, "phraseSet"));
            var am = ArgumentManager.Instance;
            assets.Add(am.Config);
            assets.AddRange(am.Config.scenarios);
            var dm = DistractionManager.Instance;
            assets.AddRange(F<DistractionEventDefinition[]>(dm, "randomEvents"));
            assets.Add(F<DistractionEventDefinition>(dm, "emptyBinEvent"));
            var bad = new List<string>();
            foreach (var asset in assets) ScanTokens(asset, asset is Object o ? o.name : asset.GetType().Name, bad, 0);
            Assert.IsEmpty(bad, "Unknown placeholders: " + string.Join(", ", bad));
        }

        static void ScanTokens(object obj, string path, List<string> bad, int depth)
        {
            if (obj == null || depth > 3) return;
            foreach (var fi in obj.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                object v = fi.GetValue(obj);
                if (v == null || v is Object) continue;
                if (v is string s) Check(s, path + "." + fi.Name, bad);
                else if (v is System.Collections.IEnumerable list)
                {
                    int i = 0;
                    foreach (var item in list)
                    {
                        string p = $"{path}.{fi.Name}[{i++}]";
                        if (item is string si) Check(si, p, bad);
                        else if (item != null && !(item is Object) && item.GetType().IsClass) ScanTokens(item, p, bad, depth + 1);
                    }
                }
                else if (fi.FieldType.IsClass && fi.FieldType.IsSerializable) ScanTokens(v, path + "." + fi.Name, bad, depth + 1);
            }
        }

        static void Check(string text, string where, List<string> bad)
        {
            if (!TextTokens.OnlyKnownTokens(text, out string unknown)) bad.Add($"{where}: {unknown}");
        }

        [UnityTest]
        public IEnumerator ForumVariety_EmptyWrappers_DayEndJingles()
        {
            yield return LoadBedroomAndStart();
            DistractionManager.Instance.Stop();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

            // 1. More replies and opponent lines, and no back-to-back repeats
            var am = ArgumentManager.Instance;
            var cfg = am.Config;
            Assert.GreaterOrEqual(cfg.responses.Length, 50, "Reply pool");
            foreach (var sc in cfg.scenarios)
            {
                Assert.GreaterOrEqual(sc.pushLines.Length, 9, sc.opponentName);
                Assert.GreaterOrEqual(sc.insultLines.Length, 7, sc.opponentName);
                Assert.GreaterOrEqual(sc.followUpLines.Length, 7, sc.opponentName);
            }
            var texts = new HashSet<string>();
            foreach (var r in cfg.responses) Assert.IsTrue(texts.Add(r.text), "Duplicate reply: " + r.text);

            am.StartArgument(cfg.scenarios[0]);
            var roll = typeof(ArgumentManager).GetMethod("RollOptions", flags);
            var seen = new List<List<ArgumentResponse>>();
            for (int i = 0; i < 6; i++)
            {
                roll.Invoke(am, null);
                var now = new List<ArgumentResponse>(am.Current.options);
                Assert.AreEqual(cfg.optionsPerRound, now.Count);
                foreach (var earlier in seen)
                    foreach (var r in now)
                        Assert.IsFalse(earlier.Contains(r), "A reply came back within 5 rounds: " + r.text);
                seen.Add(now);
            }
            var pickFresh = typeof(ArgumentManager).GetMethod("PickFresh", flags);
            var push = cfg.scenarios[0].pushLines;
            var recent = new List<string>();
            for (int i = 0; i < 40; i++)
            {
                string line = (string)pickFresh.Invoke(am, new object[] { push });
                Assert.IsFalse(recent.Contains(line), "Opponent repeated a line too soon: " + line);
                recent.Add(line);
                if (recent.Count > push.Length / 2) recent.RemoveAt(0);
            }

            // 2. Wrappers are empty: the chocolate-free meshes are used everywhere
            var trashDef = FindDef("Throw Trash") as SpawnItemDistraction;
            int wrappers = 0;
            foreach (var prefab in trashDef.itemPrefabs)
                foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && mf.sharedMesh.name.Contains("wrapper"))
                    {
                        StringAssert.EndsWith("-empty", mf.sharedMesh.name, prefab.name + " still shows candy");
                        wrappers++;
                    }
            var smallBin = Object.FindAnyObjectByType<TrashBin>();
            foreach (var fill in F<GameObject[]>(smallBin, "fillStates"))
                foreach (var mf in fill.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && mf.sharedMesh.name.Contains("wrapper"))
                    {
                        StringAssert.EndsWith("-empty", mf.sharedMesh.name, fill.name + " still shows candy");
                        wrappers++;
                    }
            Assert.GreaterOrEqual(wrappers, 2, "Both wrapper prefabs checked");

            // 3. Going to bed: victory jingle only with every review posted, the losing one otherwise
            Assert.AreEqual(SfxId.DayEndGood, GameManager.DayEndSound(new DayStats { reviewsCompleted = 5, reviewsRequired = 5 }));
            Assert.AreEqual(SfxId.DayEndBad, GameManager.DayEndSound(new DayStats { reviewsCompleted = 4, reviewsRequired = 5 }), "4/5 is not a win");
            Assert.AreEqual(SfxId.DayEndBad, GameManager.DayEndSound(new DayStats { reviewsCompleted = 0, reviewsRequired = 5 }));
            var lib = F<AudioLibrary>(AudioManager.Instance, "library");
            string Clip(SfxId id) { foreach (var e in lib.entries) if (e.id == id && e.clips.Length > 0 && e.clips[0] != null) return e.clips[0].name; return null; }
            Assert.AreEqual("DayEnd_Victory", Clip(SfxId.DayEndGood));
            Assert.AreEqual("DayEnd_Failure", Clip(SfxId.DayEndBad));
        }

        [UnityTest]
        public IEnumerator Fatigue_PendingTaskBlocksTyping_UntilTaskDone()
        {
            yield return LoadBedroomAndStart();
            var rm = ReviewManager.Instance;
            var dm = DistractionManager.Instance;
            PlayerController.Instance.SitDown(true);
            yield return new WaitForSeconds(1.5f);
            rm.Select(0);
            ComputerManager.Instance.ShowApp(ComputerApp.Editor);
            yield return null;

            yield return Press(Key.A);
            float p0 = rm.Active.progress;
            Assert.Greater(p0, 0f, "Typing works with no pending tasks");

            var a = dm.Trigger(FindDef("Drink Coke"), true);
            Assert.IsNotNull(a);
            Assert.IsTrue(rm.TooFatigued);
            for (int i = 0; i < 10; i++) yield return Press(Key.F);
            Assert.AreEqual(p0, rm.Active.progress, "No progress while a task is pending");
            yield return Shot("04b_editor_fatigued");

            // Doing the task restores typing
            var coke = a.target.GetComponent<Consumable>();
            coke.Interact();
            yield return new WaitForSeconds(3.2f);
            Assert.AreEqual(0, dm.Active.Count);
            Assert.IsFalse(rm.TooFatigued);
            yield return Press(Key.F);
            Assert.Greater(rm.Active.progress, p0, "Typing works again after the task is done");
        }

        [UnityTest]
        public IEnumerator Trash_ThrowIntoBin_FillsBin_EmptyAtBigBin()
        {
            yield return LoadBedroomAndStart();
            var dm = DistractionManager.Instance;
            var inv = InventoryManager.Instance;
            var bin = Object.FindAnyObjectByType<TrashBin>();
            var stats = ScoreManager.Instance.Stats;

            var trashDef = FindDef("Throw Trash");
            var a = dm.Trigger(trashDef, true);
            Assert.IsNotNull(a, "Trash event should start");
            var trash = a.target.GetComponent<TrashItem>();
            Assert.IsNotNull(trash);
            yield return new WaitForSeconds(0.3f);

            var fills = F<GameObject[]>(bin, "fillStates");
            Assert.AreEqual(6, fills.Length, "One fill state per count 0/5..5/5");
            Assert.IsTrue(fills[0].activeSelf && !fills[1].activeSelf, "Empty bin shows the 0/5 state");
            yield return Shot("08a_bin_empty", null, bin.transform);

            Vector3 pickupSpot = trash.transform.position;
            Assert.IsTrue(inv.TryPickUp(trash), "Should pick up trash");
            Assert.IsTrue(inv.HandsFull);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(trash.IsHeld, "Item stays in the hand");
            yield return Shot("08b_holding_trash");

            // Locked to the screen: parented to the hold point, drawn by the hand camera, no lag when turning
            int heldLayer = LayerMask.NameToLayer("HeldItem");
            Assert.GreaterOrEqual(heldLayer, 0, "HeldItem layer exists");
            Assert.AreSame(inv.HoldPoint, trash.transform.parent, "Held item rides on the hold point");
            Assert.AreEqual(heldLayer, trash.gameObject.layer, "Held item is on the hand-camera layer");
            Assert.AreEqual(RigidbodyInterpolation.None, trash.GetComponent<Rigidbody>().interpolation, "No interpolation lag while held");
            var cam = inv.HoldPoint.GetComponentInParent<Camera>();
            Assert.AreEqual(0, cam.cullingMask & (1 << heldLayer), "World camera skips the held layer");
            Assert.IsTrue(cam.GetComponentsInChildren<Camera>().Length > 1, "Hand camera exists");
            Vector3 inView = cam.transform.InverseTransformPoint(trash.transform.position);
            var player = PlayerController.Instance.transform;
            for (int i = 0; i < 10; i++)
            {
                player.Rotate(0f, 9f, 0f);
                yield return null;
                Assert.Less(Vector3.Distance(inView, cam.transform.InverseTransformPoint(trash.transform.position)), 0.001f,
                    "Held item must stay fixed on screen while turning");
            }

            // Q puts it back where it was picked up
            yield return Press(Key.Q);
            Assert.IsFalse(inv.HandsFull, "Q puts the item down");
            Assert.IsFalse(trash.IsHeld);
            Assert.AreNotEqual(heldLayer, trash.gameObject.layer, "Back on its own layer");
            Assert.Less(Vector3.Distance(pickupSpot, trash.transform.position), 0.15f, "Q puts it back where it was picked up");
            Assert.AreEqual(0, stats.trashThrown, "Putting it back does not bin it");
            Assert.AreEqual(1, dm.Active.Count, "The task is still pending");
            Assert.IsTrue(inv.TryPickUp(trash), "Can pick it up again");

            // Look at the trash bin and press E: it goes straight in (same key as emptying the bin into the big bin)
            Teleport(bin.transform.position + new Vector3(1.0f, 0.05f, 0f));
            Aim(CenterOf(bin));
            yield return null;
            Assert.AreSame(bin, InteractionManager.Instance.Current, "Reticle on the trash bin");
            StringAssert.Contains("Throw it in the trash bin", InteractionManager.Instance.CurrentPrompt);
            yield return Press(Key.E);
            Assert.IsTrue(trash == null, "Trash goes straight into the bin (no throw animation)");
            Assert.IsFalse(inv.HandsFull);
            Assert.AreEqual(1, stats.trashThrown, "Trash should be in the bin immediately");
            Assert.AreEqual(1, stats.distractionsCompleted, "Trash event should complete");
            Assert.AreEqual(0, dm.Active.Count);
            Assert.IsTrue(fills[1].activeSelf && !fills[0].activeSelf, "1/5 state shown");
            Assert.AreEqual("1/5", F<TMPro.TMP_Text>(bin, "countLabel").text);

            // Fill the bin to capacity (5); trash that falls in from above also counts
            var prefab = trashDef is SpawnItemDistraction s ? s.itemPrefabs[0] : null;
            for (int i = 0; i < 4; i++)
            {
                var go = ConsumableSpawner.Instance.SpawnAt(prefab, bin.transform.position + Vector3.up * (0.9f + i * 0.35f), Quaternion.identity);
                Assert.IsNotNull(go);
            }
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(5, bin.Count);
            Assert.IsTrue(bin.IsFull);
            Assert.IsTrue(fills[5].activeSelf && !fills[4].activeSelf, "5/5 state shown");
            Assert.IsTrue(ContainsEvent(dm, "Empty Trash Bin"), "Full bin should trigger the empty-bin event");
            yield return Shot("08_bin_full", null, bin.transform);

            // Holding trash at the full bin: E can't put it in, but the big bin takes it
            var extra = ConsumableSpawner.Instance.SpawnAt(prefab, bin.transform.position + new Vector3(0.6f, 0.3f, 0f), Quaternion.identity).GetComponent<TrashItem>();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(inv.TryPickUp(extra));
            Assert.IsFalse(bin.CanInteract(), "A full bin refuses more trash");
            StringAssert.Contains("FULL", bin.GetPrompt());
            bin.Interact();
            Assert.AreSame(extra, inv.Held, "A full bin refuses more trash");
            var bigBin = Object.FindAnyObjectByType<DisposalBin>();
            Teleport(bigBin.transform.position + new Vector3(0f, 0.05f, 1.0f));
            Aim(CenterOf(bigBin));
            yield return null;
            Assert.AreSame(bigBin, InteractionManager.Instance.Current, "Reticle on the big bin");
            StringAssert.Contains("Throw it in the big bin", InteractionManager.Instance.CurrentPrompt);
            yield return Press(Key.E);
            Assert.IsTrue(extra == null);
            Assert.IsFalse(inv.HandsFull);
            Assert.AreEqual(6, stats.trashThrown, "The big bin takes trash too");

            // The full bin uses the same keys: Q puts it back, E at the big bin empties it
            Assert.IsTrue(bin.CanInteract());
            bin.Interact();
            Assert.AreSame(bin, inv.Held);
            yield return Press(Key.Q);
            Assert.IsFalse(inv.HandsFull, "Q puts the bin back");
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(bin.IsHeld);
            Assert.AreEqual(5, bin.Count, "Putting it back does not empty it");
            Assert.IsTrue(bin.CanInteract());
            bin.Interact();
            Assert.AreSame(bin, inv.Held);
            Aim(CenterOf(bigBin));
            yield return null;
            Assert.AreSame(bigBin, InteractionManager.Instance.Current, "Reticle on the big bin");
            StringAssert.Contains("Empty the trash bin", InteractionManager.Instance.CurrentPrompt);
            yield return Press(Key.E);
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(0, bin.Count);
            Assert.AreEqual(1, stats.binsEmptied);
            Assert.AreEqual(2, stats.distractionsCompleted);
            Assert.IsFalse(inv.HandsFull);
            Assert.IsFalse(bin.IsHeld);
        }

        [UnityTest]
        public IEnumerator Consumables_ColaBurgerPizza_AndIgnoredPenalty()
        {
            yield return LoadBedroomAndStart();
            var dm = DistractionManager.Instance;
            var inv = InventoryManager.Instance;
            var stats = ScoreManager.Instance.Stats;

            foreach (var name in new[] { "Drink Coke", "Eat Burger", "Eat Pizza" })
            {
                var a = dm.Trigger(FindDef(name), true);
                Assert.IsNotNull(a, name + " should start");
                var c = a.target.GetComponent<Consumable>();
                yield return new WaitForSeconds(0.4f);
                if (name == "Eat Burger") yield return Shot("09_burger_on_desk", null, c.transform);
                Assert.IsTrue(c.CanInteract());
                c.Interact();
                yield return new WaitForSeconds(3.2f);
                Assert.IsTrue(c == null, name + ": item should be consumed");
            }
            Assert.AreEqual(1, stats.colaConsumed);
            Assert.AreEqual(2, stats.foodConsumed);
            Assert.AreEqual(3, stats.distractionsCompleted);
            Assert.Greater(ReviewManager.Instance.TypingMultiplier, 1f, "Coke should boost typing speed");
            Assert.GreaterOrEqual(Object.FindObjectsByType<TrashItem>(FindObjectsSortMode.None).Length, 3, "Leftovers (can, wrapper, box) should appear as trash");

            // Ignoring a distraction costs points but nothing else
            int before = ScoreManager.Instance.Score;
            var ignored = dm.Trigger(FindDef("Eat Burger"), true);
            ignored.timeRemaining = -1f; // deadline already passed (batch mode frames can be shorter than any small epsilon)
            yield return null;
            yield return null;
            Assert.AreEqual(1, stats.distractionsIgnored);
            Assert.AreEqual(before - 10, ScoreManager.Instance.Score);
            Assert.AreEqual(GamePhase.Playing, GameManager.Instance.Phase, "Missing a distraction must not end the game");
        }

        [UnityTest]
        public IEnumerator Arguments_BlockTyping_UntilWon_NoLabels_LongerThreads()
        {
            yield return LoadBedroomAndStart();
            var rm = ReviewManager.Instance;
            var am = ArgumentManager.Instance;
            var stats = ScoreManager.Instance.Stats;
            var cfg = am.Config;
            DistractionManager.Instance.Stop(); // this test is about arguments: no random chores (fatigue) mid-test
            UnityEngine.Random.InitState(20261123); // reproducible reply options and swings

            // Content: no curse words anywhere in the replies; mild insults are not censored
            foreach (var r in cfg.responses)
                Assert.AreEqual(r.text, Censor.Apply(r.text), "Replies must not contain curse words: " + r.text);
            Assert.AreEqual("you absolute moron, that's a dumb take, idiot", Censor.Apply("you absolute moron, that's a dumb take, idiot"));
            Assert.AreEqual("d***", Censor.Apply("damn"), "Real curse words are still caught");
            Assert.AreEqual("Exam Hell Academy is a classic", Censor.Apply("Exam Hell Academy is a classic"));
            foreach (var sc in cfg.scenarios)
            {
                Assert.AreNotEqual(sc.weakTo, sc.resists, sc.opponentName + " needs a distinct weakness and resistance");
                Assert.Greater(sc.pushLines.Length, 0, sc.opponentName + " needs lines to keep arguing");
                Assert.Greater(sc.rematchLines.Length, 0, sc.opponentName + " needs rematch lines");
            }

            PlayerController.Instance.SitDown(true);
            yield return new WaitForSeconds(1.5f);
            rm.Select(0);
            ComputerManager.Instance.ShowApp(ComputerApp.Editor);
            yield return null;
            yield return Press(Key.A);
            Assert.Greater(rm.Active.progress, 0f, "Typing works before anyone replies");

            // Someone replies: typing is blocked until the argument is WON
            var lore = System.Array.Find(cfg.scenarios, x => x.opponentName == "Professor_Lore");
            Assert.IsNotNull(lore);
            am.StartArgument(lore);
            Assert.IsTrue(am.InArgument);
            Assert.AreEqual(1, stats.argumentsStarted);
            Assert.AreEqual(4, am.Current.options.Count, "4 reply options, no surrender option");
            float p0 = rm.Active.progress;
            yield return Press(Key.S);
            yield return Press(Key.D);
            Assert.AreEqual(p0, rm.Active.progress, "No typing while an argument is unresolved");
            Assert.IsTrue(rm.BlockedByArgument);
            yield return Shot("10a_editor_blocked_by_argument");

            ComputerManager.Instance.ShowApp(ComputerApp.Forum);
            yield return null;
            // Reply buttons carry no style hints, and there is no way to back out
            foreach (var b in Object.FindObjectsByType<ResponseButtonUI>(FindObjectsInactive.Exclude))
            {
                string tag = F<TMPro.TMP_Text>(b, "styleTag").text.ToUpperInvariant();
                StringAssert.DoesNotContain("AGGRESSIVE", tag);
                StringAssert.DoesNotContain("SARCASTIC", tag);
                StringAssert.DoesNotContain("BRAIN", tag);
                StringAssert.DoesNotContain("AGREE", tag);
            }
            var forum = Object.FindAnyObjectByType<ForumApp>();
            Assert.IsFalse(F<Button>(forum, "disengageButton").gameObject.activeSelf, "No disengage button while the argument is live");
            yield return Shot("10_argument");

            // Bad replies (the style Lore shrugs off) lose a round, but the thread comes back for a rematch
            int guard = 0;
            while (stats.argumentsLost == 0 && guard++ < 20)
            {
                yield return WaitForReply(am);
                int pick = PickByEffect(am, worst: true);
                am.Respond(pick);
                yield return null;
            }
            Assert.GreaterOrEqual(stats.argumentsLost, 1, "Backfiring replies should lose a round");
            Assert.IsTrue(am.InArgument, "Losing a round does not end the argument");
            Assert.GreaterOrEqual(am.Current.roundsLost, 1);
            yield return Press(Key.F);
            Assert.AreEqual(p0, rm.Active.progress, "Still blocked after losing a round");
            yield return Shot("11_argument_round_lost");

            // Leaving them on read also loses the round
            yield return WaitForReply(am);
            int lostBefore = stats.argumentsLost;
            am.Current.replyTimer = 0f;
            yield return null;
            Assert.AreEqual(lostBefore + 1, stats.argumentsLost, "Timing out counts as a lost round");
            Assert.IsTrue(am.InArgument);

            // Good replies (Lore's weak spot) win it; it takes several exchanges
            int messagesBefore = am.Current.messages.Count;
            int replies = 0;
            while (am.InArgument && replies < 40)
            {
                yield return WaitForReply(am);
                if (!am.InArgument) break;
                am.Respond(PickByEffect(am, worst: false));
                replies++;
                yield return null;
            }
            Assert.IsFalse(am.InArgument, "A well-played argument should end");
            Assert.AreEqual(ArgumentResult.Won, am.Current.result, "Playing to the opponent's weakness wins");
            Assert.AreEqual(1, stats.argumentsWon);
            Assert.GreaterOrEqual(replies, 3, "Arguments take several exchanges now");
            Assert.GreaterOrEqual(am.Current.messages.Count - messagesBefore, 7, "Threads are longer");
            Debug.Log($"Won against Professor_Lore after {replies} good replies, {am.Current.roundsLost} lost rounds, {am.Current.messages.Count} messages");
            yield return null;
            Assert.IsTrue(F<Button>(forum, "disengageButton").gameObject.activeSelf, "Thread can be closed once it's won");
            yield return Shot("12_argument_won");

            // Won: typing works again
            ComputerManager.Instance.ShowApp(ComputerApp.Editor);
            yield return null;
            float p1 = rm.Active.progress;
            yield return Press(Key.G);
            Assert.Greater(rm.Active.progress, p1, "Typing is unblocked after winning");
        }

        static IEnumerator WaitForReply(ArgumentManager am)
        {
            float wait = 0f;
            while (am.InArgument && (am.Current.opponentTyping || am.Current.options.Count == 0) && wait < 8f)
            {
                wait += Time.deltaTime;
                yield return null;
            }
        }

        /// <summary>Index of the option that hits hardest (or backfires worst) against the current opponent.</summary>
        static int PickByEffect(ArgumentManager am, bool worst)
        {
            var c = am.Current;
            int best = 0;
            float bestValue = worst ? float.MaxValue : float.MinValue;
            // playing well = prefer calm replies near max escalation (only heated replies can get you banned there)
            float heatPenalty = c.level >= am.Config.banLevel - 1 ? 20f : 6f;
            for (int i = 0; i < c.options.Count; i++)
            {
                var o = c.options[i];
                float v = o.power * am.Effectiveness(c.scenario, o.style) - (worst ? 0f : o.escalation * heatPenalty);
                if (worst ? v < bestValue : v > bestValue) { bestValue = v; best = i; }
            }
            return best;
        }

        [UnityTest]
        public IEnumerator LaterDays_Slobbier_AndReputationDrawsForumTraffic()
        {
            // Jump to day 5 with a popular hater (reputation 150 carried over from earlier days)
            for (int d = 0; d < 4; d++) GameSession.CompleteDay(new DayStats { dayIndex = d, reputation = 150 });
            Assert.AreEqual(4, GameSession.CurrentDay);
            yield return LoadBedroomAndStart();
            var gm = GameManager.Instance;
            var dm = DistractionManager.Instance;
            var am = ArgumentManager.Instance;
            var stats = ScoreManager.Instance.Stats;
            dm.Stop(); // only the events this test triggers
            Assert.AreEqual(4, gm.DayIndex);

            // Difficulty ramps up day by day
            var days = gm.Campaign.days;
            for (int d = 1; d < days.Length; d++)
            {
                Assert.GreaterOrEqual(days[d].trashPerEvent, days[d - 1].trashPerEvent, "Trash per alert never drops");
                Assert.GreaterOrEqual(days[d].trashEventWeight, days[d - 1].trashEventWeight, "Trash alerts never get rarer");
                Assert.GreaterOrEqual(days[d].mealMess, days[d - 1].mealMess, "Meals never get cleaner");
                Assert.GreaterOrEqual(days[d].initialClutter, days[d - 1].initialClutter, "The room never starts cleaner");
            }
            Assert.AreEqual(3, gm.Day.trashPerEvent);
            Assert.Greater(gm.Day.mealMess, 0);
            for (int d = 0; d < days.Length; d++)
                Assert.AreEqual(d < 2 ? 1f : 0.75f, days[d].TrashMultiplier, 0.001f, $"Day {d + 1}: 25% less trash from day 3 on");
            float carry = 0f;
            int[] pattern = new int[4];
            for (int k = 0; k < 4; k++) pattern[k] = DistractionManager.ScaleTrash(2, 0.75f, ref carry);
            CollectionAssert.AreEqual(new[] { 1, 2, 1, 2 }, pattern, "2-piece alerts at 75% alternate 1 and 2 (exactly 6 of 8 pieces)");
            float c0 = 0f;
            int expectedPieces = Mathf.Max(1, DistractionManager.ScaleTrash(gm.Day.trashPerEvent, gm.Day.TrashMultiplier, ref c0));
            c0 = 0f;
            int expectedMess = DistractionManager.ScaleTrash(gm.Day.mealMess, gm.Day.TrashMultiplier, ref c0);
            Assert.AreEqual(2, expectedPieces, "Friday's 3-piece alert is 2 pieces after the 25% cut");

            // Reputation draws forum traffic
            Assert.AreEqual(1f, am.ActivityFor(GameSession.DefaultReputation), 0.001f, "Normal pace at the starting reputation");
            Assert.AreEqual(150, ScoreManager.Instance.Reputation, "Reputation carries over");
            Assert.AreEqual(2f, am.ForumActivity, 0.001f, "Reputation 150 doubles forum traffic");
            Assert.Less(am.ActivityFor(GameSession.DefaultReputation - 40), 1f, "Low reputation = quieter forum");
            Assert.LessOrEqual(am.ActivityFor(10000), am.Config.maxForumActivity, "Traffic is capped");

            // A trash alert is several pieces with a longer deadline; all of them must be binned
            var trashDef = FindDef("Throw Trash");
            var a = dm.Trigger(trashDef, true);
            Assert.IsNotNull(a);
            Assert.AreEqual(expectedPieces, a.total);
            Assert.AreEqual(expectedPieces, a.targets.Count);
            Assert.AreEqual((trashDef.deadlineSeconds + (expectedPieces - 1) * ((SpawnItemDistraction)trashDef).extraSecondsPerPiece) * gm.Day.deadlineMultiplier, a.duration, 0.01f);
            Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(trashDef.notificationBody, "[0-9]"), "Alert gives no numbers");
            yield return new WaitForSeconds(0.3f);
            var row = Object.FindAnyObjectByType<TaskEntryUI>();
            Assert.IsNotNull(row);
            Assert.AreEqual(trashDef.taskLabel, F<TMPro.TMP_Text>(row, "label").text, "Task row shows no piece count");
            yield return Shot("22_day5_trash_x3");

            var inv = InventoryManager.Instance;
            var bin = Object.FindAnyObjectByType<TrashBin>();
            Teleport(bin.transform.position + new Vector3(1.0f, 0.05f, 0f));
            Aim(CenterOf(bin));
            yield return null;
            for (int i = 0; i < expectedPieces; i++)
            {
                var piece = a.targets[i].GetComponent<TrashItem>();
                Assert.IsTrue(inv.TryPickUp(piece));
                yield return null;
                Assert.AreSame(bin, InteractionManager.Instance.Current);
                yield return Press(Key.E);
                Assert.IsTrue(piece == null, "Piece goes straight in");
                if (i < expectedPieces - 1)
                {
                    Assert.IsFalse(a.finished, "Task is not done until every piece is binned");
                    Assert.AreEqual(expectedPieces - 1 - i, a.remaining);
                }
            }
            Assert.IsTrue(a.finished, "All pieces binned completes the task");
            Assert.AreEqual(1, stats.distractionsCompleted, "Counts as one completed task");
            Assert.AreEqual(expectedPieces, stats.trashThrown);

            // Meals leave extra mess on slobby days
            int trashBefore = Object.FindObjectsByType<TrashItem>(FindObjectsSortMode.None).Length;
            var meal = dm.Trigger(FindDef("Eat Burger"), true);
            var burger = meal.target.GetComponent<Consumable>();
            yield return new WaitForSeconds(0.4f);
            burger.Interact();
            yield return new WaitForSeconds(3.2f);
            int trashAfter = Object.FindObjectsByType<TrashItem>(FindObjectsSortMode.None).Length;
            Assert.AreEqual(trashBefore + 1 + expectedMess, trashAfter, "Wrapper plus the day's extra mess (25% less)");
            yield return Shot("23_day5_meal_mess");
        }

        [UnityTest]
        public IEnumerator Trash_15SecondDeadline_MomYells()
        {
            yield return LoadBedroomAndStart();
            var dm = DistractionManager.Instance;
            var stats = ScoreManager.Instance.Stats;
            var trashDef = FindDef("Throw Trash");
            Assert.AreEqual(15f, trashDef.deadlineSeconds, "Trash must be binned within 15 seconds");
            Assert.IsTrue(trashDef.momYellsOnFail);
            var lib = F<AudioLibrary>(AudioManager.Instance, "library");
            var yell = lib.Find(SfxId.MomYell);
            Assert.IsNotNull(yell, "Mom yell sound is in the audio library");
            Assert.Greater(yell.clips.Length, 0);
            Assert.IsNotNull(yell.clips[0], "Mom yell clip is assigned");

            int score0 = ScoreManager.Instance.Score;
            float minutes0 = TimeManager.Instance.CurrentMinutes;
            var a = dm.Trigger(trashDef, true);
            Assert.IsNotNull(a);
            Assert.AreEqual(15f, a.timeRemaining, 0.01f);
            a.timeRemaining = -1f;
            yield return null;
            yield return null;
            Assert.AreEqual(1, stats.momYells, "Missing the trash deadline makes Mom yell");
            Assert.AreEqual(1, stats.distractionsIgnored);
            Assert.AreEqual(score0 - 10 + trashDef.momScorePenalty, ScoreManager.Instance.Score, "Ignored penalty plus Mom's penalty");
            Assert.GreaterOrEqual(TimeManager.Instance.CurrentMinutes, minutes0 + trashDef.momLectureMinutes, "The lecture costs in-game time");
            Assert.AreEqual(GamePhase.Playing, GameManager.Instance.Phase);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("09_mom_yells");
        }

        [UnityTest]
        public IEnumerator ForumNotifications_ArgumentChanceIsAbout20Percent()
        {
            yield return LoadBedroomAndStart();
            var am = ArgumentManager.Instance;
            ReviewManager.Instance.Select(0);
            Assert.AreEqual(0.2f, am.Config.argumentChance, 0.0001f);
            int arguments = 0;
            const int n = 400;
            for (int i = 0; i < n; i++)
            {
                am.GenerateNotification();
                if (am.InArgument)
                {
                    arguments++;
                    am.Disengage();
                }
            }
            float rate = arguments / (float)n;
            Debug.Log($"Argument rate over {n} notifications: {rate:P1}");
            Assert.That(rate, Is.InRange(0.12f, 0.28f));
            Assert.Greater(am.Feed.Count, 0, "Harmless notifications go to the feed");
        }

        [UnityTest]
        public IEnumerator Pause_StopsClock_ThenMidnightEndsDay_AndNextDayLoads()
        {
            // Start from the main menu exactly like a player does, so every scene change goes through SceneLoader
            SceneManager.LoadScene(SceneLoader.MainMenuScene);
            yield return null;
            SceneLoader.Load(SceneLoader.GameScene);
            yield return WaitForScene(SceneLoader.GameScene);
            yield return null;
            var introPanel = Object.FindAnyObjectByType<DayIntroPanel>();
            F<Button>(introPanel, "startButton").onClick.Invoke();
            yield return null;
            var gm = GameManager.Instance;
            var tm = TimeManager.Instance;
            Assert.GreaterOrEqual(gm.Campaign.realSecondsPerDay, 300f, "A day must last at least 5 minutes");

            gm.Pause();
            Assert.AreEqual(0f, Time.timeScale);
            float m0 = tm.CurrentMinutes;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(m0, tm.CurrentMinutes, "Clock must not advance while paused");
            yield return Shot("13_pause");
            gm.Resume();
            Assert.AreEqual(GamePhase.Playing, gm.Phase);

            tm.AdvanceMinutes(5000f);
            yield return null;
            Assert.AreEqual(GamePhase.DayOver, gm.Phase);
            Assert.AreEqual(1, GameSession.CurrentDay, "Finished day is recorded");
            Assert.AreEqual(DayOutcome.Failure, GameSession.CompletedDays[0].Outcome, "0 reviews = failure");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("14_results");

            var results = Object.FindAnyObjectByType<DayResultsPanel>();
            F<Button>(results, "primaryButton").onClick.Invoke();
            yield return new WaitForSeconds(2.5f);
            Assert.IsNotNull(GameManager.Instance);
            Assert.AreEqual(1, GameManager.Instance.DayIndex, "Day 2 should load");
            Assert.AreEqual(GamePhase.Intro, GameManager.Instance.Phase);

            // Finish day 2, then the results screen's Main Menu button must work too
            F<Button>(Object.FindAnyObjectByType<DayIntroPanel>(), "startButton").onClick.Invoke();
            yield return null;
            TimeManager.Instance.AdvanceMinutes(5000f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(GamePhase.DayOver, GameManager.Instance.Phase);
            Assert.AreEqual(2, GameSession.CurrentDay);
            F<Button>(Object.FindAnyObjectByType<DayResultsPanel>(), "menuButton").onClick.Invoke();
            yield return WaitForScene(SceneLoader.MainMenuScene);
            Assert.AreEqual(SceneLoader.MainMenuScene, SceneManager.GetActiveScene().name, "Main Menu should load from the results screen");
        }

        static IEnumerator WaitForScene(string name)
        {
            for (float t = 0f; t < 5f && SceneManager.GetActiveScene().name != name; t += Time.unscaledDeltaTime)
                yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name, $"Scene {name} should load");
        }

        [UnityTest]
        public IEnumerator Evening_And_Night_Lighting()
        {
            yield return LoadBedroomAndStart();
            var tm = TimeManager.Instance;
            tm.AdvanceMinutes(8 * 60);   // 4 PM
            yield return new WaitForSeconds(0.2f);
            yield return Shot("15_afternoon");
            tm.AdvanceMinutes(3 * 60);   // 7 PM
            yield return new WaitForSeconds(0.2f);
            yield return Shot("16_evening");
            tm.AdvanceMinutes(4 * 60);   // 11 PM
            yield return new WaitForSeconds(0.2f);
            yield return Shot("17_night");
            PlayerController.Instance.SitDown(false);
            yield return new WaitForSeconds(1f);
            yield return Shot("18_night_seated");
        }

        [UnityTest]
        public IEnumerator MainMenu_LoadsWithSettings_AndSettingsPersist()
        {
            SceneManager.LoadScene(SceneLoader.MainMenuScene);
            yield return new WaitForSeconds(1f);
            var menu = Object.FindAnyObjectByType<MainMenu>();
            Assert.IsNotNull(menu);
            yield return Shot("19_main_menu");
            F<Button>(menu, "settingsButton").onClick.Invoke();
            yield return null;
            var settings = Object.FindAnyObjectByType<SettingsPanel>();
            Assert.IsTrue(settings.IsOpen);
            yield return Shot("20_settings");
            settings.Close();
            F<Button>(menu, "creditsButton").onClick.Invoke();
            yield return null;
            yield return Shot("21_credits");

            float oldMusic = GameSettings.MusicVolume;
            bool oldInvert = GameSettings.InvertY;
            GameSettings.SetMusicVolume(0.23f);
            GameSettings.SetInvertY(!oldInvert);
            GameSettings.Load();
            Assert.AreEqual(0.23f, GameSettings.MusicVolume, 0.001f, "Settings persist via PlayerPrefs");
            Assert.AreEqual(!oldInvert, GameSettings.InvertY);
            GameSettings.SetMusicVolume(oldMusic);
            GameSettings.SetInvertY(oldInvert);
        }

        /// <summary>Clicks a button the way the mouse does (pointer down/up/click through the EventSystem).</summary>
        static IEnumerator ClickUI(Button b, string step)
        {
            Debug.Log("[MenuClicks] " + step);
            Assert.IsNotNull(b, step);
            Assert.IsTrue(b.gameObject.activeInHierarchy && b.interactable, step + ": button not clickable");
            var es = UnityEngine.EventSystems.EventSystem.current;
            Assert.IsNotNull(es, "No EventSystem");
            var data = new UnityEngine.EventSystems.PointerEventData(es) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
            UnityEngine.EventSystems.ExecuteEvents.Execute(b.gameObject, data, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(b.gameObject, data, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(b.gameObject, data, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            yield return new WaitForSecondsRealtime(0.6f);
        }

        [UnityTest]
        public IEnumerator MainMenu_EveryButton_ClickedLikeAPlayer()
        {
            SceneManager.LoadScene(SceneLoader.MainMenuScene);
            yield return new WaitForSecondsRealtime(1.5f);
            var menu = Object.FindAnyObjectByType<MainMenu>();
            Assert.IsNotNull(menu);

            // Settings: every selector both ways, then back
            yield return ClickUI(F<Button>(menu, "settingsButton"), "Settings");
            var settings = Object.FindAnyObjectByType<SettingsPanel>();
            Assert.IsTrue(settings.IsOpen);
            foreach (var sel in new[] { "invertYSelector", "qualitySelector", "fullscreenSelector" })
            {
                var s = F<OptionSelector>(settings, sel);
                yield return ClickUI(F<Button>(s, "nextButton"), "Settings " + sel + " >");
                yield return ClickUI(F<Button>(s, "previousButton"), "Settings " + sel + " <");
            }
            yield return ClickUI(F<Button>(settings, "backButton"), "Settings back");
            Assert.IsFalse(settings.IsOpen);

            // Credits
            yield return ClickUI(F<Button>(menu, "creditsButton"), "Credits");
            yield return ClickUI(F<Button>(menu, "creditsBackButton"), "Credits back");

            // Exit -> No
            yield return ClickUI(F<Button>(menu, "exitButton"), "Exit");
            var confirm = F<ConfirmDialog>(menu, "confirm");
            Assert.IsTrue(confirm.IsOpen);
            yield return ClickUI(F<Button>(confirm, "noButton"), "Exit -> No");
            Assert.IsFalse(confirm.IsOpen);

            // Start Game -> bedroom -> back to the menu
            yield return ClickUI(F<Button>(menu, "startButton"), "Start Game");
            yield return WaitForScene(SceneLoader.GameScene);
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsNotNull(GameManager.Instance, "Bedroom loaded");
            Debug.Log("[MenuClicks] Bedroom loaded, back to the menu");
            GameManager.Instance.GoToMainMenu();
            yield return WaitForScene(SceneLoader.MainMenuScene);
            yield return new WaitForSecondsRealtime(1f);

            // Day 6 button once unlocked
            GameSession.UnlockBonusDay();
            SceneManager.LoadScene(SceneLoader.MainMenuScene);
            yield return new WaitForSecondsRealtime(1.5f);
            menu = Object.FindAnyObjectByType<MainMenu>();
            var day6 = F<Button>(menu, "bonusButton");
            Assert.IsNotNull(day6, "Day 6 button exists once unlocked");
            yield return ClickUI(day6, "Day 6");
            yield return WaitForScene(SceneLoader.GameScene);
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsTrue(GameManager.Instance.IsBonusDay);
            Debug.Log("[MenuClicks] all buttons OK");
        }

        [UnityTest]
        public IEnumerator DifficultyCurve_Exponential_AndDay6Unlocks()
        {
            GameSession.ResetBonusDay();

            // 1. The week gets exponentially harder and day 6 is on its own level
            yield return LoadBedroomAndStart();
            var campaign = GameManager.Instance.Campaign;
            Assert.AreEqual(5, campaign.MainDays, "The week is 5 days");
            Assert.AreEqual(6, campaign.TotalDays, "Plus the bonus day 6");
            Assert.IsTrue(campaign.HasBonusDay);
            var days = campaign.days;
            for (int d = 1; d < campaign.MainDays; d++)
            {
                float prevMid = (days[d - 1].distractionInterval.x + days[d - 1].distractionInterval.y) / 2f;
                float mid = (days[d].distractionInterval.x + days[d].distractionInterval.y) / 2f;
                Assert.GreaterOrEqual(prevMid / mid, 1.25f, $"Day {d + 1}: tasks come a lot more often than day {d}");
                Assert.Greater(days[d].progressMultiplier, days[d - 1].progressMultiplier, "Reviews get longer");
                Assert.GreaterOrEqual(days[d].maxConcurrentTasks, days[d - 1].maxConcurrentTasks, "More tasks can pile up");
                Assert.GreaterOrEqual(days[d].floorSpawnChance, days[d - 1].floorSpawnChance, "More trash on the floor");
                Assert.GreaterOrEqual(days[d].argumentChance, days[d - 1].argumentChance, "The forum gets meaner");
                Assert.LessOrEqual(days[d].replyTimeoutMultiplier, days[d - 1].replyTimeoutMultiplier, "Less time to reply");
                Assert.IsFalse(days[d].bonus);
            }
            float day1Mid = (days[0].distractionInterval.x + days[0].distractionInterval.y) / 2f;
            float day5Mid = (days[4].distractionInterval.x + days[4].distractionInterval.y) / 2f;
            Assert.GreaterOrEqual(day1Mid / day5Mid, 3f, "Day 5 has at least 3x the tasks of day 1");
            var bonus = days[5];
            Assert.IsTrue(bonus.bonus);
            Assert.AreEqual(5, bonus.games.Length, "Day 6 has 5 reviews");
            foreach (var g in bonus.games) Assert.IsNotNull(g);
            Assert.Less((bonus.distractionInterval.x + bonus.distractionInterval.y) / 2f, days[4].distractionInterval.x, "Day 6's average gap is shorter than day 5's shortest");
            Assert.Greater(bonus.maxConcurrentTasks, days[4].maxConcurrentTasks);
            Assert.IsTrue(bonus.allowDuplicateTasks && bonus.momYellsOnAnyIgnored, "Day 6: tasks stack and Mom hates everything");
            Assert.IsFalse(days[4].allowDuplicateTasks || days[4].momYellsOnAnyIgnored);

            // 2. A normal campaign never wanders into day 6
            Assert.AreEqual(0, GameManager.Instance.DayIndex);
            Assert.IsFalse(GameManager.Instance.IsBonusDay);

            // 3. Finishing day 5 unlocks day 6
            Assert.IsFalse(GameSession.BonusDayUnlocked);
            for (int d = 0; d < 4; d++) GameSession.CompleteDay(new DayStats { dayIndex = d, reputation = 150 });
            yield return LoadBedroomAndStart();
            Assert.AreEqual(4, GameManager.Instance.DayIndex);
            GameManager.Instance.EndDay(true);
            yield return null;
            Assert.IsTrue(GameSession.BonusDayUnlocked, "Finishing the week unlocks day 6");
            Assert.AreEqual(5, GameSession.CurrentDay);

            // 4. Day 6: fresh alt account, stacking tasks, Mom yells about a Coke, and the save is untouched
            GameSession.ClearSave();
            GameSession.StartBonusDay(campaign.BonusDayIndex);
            yield return LoadBedroomAndStart();
            var gm = GameManager.Instance;
            Assert.IsTrue(gm.IsBonusDay);
            Assert.AreEqual(5, gm.DayIndex);
            Assert.AreEqual(GameSession.DefaultReputation, ScoreManager.Instance.Reputation, "Day 6 starts on a fresh alt account");
            // The scheduler keeps running (a stopped one doesn't tick deadlines); day 6's first random task is 5 s away.
            var dm = DistractionManager.Instance;
            var coke = FindDef("Drink Coke");
            var first = dm.Trigger(coke, false);
            var second = dm.Trigger(coke, false);
            Assert.IsNotNull(first);
            Assert.IsNotNull(second, "Tasks stack on day 6 (two Cokes at once)");
            // Day 6 drops half the trash on the floor, but food and drinks always land on the desk
            Assert.GreaterOrEqual(gm.Day.floorSpawnChance, 0.5f);
            var spawner = ConsumableSpawner.Instance;
            var deskPoints = F<Transform[]>(spawner, "deskPoints");
            float deskY = deskPoints[0].position.y;
            foreach (var t in first.targets) Assert.Greater(t.transform.position.y, deskY - 0.25f, "Coke spawned on the floor");
            foreach (var t in second.targets) Assert.Greater(t.transform.position.y, deskY - 0.25f, "Coke spawned on the floor");
            for (int k = 0; k < 10; k++)
            {
                foreach (var name in new[] { "Eat Burger", "Eat Pizza", "Drink Coke" })
                {
                    var f = dm.Trigger(FindDef(name), false);
                    Assert.IsNotNull(f, name);
                    foreach (var t in f.targets)
                        Assert.Greater(t.transform.position.y, deskY - 0.25f, $"{name} spawned on the floor");
                    dm.Complete(f);
                    foreach (var t in f.targets) Object.Destroy(t);
                }
                yield return null;
            }
            Assert.AreEqual(coke.deadlineSeconds * gm.Day.deadlineMultiplier, first.duration, 0.01f, "Shorter deadlines");
            var stats = ScoreManager.Instance.Stats;
            first.timeRemaining = -1f;
            yield return null;
            yield return null;
            Assert.AreEqual(1, stats.momYells, "Ignoring even a Coke brings Mom in on day 6");
            gm.EndDay(true);
            yield return null;
            Assert.IsFalse(GameSession.HasSave, "Day 6 never writes the campaign save");
            Assert.AreEqual(GamePhase.DayOver, gm.Phase);
            yield return Shot("24_day6_results");
            GameSession.ResetBonusDay();
        }

        [UnityTest]
        public IEnumerator ForumBan_CostsPoints_AndSaysSo()
        {
            yield return LoadBedroomAndStart();
            var am = ArgumentManager.Instance;
            var score = ScoreManager.Instance;
            DistractionManager.Instance.Stop();
            Assert.Less(score.Scoring.temporaryBan, 0, "A ban must cost points");

            PlayerController.Instance.SitDown(true);
            yield return new WaitForSeconds(1.5f);
            am.StartArgument(am.Config.scenarios[0]);
            int score0 = score.Score, rep0 = score.Reputation;
            typeof(ArgumentManager).GetMethod("Ban", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(am, null);
            yield return null;

            Assert.IsTrue(am.IsBanned);
            Assert.AreEqual(1, score.Stats.bans);
            Assert.AreEqual(score0 + score.Scoring.temporaryBan, score.Score, "Getting banned takes points away");
            Assert.AreEqual(rep0 + ArgumentManager.BanRepPenalty, score.Reputation, "and reputation");
            StringAssert.Contains(ScoreManager.FormatDelta(score.Scoring.temporaryBan) + " points", am.Current.messages[am.Current.messages.Count - 1].text, "The thread says what the ban cost");

            ComputerManager.Instance.ShowApp(ComputerApp.Forum);
            yield return null;
            yield return null;
            var forum = Object.FindAnyObjectByType<ForumApp>();
            StringAssert.Contains(ScoreManager.FormatDelta(score.Scoring.temporaryBan) + " points", F<TMPro.TMP_Text>(forum, "banText").text, "The ban screen shows the penalty");
            yield return Shot("25_ban_penalty");
        }

        // ---------------------------------------------------------------- helpers
        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        /// <summary>Turn the player so the reticle points at a world position.</summary>
        static void Aim(Vector3 target)
        {
            var pc = PlayerController.Instance;
            Vector3 d = target - pc.Camera.transform.position;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(PlayerController).GetField("yaw", flags).SetValue(pc, yaw);
            typeof(PlayerController).GetField("pitch", flags).SetValue(pc, pitch);
            typeof(PlayerController).GetMethod("ApplyLook", flags).Invoke(pc, null);
        }

        static Vector3 CenterOf(Component c)
        {
            foreach (var col in c.GetComponentsInChildren<Collider>())
                if (col.enabled && !col.isTrigger) return col.bounds.center;
            return c.transform.position;
        }

        static void Teleport(Vector3 position)
        {
            var player = PlayerController.Instance;
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = position;
            cc.enabled = true;
        }

        static DistractionEventDefinition FindDef(string eventName)
        {
            var dm = DistractionManager.Instance;
            foreach (var d in F<DistractionEventDefinition[]>(dm, "randomEvents"))
                if (d.eventName == eventName) return d;
            Assert.Fail("No distraction named " + eventName);
            return null;
        }

        static bool ContainsEvent(DistractionManager dm, string eventName)
        {
            foreach (var a in dm.Active) if (a.definition.eventName == eventName) return true;
            return false;
        }

        static T F<T>(object target, string field)
        {
            var type = target.GetType();
            while (type != null)
            {
                var fi = type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (fi != null) return (T)fi.GetValue(target);
                type = type.BaseType;
            }
            throw new Exception("Field not found: " + field);
        }

        /// <summary>Render the camera (with all overlay canvases) to a PNG when CH_SCREENSHOT_DIR is set.</summary>
        static IEnumerator Shot(string name, Camera cam = null, Transform lookAt = null)
        {
            string dir = Environment.GetEnvironmentVariable("CH_SCREENSHOT_DIR");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            if (cam == null) cam = Camera.main;
            if (cam == null) yield break;

            Quaternion oldRot = cam.transform.rotation;
            if (lookAt != null) cam.transform.LookAt(lookAt);

            const int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24);
            var changed = new List<Canvas>();
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 0.2f;
                changed.Add(c);
            }
            cam.targetTexture = rt; // UI lays out at the screenshot size
            yield return null;
            Canvas.ForceUpdateCanvases();
            // A standard render request draws the whole URP camera stack (incl. the hand camera), like the game view
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, request))
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
            else
                cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            foreach (var c in changed) if (c != null) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Object.Destroy(tex);
            rt.Release();
            cam.transform.rotation = oldRot;
        }
    }
}
