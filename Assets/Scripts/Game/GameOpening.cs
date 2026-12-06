using System.Collections;
using UnityEngine;

namespace LoversGame
{
    public partial class Game
    {
        static readonly Vector2 CurtainWindow = new Vector2(-19.5f, 7.5f);
        static readonly Vector2 Bedside = new Vector2(-23.625f, 5.375f);
        static readonly Vector2 Bed = new Vector2(-24.5f, 5f);
        static readonly Vector2 WindowApproach = new Vector2(-19.375f, 5.75f);
        static readonly Rect BedsideShot = new Rect(-26f, 3.1f, 6.3f, 5f);
        static readonly Rect BedroomShot = new Rect(-26.95f, 1.25f, 10.9f, 7.5f);

        Rect? openingFrame;
        SpriteRenderer curtainLeft, curtainRight, windowLight, restingPlayer;
        Sprite awakeInBed;
        readonly SpriteRenderer[] morningDust = new SpriteRenderer[6];
        bool curtainsOpen;
        float clockBeat, lightTime;

        public bool InOpeningRoom => openingFrame.HasValue;

        void BuildOpeningRoom()
        {
            // Both windows start closed. This one catches the morning light.
            PlaceCurtain(new Vector2(-23.5f, CurtainWindow.y));
            (curtainLeft, curtainRight) = PlaceCurtain(CurtainWindow);
            windowLight = Obj("Morning light", Art.WindowLight, CurtainWindow + new Vector2(-2.25f, -3.25f), Sort.Ground + 16)
                .GetComponent<SpriteRenderer>();
            SetWindowLight(0f);
            for (int i = 0; i < morningDust.Length; i++)
            {
                var dust = Obj("Dust mote", Art.Pixel, CurtainWindow, Sort.Ground + 17).GetComponent<SpriteRenderer>();
                dust.transform.localScale = Vector3.one / Art.PPU;
                dust.enabled = false;
                morningDust[i] = dust;
            }

            var cup = new Vector2(-18.75f, 5.85f);
            Obj("Tea cup", Art.TeaCup, cup, Sort.Order(5.2f) + 1);
            restingPlayer = Obj("Under the covers", People.BuildResting(LookPlayer, false), Bed + Vector2.up * 0.25f,
                Sort.Order(Bed.y) + 1).GetComponent<SpriteRenderer>();
            awakeInBed = People.BuildResting(LookPlayer, true);
            restingPlayer.enabled = false;

            const int floorOrder = Sort.Ground + 12;
            foreach (var pos in new[] { new Vector2(-24.1f, 4.15f), new Vector2(-22.85f, 5.55f),
                new Vector2(-21.4f, 4.8f), new Vector2(-19.75f, 3.75f), new Vector2(-18.7f, 6.55f) })
                Obj("Crumpled paper", Art.CrumpledPaper, pos, floorOrder);
            Obj("Discarded shirt", Art.DiscardedShirt, new Vector2(-23.65f, 4.75f), floorOrder);
            var laundry = Obj("Discarded shirt", Art.DiscardedShirt, new Vector2(-19.4f, 4.3f), floorOrder).GetComponent<SpriteRenderer>();
            laundry.flipX = true;
            laundry.color = Art.Hex("#e9b5b5");
            Obj("Unwashed plate", Art.DirtyPlate, new Vector2(-20.2f, 5.15f), floorOrder);
        }

        (SpriteRenderer left, SpriteRenderer right) PlaceCurtain(Vector2 center)
        {
            Obj("Curtain rod", Art.CurtainRod, center + Vector2.up * 0.3125f, Sort.Ground + 19);
            var left = Obj("Left curtain", Art.Curtain, center + Vector2.left * 0.1875f, Sort.Ground + 18).GetComponent<SpriteRenderer>();
            var right = Obj("Right curtain", Art.Curtain, center + Vector2.right * 0.1875f, Sort.Ground + 18).GetComponent<SpriteRenderer>();
            right.flipX = true;
            return (left, right);
        }

        void SetWindowLight(float amount)
        {
            float spread = Mathf.Lerp(0.1875f, 0.4375f, amount);
            curtainLeft.transform.position = CharacterAnim.Snap(CurtainWindow + Vector2.left * spread);
            curtainRight.transform.position = CharacterAnim.Snap(CurtainWindow + Vector2.right * spread);
            windowLight.color = new Color(1f, 1f, 1f, amount);
        }

        IEnumerator IntroSeq()
        {
            SetQuestSilent(Quest.Intro);
            UI.HudVisible = false;
            UI.Fade = 1f;
            Sfx.Music(null);
            yield return Wait(0.35f);

            yield return StoryLine("Unemployed");
            yield return StoryLine("Lonely");
            yield return StoryLine("No plans for the future");
            yield return StoryLine("Living with your mother");
            yield return StoryLine("Life wasn't exactly going as planned");

            SetArea(RoomBounds);
            openingFrame = BedsideShot;
            UI.OpeningShade = 0.32f;
            Player.SetScripted(true);
            Teleport(Player.transform, Bed + Vector2.up * 1.05f);
            ShowPlayerInBed(true);
            Teleport(Mom.transform, new Vector2(RoomDoorInside.x, 3.3f));
            Mom.Face(Vector2.up);

            yield return Fade(0f, 0.85f);
            for (float t = 0f; t < 0.6f;)
            {
                yield return null;
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / 0.6f);
                openingFrame = new Rect(Vector2.Lerp(BedsideShot.position, BedroomShot.position, k),
                    Vector2.Lerp(BedsideShot.size, BedroomShot.size, k));
            }
            openingFrame = BedroomShot;
            Sfx.Play("door", 0.55f);
            yield return MoveTo(Mom, new Vector2(-21.4f, WindowApproach.y), 3.1f);
            yield return MoveTo(Mom, WindowApproach, 3.1f);
            yield return MoveTo(Mom, new Vector2(WindowApproach.x, 6.28f), 2.3f);
            yield return OpenCurtains();
            restingPlayer.sprite = awakeInBed;
            Mom.Face(PlayerPos - Mom.Pos);

