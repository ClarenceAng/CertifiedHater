using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CertifiedHater.EditorTools
{
    /// <summary>Creates all ScriptableObject content: games, phrases, arguments, scoring, audio, campaign.</summary>
    public static class ContentBuilder
    {
        public const string SODir = "Assets/ScriptableObjects";

        public static List<AnimeGameData> Games = new List<AnimeGameData>();
        public static ReviewPhraseSet Phrases;
        public static ScoringConfig Scoring;
        public static ArgumentConfig Arguments;
        public static AudioLibrary Audio;
        public static CampaignConfig Campaign;

        [Serializable] class GameJson { public string title, genre, studio, description, accent, motif; public float rating; public int members, required; public string[] roasts; }
        [Serializable] class GamesFile { public GameJson[] games; }

        /// <summary>
        /// Re-applies the arguments, audio table and distraction content to the existing assets
        /// (same files and GUIDs, so the scene keeps its references). Nothing else is regenerated.
        /// </summary>
        [MenuItem("Certified Hater/Rebuild Content (arguments, audio, events)")]
        public static void RebuildContentInPlace()
        {
            AssetDatabase.Refresh();
            BuildArguments();
            BuildAudio();
            var trash = BuildUtil.Load<SpawnItemDistraction>($"{SODir}/Events/Distraction_ThrowTrash.asset");
            var cola = BuildUtil.Load<SpawnItemDistraction>($"{SODir}/Events/Distraction_DrinkCoke.asset");
            var burger = BuildUtil.Load<SpawnItemDistraction>($"{SODir}/Events/Distraction_EatBurger.asset");
            var pizza = BuildUtil.Load<SpawnItemDistraction>($"{SODir}/Events/Distraction_EatPizza.asset");
            BuildDistractions(trash.itemPrefabs, cola.itemPrefabs[0], burger.itemPrefabs[0], pizza.itemPrefabs[0]);
            var campaign = BuildUtil.Load<CampaignConfig>($"{SODir}/Config/CampaignConfig.asset");
            ApplyDayDifficulty(campaign);
            AssetDatabase.SaveAssets();
            Debug.Log("[CertifiedHater] Content rebuilt in place: arguments, audio library, distraction events, day difficulty");
        }

        public static void BuildCore()
        {
            BuildGames();
            BuildPhrases();
            BuildScoring();
            BuildArguments();
            BuildAudio();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- games
        static void BuildGames()
        {
            var json = File.ReadAllText("Assets/Editor/Content/games.json");
            var file = JsonUtility.FromJson<GamesFile>(json);
            Games.Clear();
            for (int i = 0; i < file.games.Length; i++)
            {
                var g = file.games[i];
                var so = BuildUtil.CreateOrReplaceSO<AnimeGameData>($"{SODir}/Games/Game_{i + 1:00}.asset");
                so.title = g.title;
                so.genre = g.genre;
                so.studio = g.studio;
                so.description = g.description;
                so.communityRating = g.rating;
                so.communityMembers = g.members;
                so.requiredProgress = g.required;
                so.accentColor = BuildUtil.Hex(g.accent);
                so.signatureRoasts = g.roasts;
                so.cover = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Textures/Covers/Cover_{i + 1:00}.png");
                EditorUtility.SetDirty(so);
                Games.Add(so);
            }
        }

        // ---------------------------------------------------------------- phrases
        static void BuildPhrases()
        {
            Phrases = BuildUtil.CreateOrReplaceSO<ReviewPhraseSet>($"{SODir}/ReviewPhrases/ReviewPhrases.asset");
            Phrases.charactersPerKeypress = 4;
            Phrases.openers = new[]
            {
                "Where do I even begin with {title}.",
                "I played {title} for 3 minutes and that was 3 minutes too many.",
                "Unpopular opinion, but {title} is a crime against gaming.",
                "As a certified expert (I watched a trailer), here are my thoughts on {title}.",
                "1/10. Would not recommend {title} to my worst enemy.",
            };
            Phrases.phrases = new[]
            {
                "This game is absolute garbage.",
                "The developers clearly have no idea what they are doing.",
                "The combat is painfully mid.",
                "The story is mid, the music is mid, and everything about this game is mid.",
                "I would rather stare at a wall than play this again.",
                "The fanbase is somehow worse than the game.",
                "The graphics are terrible.",
                "The story is somehow worse.",
                "I have never experienced such a catastrophic waste of time.",
                "This deserves a negative score.",
                "{studio} should be legally required to apologize.",
                "The main character has the personality of a cardboard box.",
                "My cat walked across the keyboard and wrote a better plot.",
                "The UI looks like it was designed in a dream I had during a fever.",
                "Ten hours in and the tutorial is still explaining how to walk.",
                "Every character is just a hair colour with a catchphrase.",
                "I uninstalled it twice just to be sure.",
                "The voice acting is just one guy doing every voice.",
            };
            Phrases.heatedPhrases = new[]
            {
                "AND ANOTHER THING.",
                "I am literally shaking right now.",
                "Anyone who likes this game needs to touch grass immediately.",
                "This is the worst game ever created and I have played them all.",
                "Ratio + L + you fell off + skill issue.",
                "I demand a refund for the time I spent reading the title.",
                "Do NOT reply to this review, I will not be reading it.",
            };
            EditorUtility.SetDirty(Phrases);
        }

        // ---------------------------------------------------------------- scoring
        static void BuildScoring()
        {
            Scoring = BuildUtil.CreateOrReplaceSO<ScoringConfig>($"{SODir}/Config/ScoringConfig.asset");
            Scoring.reviewCompleted = 100;
            Scoring.argumentWon = 25;
            Scoring.distractionCompleted = 10;
            Scoring.allReviewsBonus = 100;
            Scoring.distractionIgnored = -10;
            Scoring.argumentLost = -15;
            Scoring.forumWarning = -25;
            Scoring.temporaryBan = -50;
            Scoring.ranks = new[]
            {
                new RankTier { name = "Touch Grass", minScorePerDay = int.MinValue, blurb = "You might have a life. Concerning." },
                new RankTier { name = "Casual Hater", minScorePerDay = 150, blurb = "You hate things, but only on weekends." },
                new RankTier { name = "Certified Troll", minScorePerDay = 300, blurb = "Officially certified. Frame the certificate." },
                new RankTier { name = "Keyboard Warrior", minScorePerDay = 450, blurb = "Your WASD keys have filed a complaint." },
                new RankTier { name = "Professional Ragebaiter", minScorePerDay = 600, blurb = "People get angry just seeing your username." },
                new RankTier { name = "Chronically Online", minScorePerDay = 750, blurb = "The sun is a myth you read about once." },
                new RankTier { name = "Final Boss of the Forum", minScorePerDay = 880, blurb = "Moderators fear you. Studios fear you. Your mom fears you." },
            };
            EditorUtility.SetDirty(Scoring);
        }

        // ---------------------------------------------------------------- arguments
        class Lines
        {
            public string opening, rage, victory;
            public string[] insults, cope, smug, push, followUp, rematch;
        }

        static ArgumentScenario Scenario(string file, string name, string color, ResponseStyle weakTo, ResponseStyle resists, Lines l)
        {
            var s = BuildUtil.CreateOrReplaceSO<ArgumentScenario>($"{SODir}/Arguments/{file}.asset");
            s.opponentName = name;
            s.avatarColor = BuildUtil.Hex(color);
            s.weakTo = weakTo;
            s.resists = resists;
            s.openingLine = l.opening;
            s.insultLines = l.insults;
            s.copeLines = l.cope;
            s.smugLines = l.smug;
            s.pushLines = l.push;
            s.followUpLines = l.followUp;
            s.rematchLines = l.rematch;
            s.rageQuitLine = l.rage;
            s.victoryLine = l.victory;
            EditorUtility.SetDirty(s);
            return s;
        }

        static ArgumentResponse R(string text, ResponseStyle style, int power, int esc, int rep, int minutes, float ban)
            => new ArgumentResponse { text = text, style = style, power = power, escalation = esc, reputationDelta = rep, timeCostMinutes = minutes, banRisk = ban };

        // Matchups are hidden from the player (replies are unlabelled). Each style is the weak spot of two
        // opponents and backfires against two others; their lines hint at it if you read them.
        static void BuildArguments()
        {
            const ResponseStyle Agg = ResponseStyle.Aggressive, Sar = ResponseStyle.Sarcastic, Int = ResponseStyle.Intellectual;
            var scenarios = new[]
            {
                Scenario("Argument_WaifuDefender", "WaifuDefender99", "#7AB8FF", Int, Agg, new Lines
                {
                    opening = "You gave {game} a 2/10? Have you even played the game?",
                    insults = new[] { "Your brain is clearly running on 2 GB of RAM.", "Imagine having opinions this dumb and posting them publicly.", "I checked your profile. You review everything 1/10. Seek help.", "Yell at me all you want, it just proves you've got nothing.", "Your review reads like it was written by a toaster.", "Even your caps lock key is embarrassed for you.", "Call me names all day, she's still best girl." },
                    cope = new[] { "ok but... the soundtrack is good though?? right??", "those are just numbers, you can't measure FEELINGS.", "i'm not mad, i'm just typing fast.", "stop bringing facts into a waifu discussion.", "ok the frame rate is bad but she BLINKS so cute", "you can't just use a spreadsheet on my feelings", "fine, the patch notes are bad. the vibes aren't." },
                    smug = new[] { "lmao everyone in this thread agrees with me.", "keep coping, the replies are on my side.", "imagine being this wrong about {game}.", "all you've got is insults. that's how I know I'm winning.", "the louder you get the more you lose lol", "my body pillow and i are laughing at you right now", "angry typing detected. i win." },
                    push = new[] { "She has a tragic backstory. TRAGIC. Did you even finish chapter 3?", "Name ONE thing wrong with it. Go on. I'll wait.", "You clearly skipped the dating side quests.", "The art alone is a 9/10, everyone knows that.", "Real fans can feel it. You just don't get it.", "Her voice actress is in 40 other games. That's called PEDIGREE.", "The opening song alone has 30 million views.", "Did you even unlock the true ending? You need all 12 affection hearts.", "You can't review a romance game if you've never been in love. Oh wait." },
                    followUp = new[] { "also your avatar is ugly", "and another thing: she's BEST GIRL.", "not that i care what you think lol", "ok i'm done. (i'm not done.)", "she would never say that about you btw. she'd be nicer.", "also i reported your avatar", "brb, rewatching her best scenes" },
                    rematch = new[] { "Still here? Good. Round two.", "You're not getting the last word on this one.", "I've had three energy drinks. Let's go again.", "Changed my profile pic to her. Now I'm stronger.", "She believes in me. Round two." },
                    rage = "whatever. this site is dead anyway. *logs off*",
                    victory = "ratio. imagine losing an argument about {game}.",
                }),
                Scenario("Argument_GachaWhale", "GachaWhale_Sama", "#C38BFF", Sar, Int, new Lines
                {
                    opening = "I have spent $4,000 on {game}. Are you calling me stupid?",
                    insults = new[] { "Your opinion is free, which is exactly what it's worth.", "Your account is level 3. Mine is level 900. Sit down.", "Broke people should not be allowed to review games.", "I don't read walls of text. Too busy pulling.", "You probably skip the summon animation. Coward.", "Your entire account is worth less than my monthly pass.", "Write all the essays you want, I'm not scrolling." },
                    cope = new[] { "my wallet hurts and now my feelings do too.", "it's an investment. in... joy.", "i'm going to pull 200 more times out of spite.", "stop making fun of my spending, it's a HOBBY.", "you're laughing but my bank is also laughing. at me.", "stop quote-posting my spending.", "ok the jokes are funny but my waifu is still mine" },
                    smug = new[] { "the forum mods are literally my friends lol.", "didn't read, too busy pulling SSRs.", "you're just jealous of my limited banner skins.", "tl;dr. try being rich instead of smart.", "your argument has a 0.6% drop rate", "i don't read, i pull.", "the mods gave me a gold badge for spending. what did you get?" },
                    push = new[] { "The new banner has a 0.6% rate and I got her in 300 pulls. Skill.", "Free players are the content. Never forget that.", "You can't hate a game you can't afford.", "My waifu has 14 outfits. How many does yours have?", "I'm not addicted. I can stop any time. After this banner.", "I have every limited character since launch. Every. Single. One.", "Whales keep the servers on. You're welcome.", "The pity system is generous if you have money.", "I named my credit card after my main." },
                    followUp = new[] { "brb pulling", "lol imagine typing that much", "*spends $200 out of spite*", "also this is my 3rd account", "brb, 10-pull", "lost the 50/50 again, unrelated", "my card got declined but i'm still right" },
                    rematch = new[] { "I bought another 10-pull. I'm fully charged. Again.", "Spent $50 on gems just to keep arguing with you.", "New banner, new me. Round two.", "Topped up. Let's go.", "Pity reset. So did my patience. Round two." },
                    rage = "fine. FINE. i'm going to go roll the gacha until i feel better.",
                    victory = "and that's why my $4000 opinion beats your $0 one.",
                }),
                Scenario("Argument_LoreMaster", "Professor_Lore", "#6BE0B0", Sar, Int, new Lines
                {
                    opening = "Actually, if you had read the 600-page lore bible you'd understand why {game} is a masterpiece.",
                    insults = new[] { "Your review shows a fundamental misunderstanding of the narrative framework, you absolute dunce.", "I wrote a 40-paragraph rebuttal. Skim it, if you can read.", "Clearly you skipped all 94 cutscenes. Typical.", "I have a footnote for every word you write. Try me.", "Your reading comprehension is a tutorial level, and you failed it.", "I've seen more depth in a puddle than in your review.", "I'd debate you, but you haven't done the required reading." },
                    cope = new[] { "i... i need to consult the wiki.", "that is not a serious argument. it's just... rude.", "my thesis is in shambles.", "mockery is not a counterargument! ...is it?", "please stop laughing at my footnotes.", "the memes are... technically not a rebuttal... but they hurt.", "the wiki can't help me with jokes." },
                    smug = new[] { "As I stated in paragraphs 12 through 31, you are wrong.", "The community wiki literally disagrees with you.", "Citation needed. Oh wait, I have all the citations.", "You brought facts to a lore fight. Adorable.", "Facts? I have more facts. Bigger facts.", "Your evidence has been noted and footnoted into irrelevance.", "I have a spreadsheet of the timeline. Do you?" },
                    push = new[] { "The timeline clearly places the betrayal arc BEFORE the tutorial. Read the codex.", "Have you considered the symbolism of the third moon?", "Every 'plot hole' you listed is explained in a collectible letter.", "The director said in a 2019 interview that it's a metaphor.", "I've prepared a 12-slide presentation. Slide 1:", "The hero's sword is named after a minor deity mentioned once in a loading screen. Think about it.", "Chapter 9's ending only makes sense if you read the in-game cookbook.", "The villain is sympathetic once you read the 200-page prequel novel.", "The fishing minigame foreshadows the final betrayal. It's all connected." },
                    followUp = new[] { "(see appendix B)", "Correction to my previous post: you're even MORE wrong.", "I've updated the wiki to reflect this conversation.", "Footnote 47 also applies here.", "(sources attached)", "Also, you misspelled the protagonist's seventh name.", "Edit: added a diagram." },
                    rematch = new[] { "I've drafted a second rebuttal. It has chapters.", "Peer review is not over. Round two.", "The discussion continues. I've cleared my schedule.", "I've consulted the expanded universe. Round two.", "I have new citations. You should be nervous." },
                    rage = "I am logging off to write a 9,000 word essay about this interaction.",
                    victory = "Q.E.D. Your review has been academically demolished.",
                }),
                Scenario("Argument_TryHard", "xX_Sasuke_Fan_Xx", "#FF7A7A", Agg, Sar, new Lines
                {
                    opening = "bro gave {game} a bad score because he's bad at it LMAO",
                    insults = new[] { "skill issue + you're hardstuck bronze.", "my little brother plays better than you and he's 6.", "you probably play on easy mode with the subtitles on.", "jokes don't work on me. say something real.", "your reaction time is measured in business days.", "you play with a steering wheel, don't you.", "funny guy huh? funny guys don't climb the ladder." },
                    cope = new[] { "ok whatever i was lagging.", "my controller was unplugged that whole time.", "you got lucky this time.", "chill bro... no need to go that hard...", "ok that one hurt a bit", "my mic was muted, that doesn't count", "bro chill i just woke up" },
                    smug = new[] { "get good kid.", "the leaderboard doesn't lie and you're not on it.", "rent free. i live rent free in your head.", "lol you think you're funny? cringe.", "haha sarcasm, the language of the hardstuck", "jokes won't fix your K/D.", "ratio + you're not even funny" },
                    push = new[] { "1v1 me in {game} right now. Ranked.", "I have 4,000 hours. What do you have? Opinions?", "Frame data says you're wrong.", "You only hate it because you can't parry.", "Post your rank. Oh wait, you're scared.", "You don't even know what a frame trap is.", "The game isn't hard, you're slow.", "Watch my clip. 47 hits, no damage.", "Pros grind this at 3am. Where were you at 3am? Asleep. Weak." },
                    followUp = new[] { "lmaooo", "ez", "also my K/D is 3.2 btw", "cry about it", "skill diff", "ff at 15", "dm me ur rank" },
                    rematch = new[] { "Rematch. Best of three.", "Warmed up now. Round two, noob.", "That was practice. Now it's ranked.", "New patch dropped. Round two.", "Changed my sensitivity. Now you're done." },
                    rage = "i'm not mad. i'm just going to go practice for 12 hours. unrelated.",
                    victory = "gg ez. uninstall.",
                }),
                Scenario("Argument_Wholesome", "SunshineSenpai", "#FFD86B", Int, Agg, new Lines
                {
                    opening = "Hey! Everyone is entitled to their opinion, but {game} made me cry happy tears. Why so harsh? :)",
                    insults = new[] { "I'm trying to be nice but you're making it really hard, you troll.", "Not everything has to be negative, you grumpy goblin!", "I'm praying for your terrible taste <3", "Being mean just makes everyone like me more! :)", "You're a big meanie and I mean that with love <3", "Your review needs a hug. And so do you, you grump.", "Shouting won't work on me, I'm made of sunshine! :)" },
                    cope = new[] { "oh no... the positivity is fading... :(", "i don't really do numbers and stuff... i go with my heart?", "you're mean but... you might have a point?", "that's a lot of facts for a game about friendship :(", "numbers are scary... please stop showing me numbers :(", "ok the benchmarks look bad but the CATS though", "i asked my friends and they say you might be right... :(" },
                    smug = new[] { "Aww, the whole thread thinks you're being a meanie!", "Positivity always wins! :)", "Everyone is upvoting me, isn't that nice?", "Yelling at a nice person? Look at the replies, sweetie <3", "Wow, so much anger! Have you tried a deep breath? :)", "Everyone's sending me hearts and you angry faces! <3", "Yelling just makes me sparkle harder! *sparkle sparkle*" },
                    push = new[] { "The friendship arc was SO beautiful though!!", "I think the developers worked really hard and that's what matters :)", "Maybe you just need a nap and a snack?", "I made fan art! Want to see? It'll change your mind!", "Everyone deserves a second chance. Even you! And {game}!", "Every game has something special if you look with your heart!", "The tiny cat in level 2 alone deserves a 10/10!", "I played it with my grandma and she smiled!", "The developers put a heart-shaped cloud in the sky. On PURPOSE." },
                    followUp = new[] { ":)", "sending you a virtual hug!! <3", "(not in a weird way)", "*sparkles*", "drink some water okay?", "you're still my friend!", "<3 <3 <3" },
                    rematch = new[] { "I'm not giving up on you! :) Let's talk again!", "Round two! (of friendship!)", "I made tea and I'm back! :)", "I baked cookies and came back! Round two! :)", "Friendship never gives up! :)" },
                    rage = "I'm going to take a break from the internet. Have a nice day anyway! :(",
                    victory = "See? Kindness wins! Maybe go outside today :)",
                }),
                Scenario("Argument_Moderator", "Mod_Kenji", "#FF9F5C", Agg, Sar, new Lines
                {
                    opening = "As a long-time member (not acting as moderator right now) I find your review of {game} deeply unfunny.",
                    insults = new[] { "Careful. I have the ban button and very little patience, you clown.", "Your post history is a warning label.", "I am this close to locking your account, you troll.", "Sarcasm has been noted in your file.", "Your account is held together with warnings.", "I've banned better posters for less, you joker.", "Your sarcasm is going in the permanent record." },
                    cope = new[] { "i... am going to step away from the keyboard.", "this is not how my shift was supposed to go.", "ok. ok. no need to get loud. i'm just a volunteer.", "please stop calling me a power-tripping hall monitor.", "i'm going to need a supervisor. i AM the supervisor.", "no need for that tone. i'm a person too. a tired one.", "my coffee went cold during this thread" },
                    smug = new[] { "Everyone here knows I'm right, I literally run this place.", "Reported. Just kidding. Unless...?", "Keep typing. Please. Give me a reason.", "Cute joke. I've seen funnier error messages.", "Funny. Logged.", "Wit detected. Wit ignored.", "That joke violates Rule 3: be funny." },
                    push = new[] { "Rule 14: reviews must be constructive. Yours is a crime scene.", "I'm not mad, I'm documenting.", "I've been moderating since 2008. I've seen better trolls than you.", "Your review has 40 reports. 39 of them are mine.", "Do you want to keep your posting rights? Think carefully.", "Rule 7: no hating on games with an active community event.", "I've moderated wars bigger than you.", "Your review was flagged by the automod. I programmed the automod.", "I have 12,000 posts. You have a bad attitude." },
                    followUp = new[] { "(this message has been logged)", "Also, please use the correct subforum.", "That's a warning. Unofficially.", "*adjusts mod badge*", "(edited by moderator)", "This thread is being watched.", "Pinned. For evidence." },
                    rematch = new[] { "Thread reopened. By me. For this.", "I unlocked the thread just to continue this.", "Shift's not over. Round two.", "Moderation queue is empty. I'm all yours.", "Coffee refilled. Round two." },
                    rage = "I need a vacation from this forum. Thread locked by me, for me.",
                    victory = "Thread locked. You're welcome.",
                }),
            };

            Arguments = BuildUtil.CreateOrReplaceSO<ArgumentConfig>($"{SODir}/Arguments/ArgumentConfig.asset");
            Arguments.argumentChance = 0.2f;
            Arguments.scenarios = scenarios;
            //                text                                                                        style power esc rep min  ban
            Arguments.responses = new[]
            {
                R("Your taste is a war crime.",                                                           Agg, 32, 1,  1, 6, 0.08f),
                R("Imagine being this wrong in public, you absolute moron.",                              Agg, 38, 2, -2, 5, 0.15f),
                R("That's the dumbest take I've read today, and I read my own reviews.",                  Agg, 34, 1,  0, 5, 0.10f),
                R("Log off. Nobody asked, nobody cares, nobody is reading.",                              Agg, 30, 1, -1, 4, 0.10f),
                R("You type like an idiot with a grudge against punctuation.",                            Agg, 36, 2, -2, 5, 0.15f),
                R("Delete your account. Then delete the backup.",                                         Agg, 35, 2, -2, 4, 0.18f),
                R("Say that again and I'm quoting it in every review I ever write.",                      Agg, 28, 1,  1, 6, 0.08f),
                R("Ratio. Cope. Seethe. Uninstall. In that order.",                                       Agg, 26, 1,  0, 3, 0.10f),

                R("Touch grass.",                                                                         Sar, 24, 1,  1, 3, 0.04f),
                R("Your profile picture explains everything.",                                            Sar, 30, 1,  1, 5, 0.06f),
                R("I'm not reading all that. Happy for you though. Or sorry that happened.",              Sar, 28, 0,  2, 4, 0.02f),
                R("Imagine defending a game this hard. Does it pay you rent?",                            Sar, 27, 1,  1, 5, 0.05f),
                R("Least deranged fan of this game.",                                                     Sar, 25, 1,  1, 3, 0.05f),
                R("Wow. Bold of you to have opinions with that username.",                                Sar, 26, 0,  1, 4, 0.03f),
                R("Did the gacha pull your last brain cell too?",                                         Sar, 30, 1,  0, 4, 0.06f),
                R("Sure, buddy. Tell it to the 2/10 I just gave it.",                                     Sar, 24, 0,  1, 3, 0.03f),
                R("cope",                                                                                 Sar, 14, 0,  0, 2, 0.02f),

                R("Source? Oh wait, you don't have one. Shocking.",                                       Int, 30, 0,  2, 8, 0.02f),
                R("I would explain my opinion, but you'd need a tutorial for it.",                        Int, 32, 0,  2, 9, 0.03f),
                R("I've played it more than you. Unfortunately.",                                         Int, 24, 0,  1, 7, 0.00f),
                R("Let me guess: your favourite character is the one with the sad backstory.",           Int, 31, 0,  2, 8, 0.02f),
                R("The frame rate dips below 20 in the first town. That's not an opinion, that's a stopwatch.", Int, 34, 0, 2, 10, 0.00f),
                R("Patch 1.0.3's notes literally admit the combat was broken. Read them.",                Int, 33, 0,  2, 10, 0.00f),
                R("Counterpoint: the main story is 4 hours and the battle pass is 400.",                  Int, 30, 0,  2, 8, 0.02f),
                R("I cited three sources in my review. You cited your feelings.",                         Int, 29, 0,  2, 9, 0.02f),
                R("Your opinion has the structural integrity of a wet napkin.",                           Agg, 30, 1,  0, 4, 0.08f),
                R("I've seen smarter takes in a loading screen tip.",                                     Agg, 31, 1,  0, 4, 0.10f),
                R("Keep typing, clown. Every post makes my review look better.",                          Agg, 33, 1, -1, 5, 0.12f),
                R("You're not a fan, you're a hostage.",                                                  Agg, 29, 1,  1, 4, 0.08f),
                R("Read my review again. Slowly. Move your lips if it helps.",                            Agg, 36, 2, -2, 5, 0.15f),
                R("Your keyboard deserves a better owner.",                                               Agg, 28, 1,  0, 4, 0.08f),
                R("Big words from someone whose best review is the word 'mid'.",                          Agg, 30, 1,  0, 4, 0.10f),
                R("I'd call you a clown, but clowns get paid.",                                           Agg, 37, 2, -2, 5, 0.16f),

                R("Oh no. Anyway.",                                                                       Sar, 18, 0,  1, 2, 0.02f),
                R("Thank you for your feedback. It has been filed under 'lol'.",                          Sar, 27, 1,  1, 4, 0.04f),
                R("Bold strategy, defending {game} with zero arguments. Let's see if it pays off.",       Sar, 28, 1,  1, 4, 0.05f),
                R("I'm sure the developers will send you a thank-you card.",                              Sar, 26, 0,  1, 4, 0.03f),
                R("Wow, a whole paragraph. Did your mom help?",                                           Sar, 29, 1,  0, 4, 0.06f),
                R("Can't wait for your 10/10 review of a microwave.",                                     Sar, 25, 0,  1, 3, 0.03f),
                R("This is the most passion anyone has ever shown for {game}. Including its developers.", Sar, 30, 1,  1, 5, 0.05f),
                R("Sorry, I can't hear you over the sound of the refund button.",                         Sar, 27, 1,  1, 4, 0.05f),

                R("The final boss is the tutorial boss with a palette swap. I compared them frame by frame.", Int, 32, 0, 2, 9, 0.01f),
                R("The average user score dropped 30 points after launch. That's not me, that's everyone.", Int, 31, 0, 2, 9, 0.02f),
                R("Explain the 40-minute unskippable cutscene. I'll wait. I have time, I sat through it.",   Int, 30, 0, 2, 9, 0.00f),
                R("You're arguing with my score, not my points. Address the points.",                     Int, 28, 0,  2, 8, 0.00f),
                R("In chapter 5 the subtitles call the main villain 'Villain_Name_02'. That shipped.",     Int, 33, 0,  2, 10, 0.00f),
                R("Your whole argument is 'it's good because I like it'. That's a feeling, not a review.", Int, 29, 0,  2, 8, 0.01f),
                R("I timed it: 62% of the playtime is menus.",                                            Int, 31, 0,  2, 9, 0.00f),
                R("Pick one flaw I listed and prove it wrong. Just one.",                                 Int, 30, 0,  2, 8, 0.02f),
                R("The 'open world' has two towns and a loading screen between them.",                    Int, 29, 0,  2, 8, 0.00f),
            };
            Arguments.optionsPerRound = 4;
            Arguments.winThreshold = 150;
            Arguments.loseThreshold = -100;
            Arguments.randomSwing = 10;
            Arguments.weakMultiplier = 1.7f;
            Arguments.resistMultiplier = -0.6f;
            Arguments.opponentPressure = new Vector2Int(10, 20);
            Arguments.doublePostChance = 0.35f;
            Arguments.crowdReactionChance = 0.6f;
            Arguments.maxEscalation = 5;
            Arguments.crowdJoinLevel = 3;
            Arguments.warningLevel = 4;
            Arguments.banLevel = 5;
            Arguments.baseBanChance = 0.1f;
            Arguments.banDurationSeconds = 60f;
            Arguments.replyTimeoutSeconds = 45f;
            ApplyArgumentTraffic();
            Arguments.harmlessNotifications = new[]
            {
                "{user} liked your review of {game}.",
                "{user} replied to your review: \"based\"",
                "{user} replied: \"finally someone said it\"",
                "{user} started following you. Weird.",
                "{user} reported your review for being too accurate.",
                "{user} replied: \"this review is a hate crime against {game} and I love it\"",
                "{user} sent you a friend request. Declined automatically.",
                "{user} replied: \"who hurt you\"",
                "{user} awarded your review the 'Spicy Take' badge.",
                "Your review of {game} is trending in the Hot Takes section.",
                "{user} replied: \"bro wrote a whole essay lmao\"",
                "{user} quoted your review in their signature.",
                "{user} replied: \"this is the most accurate thing ever written about {game}\"",
                "{user} replied: \"the devs are in shambles\"",
                "{user} upvoted your review. Then downvoted it. Then upvoted it again.",
                "{user} translated your review into 4 languages.",
                "{user} replied: \"I came here to defend {game} but... yeah\"",
                "Your review of {game} got the 'Most Hated' badge. Congratulations?",
                "{user} replied: \"saving this for when my friends ask if they should buy {game}\"",
                "{user} replied: \"your reviews are my comfort content\"",
            };
            Arguments.randomUsernames = new[]
            {
                "NarutoRunner420", "Senpai_Noticer", "AnimeEnjoyer2009", "MoeMoeKyun", "SaltySSR", "DubOnlyDave",
                "SubOnlySally", "OtakuOverlord", "FillerHater", "LightNovelLarry", "IsekaiTruck", "WeebWarlock",
                "CatgirlConnoisseur", "MechaMaster", "BakaBlade", "HotTakeHiro", "GachaGoblin", "ReplyGuy77",
            };
            Arguments.crowdLinesForPlayer = new[]
            {
                "LMAOOO he's cooking you", "this thread is a crime scene and you're the victim", "the hater is right for once",
                "screenshotting this for the group chat", "bro got absolutely bodied", "W hater, L defender",
                "I came for the review, I stayed for the beatdown",
                "hater arc is peak fiction",
                "this is better than the game itself",
                "somebody pin this",
            };
            Arguments.crowdLinesForOpponent = new[]
            {
                "the reviewer is getting cooked lol", "least unhinged review on this site", "hater fell off",
                "imagine posting this and getting destroyed", "this is the funniest thread i've seen all week", "L review, W reply",
                "reviewer is speedrunning an L",
                "ok the defender is kinda cooking",
                "unpopular opinion: the reviewer is losing",
                "reading this thread on the bus and wheezing",
            };
            Arguments.reactionsLanded = new[]
            {
                "OOOOF that one landed", "he's not recovering from that", "W reply", "screenshotted.",
                "they're typing really slowly now lol", "critical hit", "the silence is LOUD",
                "he's typing... and deleting... and typing...",
                "that's going in the hall of fame",
                "brutal",
                "no way they recover from this",
                "this thread just got good",
                "someone call an ambulance (for them)",
            };
            Arguments.reactionsBackfired = new[]
            {
                "that did not land lol", "bro thought he cooked", "yikes. that made it worse",
                "the crowd is NOT with you on that one", "L reply", "that just made them stronger", "who taught you to argue",
                "bro really thought that was a banger",
                "the cringe is visible from space",
                "they're laughing at you now",
                "you just handed them the win",
                "nah that was rough",
                "secondhand embarrassment unlocked",
            };
            // Safety net for real curse words only. Mild insults (moron, dumb, idiot, clown...) are shown as written.
            Arguments.profanity = new[] { "damn", "crap", "bastard", "shit", "piss", "bitch", "fuck", "dick", "ass", "arse" };
            EditorUtility.SetDirty(Arguments);
        }

        // ---------------------------------------------------------------- audio
        static AudioClip[] Clips(params string[] paths)
        {
            var list = new List<AudioClip>();
            foreach (var p in paths)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (c != null) list.Add(c);
                else Debug.LogWarning("Missing audio clip " + p);
            }
            return list.ToArray();
        }

        static AudioClip[] Folder(string folder, string contains = "")
        {
            var list = new List<AudioClip>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (contains.Length == 0 || Path.GetFileName(p).Contains(contains)) list.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(p));
            }
            return list.ToArray();
        }

        static AudioLibrary.Entry E(SfxId id, AudioClip[] clips, float vol = 1f, float pMin = 0.95f, float pMax = 1.05f)
            => new AudioLibrary.Entry { id = id, clips = clips, volume = vol, pitchRange = new Vector2(pMin, pMax) };

        static void BuildAudio()
        {
            const string ui = "Assets/Audio/SFX/UI/";
            const string imp = "Assets/Audio/SFX/Impacts/";
            Audio = BuildUtil.CreateOrReplaceSO<AudioLibrary>($"{SODir}/Config/AudioLibrary.asset");
            Audio.entries = new[]
            {
                E(SfxId.UIClick, Clips(ui + "click_001.ogg", ui + "click_002.ogg", ui + "click_003.ogg"), 0.7f),
                E(SfxId.UIBack, Clips(ui + "close_001.ogg", ui + "minimize_002.ogg"), 0.7f),
                E(SfxId.Notification, Clips(ui + "pluck_001.ogg", ui + "select_002.ogg"), 0.6f),
                E(SfxId.ArgumentNotification, Clips(ui + "glitch_002.ogg", ui + "error_006.ogg"), 0.9f, 1f, 1f),
                E(SfxId.Keypress, Folder("Assets/Audio/SFX/Typing"), 0.55f, 0.92f, 1.1f),
                E(SfxId.Footstep, Folder("Assets/Audio/SFX/Footsteps"), 0.45f, 0.9f, 1.1f),
                E(SfxId.TrashPickup, Clips(imp + "cloth1.ogg", imp + "cloth2.ogg", imp + "handleSmallLeather.ogg"), 0.7f),
                E(SfxId.TrashInBin, Folder("Assets/Audio/SFX/Impacts", "impactTin_medium"), 0.8f),
                E(SfxId.ItemImpact, Clips(imp + "impactSoft_medium_000.ogg", imp + "impactSoft_medium_001.ogg", imp + "impactGeneric_light_000.ogg", imp + "impactGeneric_light_001.ogg"), 0.6f),
                E(SfxId.Throw, Clips(imp + "cloth1.ogg", imp + "cloth2.ogg"), 0.5f, 1.2f, 1.4f),
                E(SfxId.BinMove, Clips(imp + "metalPot1.ogg", imp + "impactPlate_light_000.ogg"), 0.6f),
                E(SfxId.BinDump, Clips(imp + "impactMetal_heavy_000.ogg", imp + "impactSoft_heavy_000.ogg"), 0.9f),
                E(SfxId.Drink, Clips("Assets/Audio/SFX/Consume/slurp.mp3"), 0.9f, 0.9f, 1.15f),
                E(SfxId.Eat, Folder("Assets/Audio/SFX/Consume", "crunch"), 0.9f),
                E(SfxId.ChairSit, Clips(imp + "creak1.ogg"), 0.8f),
                E(SfxId.ChairStand, Clips(imp + "creak2.ogg"), 0.8f),
                E(SfxId.ComputerOpen, Clips(ui + "maximize_002.ogg", ui + "open_001.ogg"), 0.7f, 1f, 1f),
                E(SfxId.ComputerClose, Clips(ui + "minimize_002.ogg"), 0.7f, 1f, 1f),
                E(SfxId.ReviewReady, Clips(ui + "confirmation_001.ogg"), 0.8f, 1f, 1f),
                E(SfxId.ReviewSubmit, Clips("Assets/Audio/Music/Jingle_Submit.ogg"), 0.7f, 1f, 1f),
                E(SfxId.ForumSend, Clips(ui + "switch_002.ogg", ui + "tick_001.ogg"), 0.7f),
                E(SfxId.ForumReceive, Clips(ui + "question_001.ogg", ui + "pluck_001.ogg"), 0.8f),
                E(SfxId.Warning, Clips(ui + "error_004.ogg"), 0.9f, 1f, 1f),
                E(SfxId.Ban, Clips(imp + "impactBell_heavy_000.ogg", imp + "impactMetal_heavy_000.ogg"), 1f, 0.8f, 0.85f),
                E(SfxId.ArgumentWin, Clips(ui + "confirmation_002.ogg"), 0.9f, 1f, 1f),
                E(SfxId.ArgumentLose, Clips(ui + "error_006.ogg"), 0.9f, 0.8f, 0.8f),
                E(SfxId.Success, Clips(ui + "confirmation_001.ogg", ui + "select_001.ogg"), 0.6f),
                E(SfxId.Fail, Clips(ui + "error_004.ogg"), 0.6f, 0.9f, 0.9f),
                E(SfxId.Error, Clips(ui + "error_004.ogg"), 0.5f),
                E(SfxId.DayStart, Clips(ui + "bong_001.ogg"), 0.8f, 1f, 1f),
                // Bed / midnight: victory only when every review is posted (GameManager.DayEndSound)
                E(SfxId.DayEndGood, Clips("Assets/Audio/Music/DayEnd_Victory.ogg"), 0.85f, 1f, 1f),
                E(SfxId.DayEndBad, Clips("Assets/Audio/Music/DayEnd_Failure.ogg"), 0.85f, 1f, 1f),
                E(SfxId.Pop, Clips(ui + "drop_002.ogg"), 0.6f),
                E(SfxId.MomYell, Clips("Assets/Audio/SFX/Voice/MomYell_AnswerMe.ogg"), 1f, 0.97f, 1.03f),
            };
            Audio.gameMusic = BuildUtil.Load<AudioClip>("Assets/Audio/Music/ChillLofi.ogg");
            Audio.menuMusic = Audio.gameMusic;
            Audio.musicBaseVolume = 0.35f;
            EditorUtility.SetDirty(Audio);
        }

        // ---------------------------------------------------------------- campaign (needs games)
        public static void BuildCampaign()
        {
            Campaign = BuildUtil.CreateOrReplaceSO<CampaignConfig>($"{SODir}/Config/CampaignConfig.asset");
            Campaign.realSecondsPerDay = 600f;
            Campaign.startHour = 8;
            Campaign.endHour = 24;
            Campaign.reviewsPerDay = 5;
            string[] names = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };
            string[] taglines =
            {
                "A fresh week. A fresh list of games that need to be destroyed.",
                "The forums remember yesterday. They are waiting for you.",
                "Hump day. The trash is piling up and so is the hate.",
                "Studios have started blocking your IP. Use the other IP.",
                "The final day. Make the internet regret everything.",
            };
            Campaign.days = new DayConfig[5];
            for (int d = 0; d < 5; d++)
            {
                var games = new AnimeGameData[5];
                for (int k = 0; k < 5; k++) games[k] = Games[d * 5 + k];
                Campaign.days[d] = new DayConfig { dayName = names[d], tagline = taglines[d], games = games };
            }
            ApplyDayDifficulty(Campaign); // also appends day 6
            EditorUtility.SetDirty(Campaign);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Re-applies the difficulty curve (and adds day 6 if missing) to the existing campaign asset.</summary>
        [MenuItem("Certified Hater/Apply Day Difficulty")]
        public static void ApplyDayDifficultyInPlace()
        {
            var campaign = BuildUtil.Load<CampaignConfig>($"{SODir}/Config/CampaignConfig.asset");
            ApplyDayDifficulty(campaign);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CertifiedHater] Day difficulty applied: {campaign.MainDays} days + {campaign.TotalDays - campaign.MainDays} bonus day");
        }

        // One row per day: Monday..Friday, then the FNAF-style bonus day 6 (Saturday).
        // Days 1-5 compound: tasks come ~1.4x as often each day, reviews get ~1.25x longer, more tasks can pile up,
        // more trash lands on the floor (stand up and walk; food always stays on the desk), trash comes in bigger
        // piles (from day 3 every source of trash is cut by 25% via TrashAmount), and the forum gets
        // meaner. Reputation carried over between days multiplies forum traffic on top of this (up to x2.5).
        // Day 6 is its own level: tasks every few seconds that stack (three Cokes at once), half the trash on
        // the floor, a brutal late-day ramp, and Mom storms in over ANY ignored task.
        //                                         D1     D2     D3     D4     D5     D6
        static readonly Vector2[] DistractionInterval = { V(30, 48), V(21, 34), V(15, 24), V(11, 17), V(8, 13), V(5, 8) };
        static readonly float[] LateDayRamp =        { 0.8f,  0.75f, 0.7f,  0.65f, 0.6f,  0.55f };
        static readonly int[] MaxConcurrent =        { 2,     2,     3,     3,     4,     6 };
        static readonly float[] DeadlineMult =       { 1f,    1f,    0.95f, 0.9f,  0.85f, 0.8f };
        static readonly float[] FloorChance =        { 0f,    0.05f, 0.12f, 0.2f,  0.3f,  0.5f };
        static readonly float[] ProgressMult =       { 1f,    1.25f, 1.55f, 1.95f, 2.4f,  1.8f };
        static readonly Vector2[] ForumInterval =    { V(20, 32), V(18, 29), V(16, 26), V(15, 24), V(14, 22), V(12, 20) };
        static readonly float[] ArgumentChance =     { 0.2f,  0.22f, 0.25f, 0.28f, 0.32f, 0.35f };
        static readonly float[] ArgumentWinMult =    { 1f,    1.05f, 1.1f,  1.2f,  1.3f,  1.4f };
        static readonly float[] PressureMult =       { 1f,    1.05f, 1.1f,  1.15f, 1.2f,  1.3f };
        static readonly float[] ReplyTimeoutMult =   { 1f,    0.9f,  0.8f,  0.7f,  0.6f,  0.5f };
        static readonly int[] InitialClutter =       { 0,     2,     4,     7,     11,    18 };
        static readonly int[] TrashPerEvent =        { 1,     1,     2,     2,     3,     4 };
        static readonly float[] TrashWeight =        { 1f,    1.3f,  1.7f,  2.2f,  2.8f,  3.5f };
        static readonly int[] MealMess =             { 0,     1,     1,     2,     3,     4 };
        static readonly float[] TrashAmount =        { 1f,    1f,    0.75f, 0.75f, 0.75f, 0.75f };

        static Vector2 V(float a, float b) => new Vector2(a, b);

        /// <summary>
        /// Every day is harder than the last (see the table above). Adds the bonus day 6 if the campaign
        /// only has the 5-day week: its reviews are one game from each day of the week, back as "Definitive Editions".
        /// </summary>
        static void ApplyDayDifficulty(CampaignConfig campaign)
        {
            int mainDays = campaign.MainDays;
            if (mainDays == campaign.days.Length && mainDays == 5)
            {
                var list = new List<DayConfig>(campaign.days) { BonusDay(campaign) };
                campaign.days = list.ToArray();
            }

            for (int d = 0; d < campaign.days.Length; d++)
            {
                var day = campaign.days[d];
                int i = day.bonus ? DistractionInterval.Length - 1 : Mathf.Min(d, DistractionInterval.Length - 2);
                day.distractionInterval = DistractionInterval[i];
                day.lateDayIntervalMultiplier = LateDayRamp[i];
                day.maxConcurrentTasks = MaxConcurrent[i];
                day.deadlineMultiplier = DeadlineMult[i];
                day.floorSpawnChance = FloorChance[i];
                day.progressMultiplier = ProgressMult[i];
                day.forumNotificationInterval = ForumInterval[i];
                day.argumentChance = ArgumentChance[i];
                day.argumentWinMultiplier = ArgumentWinMult[i];
                day.opponentPressureMultiplier = PressureMult[i];
                day.replyTimeoutMultiplier = ReplyTimeoutMult[i];
                day.initialClutter = InitialClutter[i];
                day.trashPerEvent = TrashPerEvent[i];
                day.trashEventWeight = TrashWeight[i];
                day.mealMess = MealMess[i];
                day.trashMultiplier = TrashAmount[i];
                day.allowDuplicateTasks = day.bonus;
                day.momYellsOnAnyIgnored = day.bonus;
                day.fixedReputation = day.bonus ? GameSession.DefaultReputation : -1;
                day.momLines = day.bonus ? BonusMomLines : new string[0];
            }
            EditorUtility.SetDirty(campaign);
        }

        static readonly string[] BonusMomLines =
        {
            "IT'S SATURDAY AND YOU HAVEN'T LEFT THAT CHAIR?!",
            "I CAN HEAR YOU TYPING. I CAN ALWAYS HEAR YOU TYPING.",
            "WHY IS THERE GARBAGE ON THE FLOOR?! WHO RAISED YOU?! ...DON'T ANSWER THAT.",
            "I MADE YOU A BURGER AND YOU LET IT GO COLD FOR A CARTOON GAME?!",
            "THAT'S YOUR FOURTH COKE! WHERE ARE THEY EVEN COMING FROM?!",
            "I'M CALLING YOUR FATHER. HE'S GOING TO READ YOUR REVIEWS. OUT LOUD.",
        };

        /// <summary>Day 6: one game from each day of the week, the game index cycling so it isn't always the first card.</summary>
        static DayConfig BonusDay(CampaignConfig campaign)
        {
            int[] pick = { 2, 1, 4, 2, 4 };
            var games = new List<AnimeGameData>();
            for (int d = 0; d < 5 && d < campaign.days.Length; d++)
            {
                var g = campaign.days[d].games;
                if (g != null && g.Length > 0) games.Add(g[Mathf.Min(pick[d], g.Length - 1)]);
            }
            return new DayConfig
            {
                dayName = "Saturday",
                tagline = "There is no day 6. Every game you destroyed got a \"Definitive Edition\" overnight, your main account got banned, and Mom is home ALL weekend.",
                bonus = true,
                games = games.ToArray(),
            };
        }

        /// <summary>Reputation draws forum traffic: x1 at the starting 50, x2 at 150, capped at x2.5.</summary>
        static void ApplyArgumentTraffic()
        {
            Arguments.reputationBaseline = GameSession.DefaultReputation;
            Arguments.reputationPerDoubling = 100;
            Arguments.minForumActivity = 0.75f;
            Arguments.maxForumActivity = 2.5f;
            EditorUtility.SetDirty(Arguments);
        }

        // ---------------------------------------------------------------- distractions (needs item prefabs)
        public static DistractionEventDefinition[] RandomDistractions;
        public static EmptyBinDistraction EmptyBin;

        public static void BuildDistractions(GameObject[] trashPrefabs, GameObject cola, GameObject burger, GameObject pizza)
        {
            var trash = BuildUtil.CreateOrReplaceSO<SpawnItemDistraction>($"{SODir}/Events/Distraction_ThrowTrash.asset");
            trash.eventName = "Throw Trash";
            trash.taskLabel = "Throw trash";
            trash.notificationTitle = "THROW TRASH";
            trash.notificationBody = "Something in here is starting to smell. Throw the trash out before Mom finds out.";
            trash.deadlineSeconds = 15f;
            trash.momYellsOnFail = true;
            trash.momScorePenalty = -15;
            trash.momLectureMinutes = 20;
            trash.momLines = new[]
            {
                "ANSWER ME! WHY IS THERE GARBAGE ON YOUR DESK?!",
                "WHAT IS THAT SMELL?! CLEAN YOUR ROOM!",
                "I WORK ALL DAY AND YOU CAN'T THROW AWAY ONE WRAPPER?!",
                "YOU HAVE TIME TO ARGUE WITH STRANGERS BUT NOT TO USE A TRASH CAN?!",
                "ONE MORE WRAPPER AND I'M TAKING THE ROUTER!",
            };
            trash.weight = 1.6f;
            trash.itemPrefabs = trashPrefabs;
            trash.spawnArea = SpawnArea.Desk;
            trash.scalesWithSlobbiness = true;
            trash.extraSecondsPerPiece = 4f;
            EditorUtility.SetDirty(trash);

            var c = BuildUtil.CreateOrReplaceSO<SpawnItemDistraction>($"{SODir}/Events/Distraction_DrinkCoke.asset");
            c.eventName = "Drink Coke";
            c.taskLabel = "Drink the Coke";
            c.notificationTitle = "THIRSTY";
            c.notificationBody = "Your throat is drier than the plot of a filler arc. Drink the Coke on your desk.";
            c.deadlineSeconds = 40f;
            c.weight = 1f;
            c.itemPrefabs = new[] { cola };
            c.spawnArea = SpawnArea.Desk;
            EditorUtility.SetDirty(c);

            var b = BuildUtil.CreateOrReplaceSO<SpawnItemDistraction>($"{SODir}/Events/Distraction_EatBurger.asset");
            b.eventName = "Eat Burger";
            b.taskLabel = "Eat the burger";
            b.notificationTitle = "HUNGRY";
            b.notificationBody = "Your stomach is louder than the forum. A burger just appeared on your desk.";
            b.deadlineSeconds = 45f;
            b.weight = 0.9f;
            b.itemPrefabs = new[] { burger };
            b.spawnArea = SpawnArea.Desk;
            EditorUtility.SetDirty(b);

            var p = BuildUtil.CreateOrReplaceSO<SpawnItemDistraction>($"{SODir}/Events/Distraction_EatPizza.asset");
            p.eventName = "Eat Pizza";
            p.taskLabel = "Eat the pizza";
            p.notificationTitle = "PIZZA TIME";
            p.notificationBody = "Mom left pizza on your desk. Eat it before it gets cold (and before she sees the room).";
            p.deadlineSeconds = 45f;
            p.weight = 0.9f;
            p.itemPrefabs = new[] { pizza };
            p.spawnArea = SpawnArea.Desk;
            EditorUtility.SetDirty(p);

            EmptyBin = BuildUtil.CreateOrReplaceSO<EmptyBinDistraction>($"{SODir}/Events/Distraction_EmptyBin.asset");
            EmptyBin.eventName = "Empty Trash Bin";
            EmptyBin.taskLabel = "Empty the bin into the BIG BIN";
            EmptyBin.notificationTitle = "BIN IS FULL";
            EmptyBin.notificationBody = "The trash bin is overflowing. Take it out before Mom sees it.";
            EmptyBin.deadlineSeconds = 60f;
            EmptyBin.weight = 0f;
            EditorUtility.SetDirty(EmptyBin);

            RandomDistractions = new DistractionEventDefinition[] { trash, c, b, p };
            AssetDatabase.SaveAssets();
        }
    }
}
