using UnityEngine;

namespace LoversGame
{
    public enum GameState { MainMenu, Playing, Ending, Completed }

    public enum Quest
    {
        Intro,
        LeaveHome,
        TalkToFriend,
        CollectFlowers,
        GiveFlowers,
        TalkToChocolateNPC,
        VisitChocolateShop,
        EarnChocolateMoney,
        BuyChocolate,
        GiveChocolate,
        FindCat,
        ReturnCat,
        AcceptDate,
        ParkCutscene,
        Dancing,
        WriteLoveLetter,
        GiveLoveLetter,
        BecomeCouple,
        EarnRingMoney,
        BuyRing,
        Propose,
        GameCompleted
    }

    // All gameplay numbers live here so they are easy to tweak during the jam.
    public static class Tuning
    {
        public static float MoveSpeed = 4.5f;

        public static int ChickenCount = 6;
        public static float ChickenWanderSpeed = 1.1f;
        public static float ChickenFleeSpeed = 3.0f;
        public static float ChickenDetectRadius = 2.4f;
        public static float ChickenCatchRadius = 0.6f;
        public static float ChickenRespawnSeconds = 3.5f;

        public static int MoneyPerChicken = 4;
        public static int ChocolatePrice = 20;
        public static int RingPrice = 40;

        public static int LoveFlowers = 10;
        public static int LoveChocolate = 15;
        public static int LoveCat = 20;
        public static int LoveDanceHit = 1;
        public static int LoveDanceMiss = -2;
        public static int LoveDateBonus = 5;
        public static int LoveLetter = 30;

        public static float FlowerIndicatorSpeed = 1.9f; // bar lengths per second
        public static float FlowerSpeedUpPerHit = 0.35f; // marker gets faster after each success
        public static float FlowerZoneWidth = 0.13f;     // fraction of the bar (never shrinks)
        public static int FlowerHits = 3;

        public static int DanceArrows = 20;
        public static float DanceWindow = 0.9f;          // seconds per arrow
        public static int DanceGoodScore = 16;           // correct inputs for the "good" reaction
        public static int DanceOkScore = 10;             // correct inputs for the "average" reaction

        public static float TextSpeed = 45f;             // characters per second
        public static int LetterMaxChars = 300;
    }

    public static class Quests
    {
        public static string Describe(Quest q)
        {
            switch (q)
            {
                case Quest.LeaveHome: return "Leave home and meet Clara.";
                case Quest.TalkToFriend: return "Talk to Theo on the way into town.";
                case Quest.CollectFlowers: return "Find flowers for Clara.";
                case Quest.GiveFlowers: return "Give the flowers to Clara.";
                case Quest.TalkToChocolateNPC: return "Explore the town.";
                case Quest.VisitChocolateShop: return "Buy chocolate for Clara.";
                case Quest.EarnChocolateMoney: return "Earn $" + Tuning.ChocolatePrice + " at the farm.";
                case Quest.BuyChocolate: return "Buy chocolate for Clara.";
                case Quest.GiveChocolate: return "Give the chocolate to Clara.";
                case Quest.FindCat: return "Find Clara's missing cat.";
                case Quest.ReturnCat: return "Return the cat to Clara.";
                case Quest.AcceptDate: return "Answer Clara.";
                case Quest.ParkCutscene: return "Enjoy the date.";
                case Quest.Dancing: return "Dance with Clara!";
                case Quest.WriteLoveLetter: return "Write a love letter for Clara.";
                case Quest.GiveLoveLetter: return "Give the love letter to Clara.";
                case Quest.BecomeCouple: return "Talk with Clara.";
                case Quest.EarnRingMoney: return "Earn money for the ring.";
                case Quest.BuyRing: return "Buy the engagement ring.";
                case Quest.Propose: return "Propose to Clara.";
                case Quest.GameCompleted: return "Happily ever after.";
                default: return null;
            }
        }

        // Short in-between steps (inside one conversation) don't pop a "New Quest" banner.
        public static bool Announce(Quest q)
        {
            return q != Quest.Intro && q != Quest.AcceptDate && q != Quest.ParkCutscene &&
                   q != Quest.Dancing && q != Quest.BecomeCouple && q != Quest.GameCompleted;
        }
    }

    public static class Sort
    {
        public const int Ground = -20000;
        public const int GroundDecor = -15000;
        public const int Fx = 30000;
        public static int Order(float y) { return 10000 - Mathf.RoundToInt(y * 32f); }
    }

    public class Dialogue
    {
        public bool Active;
        public string Speaker = "";
        public string Text = "";
        public int Shown;
        public string[] Choices;
        public int Hover;
        public int Picked = -1;

        public void Begin(string speaker, string text)
        {
            Active = true;
            Speaker = speaker ?? "";
            Text = text ?? "";
            Shown = 0;
            Choices = null;
            Picked = -1;
            Hover = 0;
        }

        public void Clear()
        {
            Active = false;
            Choices = null;
        }
    }

    public class FlowerGame
    {
        public int Hits;
        public int Needed;
        public float Pos;
        public float Dir = 1f;
        public float ZoneStart;
        public float ZoneWidth;
        public float Cooldown;
        public float Flash;
        public Color FlashColor;
        public string Message;
        public bool InZone { get { return Pos >= ZoneStart && Pos <= ZoneStart + ZoneWidth; } }
    }

    public class DanceGame
    {
        public int Index;
        public int Total;
        public int Correct;
        public int Mistakes;
        public int Arrow = -1;     // 0 up, 1 down, 2 left, 3 right, -1 none
        public float TimeLeft;
        public float Window;
        public bool ShowingResult;
        public Color ResultColor;
        public string Feedback = "";
        public string Countdown;
    }
}