            yield return Say("Mom", "You need to get married!");
            yield return Say(ME, "Good morning to you too, Mom.");
            yield return Say("Mom", "Look at yourself! You don't work, you don't go out, you barely eat.");
            yield return Say("Mom", "I haven't seen you genuinely smile in months.");
            yield return Say(ME, "And marriage is supposed to fix all that?");
            yield return Say("Mom", "You'll have someone to wake up beside.");
            yield return Say("Mom", "Someone to make plans with.");
            yield return Say("Mom", "Someone to grow old with.");
            yield return Say(ME, "Sounds nice when you put it like that.");
            yield return Say("Mom", "Wonderful! You're meeting Clara today.");
            yield return Say(ME, "Wait, what?!");
            yield return Say("Mom", "Oh, you're going to love her!");

            Sfx.Play("paper", 0.45f);
            Teleport(Player.transform, Bedside);
            PlayerAnim.Face(Vector2.down);
            PlayerAnim.Seated = true;
            ShowPlayerInBed(false);
            yield return Wait(0.22f);
            PlayerAnim.Seated = false;
            yield return MoveTo(PlayerAnim, WakePos, 1.8f);
            Player.SetScripted(false);
            SetQuestSilent(Quest.LeaveHome);
            UI.OpeningHint = "Head outside";
        }

        void ShowPlayerInBed(bool inBed)
        {
            restingPlayer.enabled = inBed;
            PlayerAnim.Visual.gameObject.SetActive(!inBed);
            PlayerAnim.Shadow.gameObject.SetActive(!inBed);
        }

        IEnumerator StoryLine(string line)
        {
            UI.StoryText = line;
            UI.StoryAlpha = 0f;
            while (UI.StoryAlpha < 1f)
            {
                yield return null;
                UI.StoryAlpha = Mathf.MoveTowards(UI.StoryAlpha, 1f, Time.deltaTime * 1.6f);
            }
            UI.StoryHint = true;
            if (AutoPlay) yield return Wait(0.1f);
            else while (!AdvancePressed()) yield return null;

            UI.StoryHint = false;
            Sfx.Play("blip", 0.6f);
            while (UI.StoryAlpha > 0f)
            {
                yield return null;
                UI.StoryAlpha = Mathf.MoveTowards(UI.StoryAlpha, 0f, Time.deltaTime * 3f);
            }
            UI.StoryText = null;
        }

        IEnumerator OpenCurtains()
        {
            curtainsOpen = true;
            Mom.Face(Vector2.up);
            Sfx.Play("paper", 0.85f);
            Sfx.Music(Sfx.I.Morning);

            for (float t = 0f; t < 0.95f;)
            {
                yield return null;
                t += Time.deltaTime;
                float light = Mathf.SmoothStep(0f, 1f, t / 0.95f);
                UI.OpeningShade = 0.32f * (1f - light);
                SetWindowLight(light);
            }
            UI.OpeningShade = 0f;
            SetWindowLight(1f);
            yield return Wait(0.17f);
        }

        void UpdateOpeningAtmosphere()
        {
            if (!InOpeningRoom || Paused) return;
            if (!curtainsOpen)
            {
                clockBeat -= Time.deltaTime;
                if (clockBeat <= 0f)
                {
                    Sfx.Play("clock");
                    clockBeat = 1f;
                }
                return;
            }

            lightTime += Time.deltaTime;
            for (int i = 0; i < morningDust.Length; i++)
            {
                var dust = morningDust[i];
                float drift = lightTime * (0.32f + i * 0.026f) + i * 1.37f;
                float height = (i + 1f) / (morningDust.Length + 1f);
                float dx = Mathf.Lerp(-1.35f, -0.15f, height) + Mathf.Sin(drift) * 0.28f;
                float dy = Mathf.Lerp(-3f, -0.15f, height) + Mathf.Cos(drift) * 0.22f;
                dust.transform.position = CharacterAnim.Snap(CurtainWindow + new Vector2(dx, dy));
                Color color = Art.Cream;
                color.a = windowLight.color.a * (0.27f + 0.23f * Mathf.Sin(drift * 1.6f));
                dust.color = color;
                dust.enabled = true;
            }
        }

        void FrameOpeningRoom(Rect frame)
        {
            float aspect = Cam.aspect;
            float halfHeight = Mathf.Max(frame.height / 2f, frame.width / (2f * aspect));
            Cam.orthographicSize = halfHeight;
            float unit = 2f * halfHeight / Mathf.Max(1, Screen.height);
            Vector2 center = frame.center;
            Cam.transform.position = new Vector3(Mathf.Round(center.x / unit) * unit, Mathf.Round(center.y / unit) * unit, -10f);
        }

        void LeaveOpeningRoom()
        {
            openingFrame = null;
            UI.OpeningShade = 0f;
            UI.OpeningHint = null;
            foreach (var dust in morningDust) dust.enabled = false;
            Sfx.Music(Sfx.I.Cozy);
        }

        void RecoverOpening()
        {
            if (!InOpeningRoom) return;
            ShowPlayerInBed(false);
            Teleport(Player.transform, WakePos);
            PlayerAnim.Seated = false;
            PlayerAnim.Moving = false;
            Mom.Moving = false;
            Mom.gameObject.SetActive(true);
            curtainsOpen = true;
            SetWindowLight(1f);
            SetQuestSilent(Quest.LeaveHome);
            LeaveOpeningRoom();
        }
    }
}
