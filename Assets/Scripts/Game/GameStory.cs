using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LoversGame
{
    // Story, dialogue and minigames. Every conversation is a coroutine run by Game.Run().
    public partial class Game
    {
        const string ME = "You";
        public int Choice;
        public string LastDanceReaction;

        // ================= dialogue primitives =================

        bool AdvancePressed()
        {
            if (Paused) return false;
            var kb = Keyboard.current;
            var m = Mouse.current;
            return (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                   || (m != null && m.leftButton.wasPressedThisFrame);
        }

        IEnumerator TypeOut()
        {
            float t = 0f;
            int lastBlip = 0;
            while (Dlg.Shown < Dlg.Text.Length)
            {
                yield return null;
                if (Paused) continue;
                if (AutoPlay || AdvancePressed()) { Dlg.Shown = Dlg.Text.Length; break; }
                t += Time.deltaTime * Tuning.TextSpeed;
                Dlg.Shown = Mathf.Min(Dlg.Text.Length, Mathf.FloorToInt(t));
                if (Dlg.Shown - lastBlip >= 4) { lastBlip = Dlg.Shown; Sfx.Talk(); }
            }
        }

        public IEnumerator Say(string who, string text)
        {
            Dlg.Begin(who, text);
            yield return TypeOut();
            float auto = 0f;
            while (true)
            {
                yield return null;
                if (AutoPlay) { auto += Time.deltaTime; if (auto > 0.05f) break; continue; }
                if (AdvancePressed()) break;
            }
            Sfx.Play("blip", 0.6f);
            Dlg.Clear();
        }

        public IEnumerator Ask(string who, string text, params string[] options)
        {
            Dlg.Begin(who, text);
            yield return TypeOut();
            Dlg.Choices = options;
            Dlg.Hover = 0;
            Dlg.Picked = -1;
            while (Dlg.Picked < 0)
            {
                yield return null;
                if (Paused) continue;
                if (AutoPlay) { Dlg.Picked = 0; break; }
                var kb = Keyboard.current;
                if (kb == null) continue;
                int n = options.Length;
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) { Dlg.Hover = (Dlg.Hover + n - 1) % n; Sfx.Play("talk"); }
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) { Dlg.Hover = (Dlg.Hover + 1) % n; Sfx.Play("talk"); }
                if (kb.digit1Key.wasPressedThisFrame) Dlg.Picked = 0;
                else if (kb.digit2Key.wasPressedThisFrame && n > 1) Dlg.Picked = 1;
                else if (kb.digit3Key.wasPressedThisFrame && n > 2) Dlg.Picked = 2;
                else if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Dlg.Picked = Dlg.Hover;
            }
            Choice = Mathf.Clamp(Dlg.Picked, 0, options.Length - 1);
            Sfx.Play("select");
            Dlg.Clear();
        }

        IEnumerator StoryLine(string text)
        {
            UI.StoryText = text;
            UI.StoryAlpha = 0f;
            while (UI.StoryAlpha < 1f) { yield return null; UI.StoryAlpha = Mathf.MoveTowards(UI.StoryAlpha, 1f, Time.deltaTime * 1.6f); }
            UI.StoryHint = true;
            float auto = 0f;
            while (true)
            {
                yield return null;
                if (AutoPlay) { auto += Time.deltaTime; if (auto > 0.1f) break; continue; }
                if (AdvancePressed()) break;
            }
            UI.StoryHint = false;
            Sfx.Play("blip", 0.6f);
            while (UI.StoryAlpha > 0f) { yield return null; UI.StoryAlpha = Mathf.MoveTowards(UI.StoryAlpha, 0f, Time.deltaTime * 3f); }
            UI.StoryText = null;
        }

        static string Words(int n)
        {
            switch (n)
            {
                case 4: return "Four";
                case 20: return "Twenty";
                case 40: return "Forty";
                default: return "$" + n;
            }
        }

        // ================= Stage 1-2: opening + mom =================

        IEnumerator IntroSeq()
        {
            SetQuestSilent(Quest.Intro);
            UI.HudVisible = false;
            UI.Fade = 1f;
            Sfx.Music(null);
            yield return Wait(0.5f);

            yield return StoryLine("In this world, everyone must marry within 30 days of turning 21.");
            yield return StoryLine("Those who fail are sent to prison.");
            yield return StoryLine("Yesterday was your 21st birthday.");
            yield return StoryLine("Good luck.");

            Teleport(Player.transform, WakePos);
            PlayerAnim.Face(Vector2.down);
            Teleport(Mom.transform, MomStart);
            CamOverride = null;
            SetArea(RoomBounds);
            SnapCamera();
            Sfx.Music(Sfx.I.Cozy);
            yield return Fade(0f, 1.2f);
            UI.HudVisible = true;
            yield return Wait(0.5f);

            yield return MoveTo(Mom, WakePos + new Vector2(1.4f, -0.4f), 2.2f);
            FaceEachOther(Mom);
            yield return Say("Mom", "Good morning! You're 21 now.");
            yield return Say("Mom", "You know what that means, right?");
            yield return Say(ME, "Please don't say it...");
            Mom.Bounce = true;
            yield return Say("Mom", "You need to get married!");
            Mom.Bounce = false;
            yield return Say("Mom", "I've found a lovely girl named Clara. Go meet her!");
            yield return Say(ME, "Of course you have...");
            SetQuest(Quest.LeaveHome);
        }

        IEnumerator MomTalk()
        {
            FaceEachOther(Mom);
            if (Quest <= Quest.TalkToFriend) yield return Say("Mom", "What are you waiting for? Clara won't meet herself!");
            else if (Quest < Quest.GiveChocolate) yield return Say("Mom", "So? Did you meet Clara? Tell me everything!");
            else if (!IsCouple) yield return Say("Mom", "I can already hear the wedding bells!");
            else yield return Say("Mom", "A RING?! Oh, I need to sit down.");
        }

        IEnumerator GoOutside()
        {
            Sfx.Play("door");
            yield return Fade(1f, 0.35f);
            Teleport(Player.transform, HomeDoorOutside);
            PlayerAnim.Face(Vector2.down);
            SetArea(TownBounds);
            SnapCamera();
            yield return Fade(0f, 0.35f);
            if (Quest == Quest.LeaveHome) SetQuest(Quest.TalkToFriend);
        }

        IEnumerator GoInside()
        {
            Sfx.Play("door");
            yield return Fade(1f, 0.35f);
            Teleport(Player.transform, RoomDoorInside);
            PlayerAnim.Face(Vector2.up);
            SetArea(RoomBounds);
            SnapCamera();
            yield return Fade(0f, 0.35f);
        }

        // ================= Stage 3: friend =================

        IEnumerator FriendTalk()
        {
            FaceEachOther(Friend);
            if (Quest == Quest.TalkToFriend)
            {
                yield return Say("Theo", "Hey! Didn't you just turn 21?");
                yield return Say(ME, "Yeah, yesterday.");
                yield return Ask("Theo", "So, are you married already?",
                    "Not yet. I'm meeting Clara.", "Give me a minute!", "I'm working on it.");
                if (Choice == 1) { yield return Say("Theo", "Tick tock, buddy."); yield return Say(ME, "I'm meeting a girl named Clara, okay?"); }
                else if (Choice == 2) { yield return Say("Theo", "Working on who?"); yield return Say(ME, "Her name's Clara."); }
                yield return Say("Theo", "Clara? Good luck!");
                yield return Say("Theo", "By the way, she really likes flowers.");
                yield return Say("Theo", "The Flower Field is just south-west of here.");
                SetQuest(Quest.CollectFlowers);
            }
            else if (Quest == Quest.CollectFlowers) yield return Say("Theo", "Flowers! South-west! Go go go!");
            else if (Quest == Quest.GiveFlowers) yield return Say("Theo", "Nice bouquet. Clara hangs out north of the main road.");
            else if (IsCouple) yield return Say("Theo", "You two look great together!");
            else yield return Say("Theo", "Still not married? Kidding. You've got this.");
        }

        // ================= Stage 4: flowers =================

        void UseFlowers()
        {
            if (Quest == Quest.CollectFlowers) Run(FlowerSeq());
            else Run(FlowerIdle());
        }

        IEnumerator FlowerIdle()
        {
            if (Quest < Quest.CollectFlowers) yield return Say(ME, "Pretty flowers. Not sure who I'd give them to yet.");
            else if (FlowersCollected) yield return Say(ME, "I already have a bouquet. Time to find Clara!");
            else yield return Say(ME, "Clara already got the best ones from here.");
        }

        IEnumerator FlowerSeq()
        {
            yield return FlowerMinigame();
            FlowersCollected = true;
            Sfx.Play("pop");
            UI.Float(PlayerPos + new Vector2(0f, 1.4f), "Got flowers!", Art.Pink, 11);
            yield return Say(ME, "Perfect. Clara's going to love these.");
            SetQuest(Quest.GiveFlowers);
        }

        IEnumerator FlowerMinigame()
        {
            var g = new FlowerGame { Needed = Tuning.FlowerHits, ZoneWidth = Tuning.FlowerZoneWidth };
            NewFlowerZone(g, -1f);
            Flower = g;
            Sfx.Play("open");
            yield return Wait(0.35f);
            while (g.Hits < g.Needed)
            {
                yield return null;
                if (Paused) continue;
                float dt = Time.deltaTime;
                g.Flash = Mathf.Max(0f, g.Flash - dt);
                if (g.Cooldown > 0f) { g.Cooldown -= dt; continue; }

                g.Pos += g.Dir * (Tuning.FlowerIndicatorSpeed + g.Hits * Tuning.FlowerSpeedUpPerHit) * dt;
                if (g.Pos >= 1f) { g.Pos = 1f; g.Dir = -1f; }
                if (g.Pos <= 0f) { g.Pos = 0f; g.Dir = 1f; }

                var kb = Keyboard.current;
                bool press = kb != null && kb.spaceKey.wasPressedThisFrame;
                if (AutoPlay) { g.Pos = g.ZoneStart + g.ZoneWidth * 0.5f; press = true; }
                if (!press) continue;

                if (g.InZone)
                {
                    g.Hits++;
                    g.Flash = 0.35f;
                    g.FlashColor = Art.Good;
                    g.Message = g.Hits < g.Needed ? "Nice! Keep going!" : "Beautiful bouquet!";
                    Sfx.Play("good");
                    if (g.Hits < g.Needed)
                    {
                        float prev = g.ZoneStart;
                        NewFlowerZone(g, prev);
                        g.Pos = 0f;
                        g.Dir = 1f;
                        g.Cooldown = 0.4f;
                    }
                }
                else
                {
                    g.Flash = 0.35f;
                    g.FlashColor = Art.Bad;
                    g.Message = "Missed! Try again.";
                    g.Cooldown = 0.3f;
                    Sfx.Play("bad", 0.7f);
                }
            }
            yield return Wait(0.7f);
            Flower = null;
        }

        static void NewFlowerZone(FlowerGame g, float previous)
        {
            float start = 0f;
            for (int i = 0; i < 20; i++)
            {
                start = Random.Range(0.08f, 1f - g.ZoneWidth - 0.02f);
                if (previous < 0f || Mathf.Abs(start - previous) > 0.25f) break;
            }
            g.ZoneStart = start;
        }

        // ================= Clara =================

        IEnumerator ClaraTalk()
        {
            FaceEachOther(Clara);
            switch (Quest)
            {
                case Quest.LeaveHome:
                case Quest.TalkToFriend:
                    yield return Say(ME, "That must be Clara...");
                    yield return Say(ME, "I can't meet her empty-handed. Maybe someone in town has advice.");
                    break;
                case Quest.CollectFlowers:
                    yield return Say(ME, "Not yet... I should find some flowers first.");
                    break;
                case Quest.GiveFlowers: yield return ClaraFlowers(); break;
                case Quest.GiveChocolate: yield return ClaraChocolate(); break;
                case Quest.FindCat:
                    yield return Say("Clara", "Any sign of my cat? He loves quiet corners behind buildings.");
                    break;
                case Quest.ReturnCat: yield return ClaraCatAndDate(); break;
                case Quest.WriteLoveLetter:
                    yield return Say(ME, "Wait... I still need to write that letter.");
                    yield return LetterFlow();
                    break;
                case Quest.GiveLoveLetter: yield return ClaraLetter(); break;
                case Quest.EarnRingMoney: yield return Say("Clara", "No pressure... but I do love shiny things."); break;
                case Quest.BuyRing: yield return Say("Clara", "Hmm? Why are you smiling like that?"); break;
                case Quest.Propose: yield return ClaraPropose(); break;
                case Quest.VisitChocolateShop:
                case Quest.EarnChocolateMoney:
                case Quest.BuyChocolate:
                    yield return Say("Clara", "Oh, hi again! Your flowers are on my windowsill.");
                    break;
                default:
                    yield return Say("Clara", "Hi again! It's a lovely day, isn't it?");
                    break;
            }
        }

        // Stage 5
        IEnumerator ClaraFlowers()
        {
            yield return Say("Clara", "Hey! You must be the guy your mom told me about.");
            yield return Say(ME, "Unfortunately, yes.");
            yield return Say(ME, "Uh... these are for you.");
            FlowersCollected = false;
            Clara.Bounce = true;
            yield return Say("Clara", "Aww! They're beautiful. Thank you!");
            Clara.Bounce = false;
            AddLove(Tuning.LoveFlowers, Clara.Pos);
            yield return Wait(0.7f);
            yield return Ask("Clara", "So, are you always this romantic?",
                "Only on special occasions.", "My mom trained me well.", "You haven't seen anything yet.");
            string[] r = { "Lucky me, then!", "Remind me to thank her.", "Ooh. I'll hold you to that." };
            yield return Say("Clara", r[Choice]);
            yield return Say("Clara", "Well, it was nice meeting you!");
            SetQuest(Quest.TalkToChocolateNPC);
        }

        // Stage 9 (second half)
        IEnumerator ClaraChocolate()
        {
            yield return Say(ME, "I got you something.");
            ChocolateOwned = false;
            Clara.Bounce = true;
            yield return Say("Clara", "Chocolate?! You really know how to impress me.");
            Clara.Bounce = false;
            AddLove(Tuning.LoveChocolate, Clara.Pos);
            yield return Wait(0.7f);
            yield return Say("Clara", "Actually, could you help me with something?");
            yield return Ask("Clara", "My cat is missing. I can't find him anywhere.",
                "I'll find him!", "A rescue mission? I'm in.", "This relationship is getting expensive.");
            string[] r = { "My hero!", "Agent Kitty Rescue, go!", "Hey! He's worth it. Mostly." };
            yield return Say("Clara", r[Choice]);
            yield return Say("Clara", "He loves hiding in quiet corners. Listen for meows!");
            CatRescued = false;
            CatObj.SetActive(true);
            SetQuest(Quest.FindCat);
        }

        // Stage 10
        IEnumerator CatSeq()
        {
            Sfx.Play("meow");
            CatRescued = true;
            CatObj.SetActive(false);
            yield return Say(ME, "There you are, little guy! Let's get you home.");
            SetQuest(Quest.ReturnCat);
        }

        IEnumerator ClaraCatAndDate()
        {
            Clara.Bounce = true;
            yield return Say("Clara", "You found him!");
            Clara.Bounce = false;
            ClaraCat.SetActive(true);
            Sfx.Play("meow");
            yield return Say("Clara", "I was so worried. Thank you!");
            AddLove(Tuning.LoveCat, Clara.Pos);
            yield return Wait(0.7f);
            yield return Say("Clara", "You've been really sweet to me.");
            SetQuestSilent(Quest.AcceptDate);
            yield return Ask("Clara", "Would you like to go on a date?",
                "I'd love to.", "It's a date!", "My mom would be proud.");
            string[] r = { "Yay! Let's go to the park.", "It's a date, then! Come on!", "Ha! Let's make her proud, then." };
            yield return Say("Clara", r[Choice]);
            yield return ParkDate();
        }

        // ================= Stage 11-13: park date + dancing =================

        IEnumerator ParkDate()
        {
            SetQuestSilent(Quest.ParkCutscene);
            yield return Fade(1f, 0.6f);
            Player.SetScripted(true);
            Vector2 pStart = ParkWalkStart + new Vector2(0f, 0.35f);
            Vector2 cStart = ParkWalkStart + new Vector2(0f, -0.35f);
            Teleport(Player.transform, pStart);
            Clara.Seated = false;
            Teleport(Clara.transform, cStart);
            SetArea(TownBounds);
            CamOverride = ParkWalkStart + new Vector2(2.5f, 0.5f);
            SnapCamera();
            Sfx.Music(Sfx.I.Romance);
            yield return Fade(0f, 0.6f);

            // walk side by side for a few seconds
            Vector2 walk = new Vector2(5.5f, 0f);
            float dur = 3.6f, t = 0f;
            PlayerAnim.Moving = Clara.Moving = true;
            PlayerAnim.Face(Vector2.right);
            Clara.Face(Vector2.right);
            while (t < dur)
            {
                yield return null;
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                Teleport(Player.transform, pStart + walk * k);
                Teleport(Clara.transform, cStart + walk * k);
                CamOverride = (PlayerPos + Clara.Pos) * 0.5f + new Vector2(0f, 0.5f);
            }
            PlayerAnim.Moving = Clara.Moving = false;
            yield return Wait(0.5f);

            Sfx.Music(Sfx.I.Dance);
            yield return Wait(1.0f);
            Clara.Face(Vector2.up);
            Clara.Bounce = true;
            yield return Say("Clara", "Oh! I love this song.");
            Clara.Bounce = false;
            // step in front of each other to dance
            yield return MoveTo(Clara, PlayerPos + new Vector2(1.2f, 0f), 2.5f);
            FaceEachOther(Clara);
            SetQuestSilent(Quest.Dancing);
            yield return Ask("Clara", "Want to dance?",
                "Absolutely!", "I'm warning you, I'm terrible.", "For you? Anything.");
            string[] r = { "Let's go!", "Perfect. Me too!", "Smooth. Now prove it!" };
            yield return Say("Clara", r[Choice]);

            yield return DanceMinigame();

            int correct = lastDanceCorrect;
            if (correct >= Tuning.DanceGoodScore) LastDanceReaction = "You're actually pretty good!";
            else if (correct >= Tuning.DanceOkScore) LastDanceReaction = "That was fun!";
            else LastDanceReaction = "Well... at least you didn't break my toes.";
            FaceEachOther(Clara);
            yield return Say("Clara", LastDanceReaction);
            AddLove(Tuning.LoveDateBonus, Clara.Pos);
            UI.Float(Clara.Pos + new Vector2(0f, 2.1f), "Date complete!", Color.white, 10);
            yield return Wait(0.6f);
            yield return Say("Clara", "Thanks for today. I had a really nice time.");

            // Stage 13: Clara goes back home, the player stays in the park
            yield return Fade(1f, 0.6f);
            Teleport(Clara.transform, ClaraHome);
            Clara.Face(Vector2.down);
            Clara.Seated = true;
            ClaraCat.SetActive(true);
            CamOverride = null;
            Player.SetScripted(false);
            PlayerAnim.Face(Vector2.down);
            SnapCamera();
            Sfx.Music(Sfx.I.Cozy);
            yield return Fade(0f, 0.6f);
            yield return Say(ME, "I think things are going pretty well.");
            yield return Say(ME, "Maybe I should write her a love letter.");
            SetQuest(Quest.WriteLoveLetter);
            yield return Wait(0.4f);
            yield return LetterFlow();
        }

        int lastDanceCorrect;

        IEnumerator DanceMinigame()
        {
            var g = new DanceGame { Total = Tuning.DanceArrows, Window = Tuning.DanceWindow };
            DanceG = g;
            lastDanceCorrect = 0;
            PlayerAnim.Bounce = true;
            Clara.Bounce = true;
            foreach (var c in new[] { "3", "2", "1" })
            {
                g.Countdown = c;
                Sfx.Play("talk");
                yield return Wait(0.55f);
            }
            g.Countdown = null;
            g.Feedback = "Dance!";

            int last = -1;
            for (int i = 0; i < g.Total; i++)
            {
                g.Index = i;
                int a = Random.Range(0, 4);
                if (a == last && Random.value < 0.6f) a = (a + 1 + Random.Range(0, 3)) % 4;
                last = a;
                g.Arrow = a;
                g.TimeLeft = g.Window;
                bool answered = false;
                float autoT = 0f;

                while (g.TimeLeft > 0f && !answered)
                {
                    yield return null;
                    if (Paused) continue;
                    float dt = Time.deltaTime;
                    g.TimeLeft -= dt;
                    g.Flash = Mathf.Max(0f, g.Flash - dt);
                    int key = ReadDanceKey();
                    if (AutoPlay) { autoT += dt; key = autoT > 0.15f ? a : -1; }
                    if (key < 0) continue;
                    answered = true;
                    if (key == a)
                    {
                        g.Correct++;
                        g.Feedback = g.Correct % 5 == 0 ? "Amazing!" : "Nice!";
                        g.Flash = 0.25f;
                        g.FlashColor = Art.Good;
                        Sfx.Play("good", 0.8f);
                        AddLove(Tuning.LoveDanceHit, Clara.Pos);
                        PlayerAnim.Face(DirOf(a));
                        Clara.Face(DirOf(a));
                    }
                    else
                    {
                        g.Mistakes++;
                        g.Feedback = "Oops!";
                        g.Flash = 0.25f;
                        g.FlashColor = Art.Bad;
                        Sfx.Play("bad", 0.7f);
                        AddLove(Tuning.LoveDanceMiss, Clara.Pos);
                    }
                }
                if (!answered)
                {
                    g.Mistakes++;
                    g.Feedback = "Miss!";
                    g.Flash = 0.25f;
                    g.FlashColor = Art.Bad;
                    Sfx.Play("bad", 0.7f);
                    AddLove(Tuning.LoveDanceMiss, Clara.Pos);
                }
                g.Arrow = -1;
                yield return Wait(0.22f);
            }
            lastDanceCorrect = g.Correct;
            g.Feedback = g.Correct + " / " + g.Total + " steps!";
            yield return Wait(1.0f);
            PlayerAnim.Bounce = false;
            Clara.Bounce = false;
            DanceG = null;
        }

        static Vector2 DirOf(int arrow)
        {
            switch (arrow)
            {
                case 0: return Vector2.up;
                case 1: return Vector2.down;
                case 2: return Vector2.left;
                default: return Vector2.right;
            }
        }

        int ReadDanceKey()
        {
            var kb = Keyboard.current;
            if (kb == null) return -1;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) return 0;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) return 1;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) return 2;
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) return 3;
            return -1;
        }

        // ================= Stage 14: love letter =================

        IEnumerator LetterFlow()
        {
            if (LetterWritten) { if (Quest == Quest.WriteLoveLetter) SetQuest(Quest.GiveLoveLetter); yield break; }
            yield return Say(ME, "*takes a piece of paper out of pocket*");
            LetterDraft = "";
            letterSubmitted = false;
            LetterOpen = true;
            Sfx.Play("paper");
            float auto = 0f;
            while (!letterSubmitted)
            {
                yield return null;
                if (AutoPlay)
                {
                    auto += Time.deltaTime;
                    if (auto > 0.2f) { LetterDraft = "Dear Clara, you make every day brighter."; SubmitLetter(); }
                }
            }
            LetterOpen = false;
            yield return Say(ME, "Done. Now I just have to give it to her.");
            SetQuest(Quest.GiveLoveLetter);
        }

        // ================= Stage 15: becoming a couple =================

        IEnumerator ClaraLetter()
        {
            yield return Say(ME, "Clara... I wrote you something.");
            yield return Say("Clara", "You wrote this for me?");
            yield return Say("", "(Clara reads your letter quietly...)");
            yield return Say("Clara", "That's honestly the sweetest thing anyone's done for me.");
            Clara.Bounce = true;
            yield return Say("Clara", "I really like you.");
            Clara.Bounce = false;
            AddLove(Tuning.LoveLetter, Clara.Pos);
            yield return Wait(0.9f);
            SetQuestSilent(Quest.BecomeCouple);
            yield return Ask("Clara", "So... are we officially together now?",
                "Of course.", "I was hoping you'd ask.", "Wait until my mom hears about this.");
            string[] r = { "Eee! Okay. Official!", "Well, I just did!", "Oh no. She's going to cry, isn't she?" };
            yield return Say("Clara", r[Choice]);
            IsCouple = true;
            UI.Banner("You and Clara are now a couple!");
            Sfx.Play("fanfare");
            Hearts(Clara.Pos, 8);
            yield return Wait(1.6f);
            yield return Say("Clara", "You know... I think I'd like to marry you.");
            yield return Say("Clara", "But you're going to need a ring first.");
            yield return Say(ME, "Back to the chickens, I guess.");
            SetQuest(Money >= Tuning.RingPrice ? Quest.BuyRing : Quest.EarnRingMoney);
        }

        // ================= Stage 18-19: proposal + ending =================

        IEnumerator ClaraPropose()
        {
            if (!RingOwned) { yield return Say(ME, "I need a ring first."); yield break; }
            yield return Say(ME, "Clara, I have something to ask you.");
            yield return Say("Clara", "What is it?");
            UI.ShowRing = true;
            Sfx.Play("heart");
            yield return Say(ME, "Will you marry me?");
            yield return Say("Clara", "...");
            yield return Wait(0.6f);
            UI.ShowRing = false;
            Clara.Bounce = true;
            yield return Say("Clara", "Of course I will!");
            Clara.Bounce = false;
            RingOwned = false;
            Engaged = true;
            FillLove(Clara.Pos);
            Sfx.Play("fanfare");
            UI.Banner("Clara said YES!");
            SetQuestSilent(Quest.GameCompleted);
            yield return Wait(2.2f);
            yield return EndingSeq();
        }

        IEnumerator EndingSeq()
        {
            yield return Fade(1f, 1.2f);
            State = GameState.Ending;
            UI.HudVisible = false;
            Player.SetScripted(true);
            Teleport(Player.transform, WeddingCenter + new Vector2(-0.5f, 0.1f));
            Clara.Seated = false;
            Teleport(Clara.transform, WeddingCenter + new Vector2(0.5f, 0.1f));
            PlayerAnim.Face(Vector2.down);
            Clara.Face(Vector2.down);
            ClaraCat.SetActive(false);
            var mom2 = MakeChar("MomGuest", WeddingCenter + new Vector2(-1.6f, -2.4f), LookMom, false);
            mom2.Face(Vector2.up);
            var theo2 = MakeChar("TheoGuest", WeddingCenter + new Vector2(1.6f, -2.4f), LookTheo, false);
            theo2.Face(Vector2.up);
            var ben2 = MakeChar("BenGuest", WeddingCenter + new Vector2(-2.8f, -3.4f), LookBen, false);
            ben2.Face(Vector2.up);
            var farmer2 = MakeChar("FarmerGuest", WeddingCenter + new Vector2(2.8f, -3.4f), LookFarmer, false);
            farmer2.Face(Vector2.up);
            var cashier2 = MakeChar("CashierGuest", WeddingCenter + new Vector2(4f, -2.2f), LookCashier, false);
            cashier2.Face(Vector2.left);
            var cat2 = Prop("CatGuest", Art.Cat, WeddingCenter + new Vector2(1.4f, -0.3f), null, null, null);
            cat2.SetActive(true);

            CamOverride = WeddingCenter + new Vector2(0f, -0.3f);
            SetArea(WeddingBounds);
            SnapCamera();
            Sfx.Music(Sfx.I.Romance);
            weddingHearts = true;
            yield return Fade(0f, 1.2f);
            Sfx.Play("fanfare");
            yield return Wait(1.0f);

            // title card
            while (UI.TitleAlpha < 1f) { yield return null; UI.TitleAlpha = Mathf.MoveTowards(UI.TitleAlpha, 1f, Time.deltaTime * 0.8f); }
            float hold = 0f;
            while (hold < 3.5f) { yield return null; hold += Time.deltaTime; if (hold > 0.8f && AdvancePressed()) break; if (AutoPlay) break; }
            while (UI.TitleAlpha > 0f) { yield return null; UI.TitleAlpha = Mathf.MoveTowards(UI.TitleAlpha, 0f, Time.deltaTime * 1.5f); }

            mom2.Bounce = true;
            yield return Say("Mom", "Finally!");
            mom2.Bounce = false;
            yield return Say(ME, "I was 21 for one day...");
            yield return Say("Mom", "And now, grandchildren!");
            yield return Say(ME, "Oh no.");
            yield return Wait(0.6f);
            yield return Fade(0.55f, 1.2f);
            State = GameState.Completed;
        }

        bool weddingHearts;
        float weddingHeartTimer;

        void FixedUpdate()
        {
            if (!weddingHearts) return;
            weddingHeartTimer -= Time.fixedDeltaTime;
            if (weddingHeartTimer <= 0f)
            {
                weddingHeartTimer = 0.35f;
                Hearts(WeddingCenter + new Vector2(Random.Range(-3.5f, 3.5f), Random.Range(-2f, 1f)), 1);
            }
        }

        // ================= other NPCs =================

        // Stage 6
        IEnumerator BenTalk()
        {
            FaceEachOther(Ben);
            if (Quest == Quest.TalkToChocolateNPC)
            {
                yield return Say("Ben", "Have you tried the new chocolate shop?");
                yield return Say(ME, "Not yet.");
                yield return Say("Ben", "I bought some for my girlfriend. She absolutely loved it!");
                yield return Say(ME, "That's actually a good idea.");
                yield return Say("Ben", "It's the pink building up the road to the east.");
                SetQuest(Quest.VisitChocolateShop);
            }
            else if (Quest < Quest.TalkToChocolateNPC) yield return Say("Ben", "Lovely day for a walk, huh?");
            else if (Quest <= Quest.GiveChocolate) yield return Say("Ben", "The chocolate shop is the pink one, north-east!");
            else yield return Say("Ben", "Chocolate never fails. Trust me.");
        }

        // Stage 7, 9, 17
        IEnumerator ShopTalk()
        {
            FaceEachOther(Cashier);
            switch (Quest)
            {
                case Quest.VisitChocolateShop:
                    yield return Say("Cashier", "Welcome! Looking for something sweet?");
                    yield return Say(ME, "How much is the chocolate?");
                    yield return Say("Cashier", Words(Tuning.ChocolatePrice) + " dollars.");
                    if (Money >= Tuning.ChocolatePrice)
                    {
                        SetQuestSilent(Quest.BuyChocolate);
                        yield return BuyChocolateFlow();
                    }
                    else
                    {
                        yield return Say(ME, "Right... about that.");
                        yield return Say("Cashier", "No money? Try working at the farm. They always need help.");
                        yield return Say("Cashier", "It's down the south road, then east.");
                        SetQuest(Quest.EarnChocolateMoney);
                    }
                    break;
                case Quest.EarnChocolateMoney:
                    yield return Say("Cashier", "Still " + Words(Tuning.ChocolatePrice).ToLower() + " dollars, sweetie. The farm is south-east!");
                    break;
                case Quest.BuyChocolate:
                    yield return Say("Cashier", "Welcome back! Ready for something sweet?");
                    yield return BuyChocolateFlow();
                    break;
                case Quest.EarnRingMoney:
                case Quest.BuyRing:
                    yield return Say("Cashier", "Chocolate last time. A ring this time?");
                    yield return Say("Cashier", "Someone's making progress!");
                    if (Money >= Tuning.RingPrice) yield return BuyRingFlow();
                    else yield return Say("Cashier", "The ring is $" + Tuning.RingPrice + ". Come back when you have it!");
                    break;
                case Quest.Propose:
                case Quest.GameCompleted:
                    yield return Say("Cashier", "Go get her, tiger!");
                    break;
                default:
                    if (Quest < Quest.VisitChocolateShop) yield return Say("Cashier", "Welcome to the new chocolate shop! Grand opening week!");
                    else yield return Say("Cashier", "Hope she liked the chocolate!");
                    break;
            }
        }

        IEnumerator BuyChocolateFlow()
        {
            yield return Ask("Cashier", "One box of chocolates for $" + Tuning.ChocolatePrice + "?", "Yes, please!", "Not right now.");
            if (Choice != 0) { yield return Say("Cashier", "Take your time!"); yield break; }
            if (ChocolateOwned || Quest != Quest.BuyChocolate) yield break;
            if (!Spend(Tuning.ChocolatePrice, Cashier.Pos)) { yield return Say("Cashier", "You're a little short, sweetie."); yield break; }
            ChocolateOwned = true;
            UI.Float(PlayerPos + new Vector2(0f, 1.3f), "Got chocolate!", Art.Pink, 11);
            yield return Say("Cashier", "Here you go! She's going to love it.");
            SetQuest(Quest.GiveChocolate);
        }

        IEnumerator BuyRingFlow()
        {
            yield return Ask("Cashier", "The engagement ring is $" + Tuning.RingPrice + ". Want it?", "Yes! This is the one.", "Not yet.");
            if (Choice != 0) { yield return Say("Cashier", "I'll keep it shiny for you."); yield break; }
            if (RingOwned) yield break;
            if (!Spend(Tuning.RingPrice, Cashier.Pos)) { yield return Say("Cashier", "Hmm, you're a little short."); yield break; }
            RingOwned = true;
            Sfx.Play("heart");
            UI.Float(PlayerPos + new Vector2(0f, 1.3f), "Got the ring!", Art.Pink, 11);
            yield return Say("Cashier", "Good luck. I'm rooting for you!");
            SetQuest(Quest.Propose);
        }

        // Stage 8
        IEnumerator FarmerTalk()
        {
            FaceEachOther(Farmer);
            if (!FarmHired)
            {
                yield return Say("Farmer", "These chickens are driving me crazy!");
                yield return Say("Farmer", "Catch them for me. " + Words(Tuning.MoneyPerChicken) + " dollars per chicken.");
                yield return Say("Farmer", "Just run into 'em inside the pen. They're slippery!");
                FarmHired = true;
            }
            else yield return Say("Farmer", "Keep 'em coming! $" + Tuning.MoneyPerChicken + " a chicken.");
        }
    }
}
