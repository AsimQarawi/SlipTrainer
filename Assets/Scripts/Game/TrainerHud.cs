using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace SlipTrainer
{
    /// <summary>Builds and updates every menu and on-screen label. Colours and sizes live in Trainer.uss.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class TrainerHud : MonoBehaviour
    {
        static readonly Dodge[] KeyOrder = { Dodge.SlipLeft, Dodge.LeanBack, Dodge.RollUnder, Dodge.SlipRight };

        [SerializeField] TrainerGame game;
        [SerializeField] StyleSheet styles;

        readonly Dictionary<Dodge, VisualElement> keys = new Dictionary<Dodge, VisualElement>();
        readonly List<VisualElement> pips = new List<VisualElement>();
        VisualElement edge, menu, play, pause, results, pipRow, card;
        Label title, streak, countdown, cardTitle, cardText, cardAction;
        Texture2D edgeTexture;
        (TrainerScreen, bool, Drill) shown;
        float edgeStrength;
        SparHud sparring;
        bool stale;

        void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.styleSheets.Add(styles);
            root.AddToClassList("root");
            root.EnableInClassList("vr", VrRig.Active);
            keys.Clear();

            edgeTexture = EdgeTexture();
            edge = Box(root, "edge");
            edge.style.backgroundImage = edgeTexture;
            edge.pickingMode = PickingMode.Ignore;
            play = BuildPlay(root);
            menu = Box(root, "screen");
            results = Box(root, "screen");
            sparring = new SparHud(root, game);
            pause = Box(root, "screen");

            game.DodgePressed += OnDodgePressed;
            game.PunchJudged += OnPunchJudged;
            game.Spar.HitLanded += OnHitLanded;
            stale = true; // drawn in the first Update, once the saved progress has loaded
        }

        void OnDisable()
        {
            game.DodgePressed -= OnDodgePressed;
            game.PunchJudged -= OnPunchJudged;
            game.Spar.HitLanded -= OnHitLanded;
            Destroy(edgeTexture);
        }

        void Update()
        {
            if (stale || shown != (game.Screen, game.Paused, game.Drill)) Show();
            sparring.Update();
            edgeStrength = Mathf.MoveTowards(edgeStrength, 0f, Time.deltaTime * 1.6f);
            edge.style.opacity = edgeStrength;
            if (game.Screen == TrainerScreen.Countdown) countdown.text = Mathf.CeilToInt(game.Countdown).ToString();
            if (game.Screen == TrainerScreen.Drill) UpdatePlay();
        }

        void Show()
        {
            bool playing = game.Screen == TrainerScreen.Countdown || game.Screen == TrainerScreen.Drill;
            bool newDrill = playing && shown.Item3 != game.Drill;
            shown = (game.Screen, game.Paused, game.Drill);
            stale = false;

            Toggle(menu, game.Screen == TrainerScreen.Menu);
            Toggle(play, playing);
            Toggle(results, game.Screen == TrainerScreen.Results);
            Toggle(pause, game.Paused);
            Toggle(countdown, game.Screen == TrainerScreen.Countdown);

            if (newDrill) ResetPlay();
            if (game.Screen == TrainerScreen.Menu) FillMenu();
            if (game.Screen == TrainerScreen.Results) FillResults();
            if (game.Paused) FillPause();
        }

        // ---------- Menu ----------

        void FillMenu()
        {
            menu.Clear();
            VisualElement panel = Box(menu, "menu");
            Text(panel, "SLIP TRAINER", "logo");
            Text(panel, VrRig.Active ? "Stand in your guard, with clear space around you. Dodge with your head." : "Read the punch. Escape before it lands.", "subtitle");

            Button learn = Action(panel, game.StartLearn, "learn");
            VisualElement learnText = Box(learn, "learn__text");
            Text(learnText, "Learn the punches", "learn__title");
            Text(learnText, "Slow motion. Each punch waits until you find the right escape.", "learn__detail");
            Text(learn, game.LessonDone ? "DONE" : "START HERE", game.LessonDone ? "tag tag--quiet" : "tag");

            VisualElement spar = Box(panel, "spar");
            Button bout = Action(spar, game.OpenOpponents, "learn spar__bout");
            VisualElement boutText = Box(bout, "learn__text");
            Text(boutText, "Sparring", "learn__title");
            Text(boutText, "A full bout. Punch, move, and stay on your feet.", "learn__detail");
            Button body = Action(spar, game.OpenBody, "learn spar__body");
            VisualElement bodyText = Box(body, "learn__text");
            Text(bodyText, "Your body", "learn__title");
            Text(bodyText, SparHud.Centimetres(game.Spar.Body.Height) + ", arm " + SparHud.Centimetres(game.Spar.Body.ArmLength), "learn__detail");

            AddPartners(panel);
            Text(panel, "PRACTICE SPEED", "section");
            VisualElement row = Box(panel, "levels");
            for (int i = 0; i < Levels.All.Length; i++) AddLevelCard(row, i);
            Text(panel, "Escape " + Levels.CleanDodgesToPass + " of " + Levels.PunchesPerRound + " punches cleanly to unlock the next level.", "note");

            VisualElement legend = Box(panel, "legend");
            foreach (Dodge dodge in KeyOrder)
            {
                VisualElement item = Box(legend, "legend__item");
                item.Add(new KeyCap(dodge));
                Text(item, Capital(PunchBook.NameOf(dodge)), "legend__label");
            }
            FocusSoon(game.LessonDone ? row[game.HighestUnlocked] : learn);
        }

        int partnerPage;

        /// <summary>Who to train with, in the lesson and in practice.</summary>
        void AddPartners(VisualElement panel)
        {
            Text(panel, "TRAIN WITH", "section");
            VisualElement row = Box(panel, "partners");
            foreach (BoxerCard boxer in BoxerPage(game.Boxers, partnerPage))
            {
                BoxerCard each = boxer;
                Button button = Action(row, () => { game.ChoosePartner(each); FillMenu(); }, each == game.Partner ? "partner partner--chosen" : "partner");
                Text(button, each.title, "partner__name");
                Text(button, each.label, "partner__label");
            }
            if (game.Boxers.Count > BoxersPerPage) Choice(row, "More", () => { partnerPage++; FillMenu(); });
        }

        internal const int BoxersPerPage = 4;

        /// <summary>Up to four boxers. The page after the last one is the first again.</summary>
        internal static IEnumerable<BoxerCard> BoxerPage(IReadOnlyList<BoxerCard> all, int page)
        {
            int pages = (all.Count + BoxersPerPage - 1) / BoxersPerPage;
            return all.Skip(page % pages * BoxersPerPage).Take(BoxersPerPage);
        }

        /// <summary>Five dots, filled in for how hard the boxer is.</summary>
        internal static void Difficulty(VisualElement parent, int level)
        {
            VisualElement dots = Box(parent, "dots");
            for (int i = 1; i <= 5; i++) Box(dots, i <= level ? "dot dot--on" : "dot");
        }

        void AddLevelCard(VisualElement row, int index)
        {
            Level level = Levels.All[index];
            bool open = index <= game.HighestUnlocked;
            int best = game.BestScore(index);
            Button levelCard = Action(row, () => game.StartPractice(index), "level");
            levelCard.SetEnabled(open);
            Text(levelCard, level.Name, "level__name");
            Text(levelCard, level.ReactionWindow.ToString("0.0#") + " s", "level__speed");
            Text(levelCard, "to react", "level__unit");
            VisualElement track = Box(levelCard, "bar");
            Box(track, "bar__fill").style.width = Length.Percent(100f * best / Levels.PunchesPerRound);
            Text(levelCard, !open ? "Locked" : best > 0 ? "Best " + best + " / " + Levels.PunchesPerRound : "Not played yet", "level__best");
        }

        // ---------- Playing ----------

        VisualElement BuildPlay(VisualElement root)
        {
            VisualElement screen = Box(root, "play");
            screen.pickingMode = PickingMode.Ignore;
            VisualElement top = Box(screen, "top");
            title = Text(top, "", "top__title");
            pipRow = Box(top, "pips");
            streak = Text(top, "", "top__streak");

            card = Box(screen, "card");
            cardTitle = Text(card, "", "card__title");
            cardText = Text(card, "", "card__text");
            cardAction = Text(card, "", "card__action");

            countdown = Text(screen, "", "countdown");

            VisualElement bottom = Box(screen, "keys");
            foreach (Dodge dodge in KeyOrder)
            {
                VisualElement key = Box(bottom, "key");
                key.Add(new KeyCap(dodge));
                Text(key, Capital(PunchBook.NameOf(dodge)), "key__label");
                keys[dodge] = key;
            }
            Text(screen, VrRig.Active ? "Left menu button: pause     B or Y: recentre" : "Esc  Pause", "hint");
            return screen;
        }

        void ResetPlay()
        {
            title.text = game.Drill.IsLearn ? "Learn" : Levels.All[game.LevelIndex].Name;
            pipRow.Clear();
            pips.Clear();
            for (int i = 0; i < game.Drill.Count; i++) pips.Add(Box(pipRow, "pip"));
            streak.text = "";
            edgeStrength = 0f;
            foreach (VisualElement key in keys.Values) key.EnableInClassList("key--hint", false);
            card.EnableInClassList("card--open", false);
        }

        void UpdatePlay()
        {
            Drill drill = game.Drill;
            for (int i = 0; i < pips.Count; i++)
            {
                bool judged = i < drill.Attempts.Count;
                bool clean = judged && drill.Attempts[i].Outcome == Outcome.Clean;
                pips[i].EnableInClassList("pip--good", clean);
                pips[i].EnableInClassList("pip--bad", judged && !clean);
                pips[i].EnableInClassList("pip--now", !judged && i == drill.Index);
            }

            bool lesson = drill.IsLearn && drill.Phase == DrillPhase.Punching;
            bool feedback = drill.Phase == DrillPhase.Recovering;
            card.EnableInClassList("card--open", lesson || feedback);
            Dodge hint = lesson && drill.Answer == Dodge.None ? PunchBook.AnswerTo(drill.Current) : Dodge.None;
            foreach (KeyValuePair<Dodge, VisualElement> key in keys) key.Value.EnableInClassList("key--hint", key.Key == hint);
            if (lesson) ShowLesson(drill);
        }

        void ShowLesson(Drill drill)
        {
            Dodge answer = PunchBook.AnswerTo(drill.Current);
            bool mistake = drill.LearnMistake != Dodge.None && drill.Answer == Dodge.None;
            bool held = VrRig.Active && drill.Answer == Dodge.None && drill.Progress >= Drill.LearnHoldPoint - 0.001f;
            SetCard(Capital(PunchBook.NameOf(drill.Current)), held ? "The punch is waiting for your move." : PunchBook.CueFor(drill.Current),
                mistake ? "Not " + PunchBook.NameOf(drill.LearnMistake) + ". Instead, " + PunchBook.ReasonFor(drill.Current)
                    : Capital(PunchBook.NameOf(answer)) + ": " + (VrRig.Active ? MoveFor(answer) : "press the glowing key"),
                mistake ? "bad" : "lesson");
        }

        void OnPunchJudged(Attempt attempt)
        {
            bool clean = attempt.Outcome == Outcome.Clean;
            edge.style.unityBackgroundImageTintColor = clean ? new Color(0.3f, 0.95f, 0.5f) : new Color(1f, 0.12f, 0.1f);
            edgeStrength = clean ? 0.45f : 1f;

            int run = DrillResult.CurrentStreak(game.Drill.Attempts);
            streak.text = run >= 2 ? run + " in a row" : "";

            string punch = PunchBook.NameOf(attempt.Punch);
            if (clean)
                SetCard(CleanLine(attempt.Answer), game.Drill.IsLearn ? "You escaped the " + punch + "."
                    : Capital(punch) + " in " + attempt.ReactionSeconds.ToString("0.00") + " s", "", "good");
            else
                SetCard(attempt.Outcome == Outcome.TooLate ? "Too late" : "Wrong way",
                    "That was a" + (attempt.Punch == PunchType.Uppercut ? "n " : " ") + punch + ".",
                    Capital(PunchBook.ReasonFor(attempt.Punch)), "bad");
        }

        void OnHitLanded(bool byPlayer, HitZone zone, float lost)
        {
            if (byPlayer) return;
            bool blocked = zone == HitZone.Glove;
            edge.style.unityBackgroundImageTintColor = blocked ? new Color(0.5f, 0.7f, 1f) : new Color(1f, 0.12f, 0.1f);
            edgeStrength = blocked ? 0.35f : 1f;
        }

        void OnDodgePressed(Dodge dodge)
        {
            VisualElement key = keys[dodge];
            key.AddToClassList("key--pressed");
            key.schedule.Execute(() => key.RemoveFromClassList("key--pressed")).StartingIn(160);
        }

        void SetCard(string heading, string detail, string action, string mood)
        {
            cardTitle.text = heading;
            cardText.text = detail;
            cardAction.text = action;
            Toggle(cardAction, action.Length > 0);
            foreach (string each in new[] { "good", "bad", "lesson" }) card.EnableInClassList("card--" + each, each == mood);
        }

        /// <summary>How to do the dodge for real, in VR.</summary>
        static string MoveFor(Dodge dodge) =>
            dodge == Dodge.SlipLeft ? "move your head to the left"
            : dodge == Dodge.SlipRight ? "move your head to the right"
            : dodge == Dodge.RollUnder ? "drop your head low"
            : "lean your upper body back";

        static string CleanLine(Dodge dodge) =>
            dodge == Dodge.RollUnder ? "Clean roll!" : dodge == Dodge.LeanBack ? "Clean lean!" : "Clean slip!";

        // ---------- Pause and results ----------

        void FillPause()
        {
            pause.Clear();
            VisualElement panel = Box(pause, "dialog");
            Text(panel, "Paused", "dialog__title");
            Button resume = Choice(panel, "Resume", () => game.SetPaused(false), true);
            Choice(panel, "Restart", game.Restart);
            Choice(panel, "Menu", game.OpenMenu);
            FocusSoon(resume);
        }

        void FillResults()
        {
            results.Clear();
            DrillResult result = game.Result;
            VisualElement panel = Box(results, "dialog dialog--wide");

            if (game.Drill.IsLearn)
            {
                Text(panel, "Lesson complete", "dialog__title good");
                Text(panel, "You know the escapes. Now try them without hints.", "subtitle");
                VisualElement choices = Box(panel, "choices");
                FocusSoon(Choice(choices, "Practice: " + Levels.All[0].Name, () => game.StartPractice(0), true));
                Choice(choices, "Repeat lesson", game.StartLearn);
                Choice(choices, "Menu", game.OpenMenu);
                return;
            }

            Text(panel, (Levels.All[game.LevelIndex].Name + " speed, with " + game.Partner.title).ToUpperInvariant(), "section");
            Text(panel, result.Clean + " / " + result.Total, "score " + (result.Passed ? "good" : "bad"));
            Text(panel, game.JustUnlocked ? Levels.All[game.HighestUnlocked].Name + " unlocked!"
                : result.Passed ? "Level passed"
                : Levels.CleanDodgesToPass - result.Clean + " more to pass", "verdict");

            VisualElement stats = Box(panel, "stats");
            Stat(stats, result.AverageReaction.HasValue ? result.AverageReaction.Value.ToString("0.00") + " s" : "-", "average reaction");
            Stat(stats, result.BestStreak.ToString(), "best streak");
            Stat(stats, game.BestScore(game.LevelIndex) + " / " + result.Total, game.NewBest ? "new best!" : "best score");

            foreach (PunchScore score in result.ByPunch)
            {
                VisualElement line = Box(panel, "punch");
                Text(line, Capital(PunchBook.NameOf(score.Punch)), "punch__name");
                VisualElement track = Box(line, "bar punch__bar");
                VisualElement fill = Box(track, "bar__fill");
                fill.style.width = Length.Percent(score.Total == 0 ? 0f : 100f * score.Clean / score.Total);
                fill.EnableInClassList("bar__fill--weak", score.Clean * 2 <= score.Total);
                Text(line, score.Clean + " / " + score.Total, "punch__score");
            }
            Text(panel, result.MostMissed.HasValue
                ? "Work on the " + PunchBook.NameOf(result.MostMissed.Value) + ": " + PunchBook.ReasonFor(result.MostMissed.Value)
                : "Perfect round. You missed nothing.", "tip");

            VisualElement buttons = Box(panel, "choices");
            int next = game.LevelIndex + 1;
            bool canAdvance = result.Passed && next < Levels.All.Length;
            Button first = canAdvance ? Choice(buttons, "Next: " + Levels.All[next].Name, () => game.StartPractice(next), true) : null;
            Button again = Choice(buttons, "Try again", game.Restart, !canAdvance);
            Choice(buttons, "Menu", game.OpenMenu);
            FocusSoon(first ?? again);
        }

        internal static void Stat(VisualElement parent, string value, string label)
        {
            VisualElement stat = Box(parent, "stat");
            Text(stat, value, "stat__value");
            Text(stat, label, "stat__label");
        }

        // ---------- Helpers ----------

        internal static VisualElement Box(VisualElement parent, string classes) => Styled(new VisualElement(), parent, classes);

        internal static Label Text(VisualElement parent, string text, string classes) => Styled(new Label(text), parent, classes);

        internal static Button Action(VisualElement parent, Action clicked, string classes) => Styled(new Button(clicked), parent, "button " + classes);

        internal static Button Choice(VisualElement parent, string text, Action clicked, bool primary = false)
        {
            Button button = Action(parent, clicked, primary ? "choice choice--primary" : "choice");
            button.text = text;
            return button;
        }

        static T Styled<T>(T element, VisualElement parent, string classes) where T : VisualElement
        {
            foreach (string name in classes.Split(' ')) element.AddToClassList(name);
            parent.Add(element);
            return element;
        }

        internal static void Toggle(VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        internal static void FocusSoon(VisualElement element) => element.schedule.Execute(element.Focus);

        static string Capital(string text) => char.ToUpperInvariant(text[0]) + text.Substring(1);

        /// <summary>Clear in the middle and white at the edges; tinted when a punch is judged.</summary>
        static Texture2D EdgeTexture()
        {
            const int Size = 64;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float across = (x + 0.5f) / Size * 2f - 1f, up = (y + 0.5f) / Size * 2f - 1f;
                    float distance = Mathf.Sqrt(across * across + up * up) / 1.414f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 0.85f, (distance - 0.45f) / 0.55f)));
                }
            texture.Apply();
            return texture;
        }
    }
}
