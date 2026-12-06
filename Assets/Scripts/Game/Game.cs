using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LoversGame
{
    // Starts the game automatically when the scene named "Game" is loaded.
    public static class GameBoot
    {
        public const string SceneName = "Game";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != SceneName) return;
            if (UnityEngine.Object.FindAnyObjectByType<Game>() != null) return;
            Game.Create(false);
        }
    }

    // The whole game: state, quest progression, economy and relationship.
    // Split into partial files: Game (core), GameWorld (map building), GameStory (quests and dialogue).
    public partial class Game : MonoBehaviour
    {
        public static Game I;
        public static bool AutoPlay;   // used by automated playthrough tests only
        static bool nextSkipMenu;

        // ---- state ----
        public GameState State;
        public bool Paused;
        public Quest Quest;
        public int Money;
        public int Love;

        // quest items / flags
        public bool FlowersCollected, ChocolateOwned, CatRescued, LetterWritten, RingOwned;
        public bool FarmHired, IsCouple, Engaged;
        public string LetterText = "";

        // ---- references ----
        public PlayerMovement Player;
        public CharacterAnim PlayerAnim;
        public Camera Cam;
        public GameUI UI;
        public readonly Dialogue Dlg = new Dialogue();
        public FlowerGame Flower;
        public DanceGame DanceG;
        public bool LetterOpen;
        public string LetterDraft = "";
        public Interactable Focus;

        bool busy;
        bool letterSubmitted;
        int restartRequest; // 0 none, 1 restart into game, 2 back to menu
        Rect camBounds;
        Vector2 camPos;
        public Vector2? CamOverride;
        float catHintTimer;
        float chickenHintCooldown;

        public bool Busy { get { return busy; } }
        public Vector2 PlayerPos { get { return Player != null ? (Vector2)Player.transform.position : Vector2.zero; } }

        public static Game Create(bool skipMenu)
        {
            nextSkipMenu = skipMenu;
            var go = new GameObject("LoversGame");
            return go.AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            Time.timeScale = 1f;
            Art.Init();
            gameObject.AddComponent<Sfx>();
            UI = gameObject.AddComponent<GameUI>();
            SetupCamera();
            BuildWorld();

            bool skip = nextSkipMenu;
            nextSkipMenu = false;
            if (skip) StartGame();
            else EnterMenu();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void SetupCamera()
        {
            Cam = Camera.main;
            if (Cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                Cam = go.AddComponent<Camera>();
            }
            Cam.orthographic = true;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Art.Hex("#2b1d2e");
        }

        // ---------- flow ----------

        public void EnterMenu()
        {
            State = GameState.MainMenu;
            Quest = Quest.Intro;
            UI.HudVisible = false;
            UI.Fade = 0f;
            camBounds = TownBounds;
            Sfx.Music(Sfx.I.Cozy);
        }

        public void StartGame()
        {
            if (State == GameState.Playing && Quest != Quest.Intro) return;
            State = GameState.Playing;
            CamOverride = null;
            UI.ShowControls = false;
            Run(IntroSeq());
        }

        public void RequestRestart(bool intoGame) { restartRequest = intoGame ? 1 : 2; }

        void DoRestart(bool intoGame)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            var old = gameObject;
            old.SetActive(false);
            Destroy(old);
            Create(intoGame);
        }

        public void SetPaused(bool p)
        {
            if (Paused == p) return;
            Paused = p;
            Time.timeScale = p ? 0f : 1f;
            Sfx.Play("select");
        }

        // ---------- per frame ----------

        void Update()
        {
            if (restartRequest != 0) { bool into = restartRequest == 1; restartRequest = 0; DoRestart(into); return; }

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (State == GameState.Playing) SetPaused(!Paused);
                else if (State == GameState.MainMenu) UI.ShowControls = false;
            }

            if (State == GameState.MainMenu)
                CamOverride = new Vector2(23f + Mathf.Sin(Time.time * 0.08f) * 10f, 16f + Mathf.Sin(Time.time * 0.05f) * 3f);

            AnimateWater();
            UpdateOpeningAtmosphere();

            bool free = State == GameState.Playing && !Paused && !busy;
            if (Player != null)
            {
                Player.canMove = free;
                Player.useArrowKeys = DanceG == null;
            }

            if (!free) { Focus = null; return; }

            Focus = FindFocus();
            if (kb != null)
            {
                if (Focus != null && kb.eKey.wasPressedThisFrame) Use(Focus);
                else if (kb.lKey.wasPressedThisFrame) TryOpenLetter();
            }

            chickenHintCooldown -= Time.deltaTime;
            CatHint();
        }

        Interactable FindFocus()
        {
            Vector2 p = PlayerPos;
            Interactable best = null;
            float bestD = float.MaxValue;
            foreach (var i in Interactable.All)
            {
                if (i == null || !i.Available) continue;
                float d = Vector2.Distance(p, i.Pos);
                if (d < i.Radius && d < bestD) { best = i; bestD = d; }
            }
            return best;
        }

        public void Use(Interactable i)
        {
            if (i == null || busy || State != GameState.Playing) return;
            if (i.OnUse != null) i.OnUse();
        }

        void LateUpdate()
        {
            if (Cam == null) return;
            if (openingFrame.HasValue)
            {
                FrameOpeningRoom(openingFrame.Value);
                return;
            }
            if (State == GameState.Ending || State == GameState.Completed)
            {
                float fit = Mathf.Max(WeddingBounds.height / 2f, WeddingBounds.width / (2f * Cam.aspect));
                int weddingZoom = Mathf.FloorToInt(Screen.height / (2f * Art.PPU * fit));
                float halfHeight = weddingZoom > 0 ? Screen.height / (2f * Art.PPU * weddingZoom) : fit;
                Cam.orthographicSize = halfHeight;
                Cam.transform.position = new Vector3(WeddingIslandCenter.x, WeddingIslandCenter.y, -10f);
                FillWeddingWater(halfHeight * Cam.aspect, halfHeight);
                return;
            }

            int zoom = Mathf.Max(1, Mathf.RoundToInt(Screen.height / (14f * Art.PPU)));
            Cam.orthographicSize = Screen.height / (2f * Art.PPU * zoom);

            Vector2 target = CamOverride ?? (PlayerPos + new Vector2(0f, 0.5f));
            camPos = Vector2.Lerp(camPos, target, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            camPos = ClampCam(camPos);
            float unit = 1f / (Art.PPU * zoom);
            var p = new Vector2(Mathf.Round(camPos.x / unit) * unit, Mathf.Round(camPos.y / unit) * unit);
            Cam.transform.position = new Vector3(p.x, p.y, -10f);
        }

        Vector2 ClampCam(Vector2 p)
        {
            float h = Cam.orthographicSize, w = h * Cam.aspect;
            Rect b = camBounds;
            p.x = b.width <= 2f * w ? b.center.x : Mathf.Clamp(p.x, b.xMin + w, b.xMax - w);
            p.y = b.height <= 2f * h ? b.center.y : Mathf.Clamp(p.y, b.yMin + h, b.yMax - h);
            return p;
        }

        public void SetArea(Rect bounds) { camBounds = bounds; }

        public void SnapCamera()
        {
            camPos = CamOverride ?? (PlayerPos + new Vector2(0f, 0.5f));
            if (Cam != null) camPos = ClampCam(camPos);
        }

        public bool InRoom { get { return PlayerPos.x < -10f; } }

        // ---------- sequence runner ----------
        // Story sequences are coroutines. While one runs the player can't move or interact.
        // The runner catches exceptions so a bug can never leave the player stuck.

        public void Run(IEnumerator seq)
        {
            if (busy) return;
            StartCoroutine(Runner(seq));
        }

        IEnumerator Runner(IEnumerator root)
        {
            busy = true;
            var stack = new Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                bool moved;
                object current = null;
                try
                {
                    moved = top.MoveNext();
                    if (moved) current = top.Current;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    RecoverFromError();
                    break;
                }
                if (!moved) { stack.Pop(); continue; }
                var inner = current as IEnumerator;
                if (inner != null) { stack.Push(inner); continue; }
                yield return current;
            }
            busy = false;
        }

        void RecoverFromError()
        {
            Dlg.Clear();
            Flower = null;
            DanceG = null;
            LetterOpen = false;
            CamOverride = null;
            UI.Fade = 0f;
            UI.StoryText = null;
            UI.StoryHint = false;
            RecoverOpening();
            UI.HudVisible = State == GameState.Playing;
            if (Player != null) Player.SetScripted(false);
            if (PlayerAnim != null) PlayerAnim.Bounce = false;
        }

        public IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { yield return null; t += Time.deltaTime; }
        }

        public IEnumerator Fade(float to, float duration)
        {
            float from = UI.Fade;
            float t = 0f;
            while (t < duration)
            {
                yield return null;
                t += Time.deltaTime;
                UI.Fade = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            }
            UI.Fade = to;
        }

        // ---------- quests ----------

        public void SetQuest(Quest q)
        {
            Quest = q;
            if (Quests.Announce(q))
            {
                UI.Notify("New Quest", Quests.Describe(q));
                Sfx.Play("quest");
            }
            CheckMoneyQuests();
        }

        public void SetQuestSilent(Quest q) { Quest = q; }

        void CheckMoneyQuests()
        {
            if (Quest == Quest.EarnChocolateMoney && Money >= Tuning.ChocolatePrice) SetQuest(Quest.BuyChocolate);
            else if (Quest == Quest.EarnRingMoney && Money >= Tuning.RingPrice) SetQuest(Quest.BuyRing);
        }

        public bool QuestProgress(out int current, out int target)
        {
            current = Money;
            target = 0;
            if (Quest == Quest.EarnChocolateMoney) target = Tuning.ChocolatePrice;
            else if (Quest == Quest.EarnRingMoney) target = Tuning.RingPrice;
            return target > 0;
        }

        // The interactable that moves the current quest forward (gets the "!" marker).
        public Interactable QuestTarget()
        {
            switch (Quest)
            {
                case Quest.LeaveHome: return BedroomDoorI;
                case Quest.TalkToFriend: return FriendI;
                case Quest.CollectFlowers: return FlowerI;
                case Quest.GiveFlowers:
                case Quest.GiveChocolate:
                case Quest.ReturnCat:
                case Quest.GiveLoveLetter:
                case Quest.Propose: return ClaraI;
                case Quest.TalkToChocolateNPC: return BenI;
                case Quest.VisitChocolateShop:
                case Quest.BuyChocolate:
                case Quest.BuyRing: return ShopI;
                case Quest.EarnChocolateMoney:
                case Quest.EarnRingMoney: return FarmHired ? null : FarmerI;
                case Quest.FindCat: return CatI;
                default: return null;
            }
        }

        // ---------- love & money ----------

        public void AddLove(int amount, Vector2 at)
        {
            if (amount == 0) return;
            Love = Mathf.Clamp(Love + amount, 0, 100);
            Vector3 p = at + new Vector2(0f, 1.4f);
            if (amount > 0) UI.Float(p, "+" + amount + " Love", Art.Pink, amount >= 10 ? 13 : 10);
            else UI.Float(p, amount + " Love", Art.Bad, 10);
            if (amount >= 5)
            {
                Hearts(at, amount >= 30 ? 16 : amount >= 15 ? 10 : 6);
                Sfx.Play("heart");
            }
        }

        public void FillLove(Vector2 at)
        {
            int diff = 100 - Love;
            Love = 100;
            UI.Float(at + new Vector2(0f, 1.4f), diff > 0 ? "+" + diff + " Love" : "Love MAX", Art.Pink, 14);
            Hearts(at, 22);
        }

        public void AddMoney(int amount, Vector2 at)
        {
            Money = Mathf.Max(0, Money + amount);
            UI.Float(at + new Vector2(0f, 1f), "+$" + amount, Art.Gold, 11);
            CheckMoneyQuests();
        }

        public bool Spend(int price, Vector2 at)
        {
            if (price < 0 || Money < price) return false;
            Money -= price;
            UI.Float(at + new Vector2(0f, 1.6f), "-$" + price, Art.Gold, 11);
            Sfx.Play("coin");
            return true;
        }

        public void Hearts(Vector2 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Heart");
                go.transform.SetParent(transform);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Art.Heart;
                sr.sortingOrder = Sort.Fx;
                var h = go.AddComponent<HeartFx>();
                h.Init(at + new Vector2(UnityEngine.Random.Range(-0.7f, 0.7f), UnityEngine.Random.Range(0.6f, 1.3f)),
                       UnityEngine.Random.Range(1.0f, 1.8f));
            }
        }

        // ---------- farm ----------

        public void CatchChicken(Chicken c)
        {
            if (!c.gameObject.activeSelf) return;
            c.gameObject.SetActive(false);
            Sfx.Play("cluck");
            Sfx.Play("coin", 0.8f);
            AddMoney(Tuning.MoneyPerChicken, c.transform.position);
            StartCoroutine(RespawnChicken(c));
        }

        IEnumerator RespawnChicken(Chicken c)
        {
            yield return new WaitForSeconds(Tuning.ChickenRespawnSeconds);
            if (c == null) yield break;
            Vector2 pos = FarmCenter;
            for (int tries = 0; tries < 12; tries++)
            {
                pos = FarmCenter + UnityEngine.Random.insideUnitCircle * (FarmRadius * 0.6f);
                if (Vector2.Distance(pos, PlayerPos) > 2.5f) break;
            }
            c.Place(pos);
            c.gameObject.SetActive(true);
        }

        public void ChickenTouched(Chicken c)
        {
            if (chickenHintCooldown > 0f) return;
            chickenHintCooldown = 3f;
            Sfx.Play("cluck", 0.6f);
            UI.Float((Vector2)c.transform.position + new Vector2(0f, 0.8f), "Talk to the farmer first!", Color.white, 9);
        }

        void CatHint()
        {
            if (Quest != Quest.FindCat || CatObj == null || !CatObj.activeSelf) return;
            catHintTimer -= Time.deltaTime;
            float d = Vector2.Distance(PlayerPos, CatSpot);
            if (catHintTimer <= 0f && d < 10f)
            {
                catHintTimer = 5f;
                Sfx.Play("meow", Mathf.Lerp(0.6f, 0.15f, d / 10f));
                UI.Float(CatSpot + new Vector2(0f, 0.9f), "meow~", new Color(1f, 1f, 1f, 0.9f), 9);
            }
        }

        // ---------- letter ----------

        public void TryOpenLetter()
        {
            if (busy || Quest != Quest.WriteLoveLetter || LetterWritten) return;
            Run(LetterFlow());
        }

        public bool SubmitLetter()
        {
            if (!LetterOpen || string.IsNullOrWhiteSpace(LetterDraft)) return false;
            string text = LetterDraft.Trim();
            if (text.Length > Tuning.LetterMaxChars) text = text.Substring(0, Tuning.LetterMaxChars);
            LetterText = text;
            LetterWritten = true;
            letterSubmitted = true;
            Sfx.Play("paper");
            return true;
        }

        // ---------- utility ----------

        public static void Teleport(Transform t, Vector2 p)
        {
            var rb = t.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = p; rb.linearVelocity = Vector2.zero; }
            t.position = p;
        }

        public IEnumerator MoveTo(CharacterAnim c, Vector2 target, float speed)
        {
            c.Moving = true;
            while (Vector2.Distance(c.Pos, target) > 0.02f)
            {
                yield return null;
                Vector2 next = Vector2.MoveTowards(c.Pos, target, speed * Time.deltaTime);
                c.Face(next - c.Pos);
                Teleport(c.transform, next);
            }
            c.Moving = false;
        }

        void FaceEachOther(CharacterAnim npc)
        {
            if (npc == null || PlayerAnim == null) return;
            npc.Face(PlayerPos - npc.Pos);
            PlayerAnim.Face(npc.Pos - PlayerPos);
        }
    }
}
