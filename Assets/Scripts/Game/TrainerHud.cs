using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.TextCore.Text;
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
        [SerializeField] Portraits portraits;

        readonly Dictionary<Dodge, VisualElement> keys = new Dictionary<Dodge, VisualElement>();
        readonly List<VisualElement> pips = new List<VisualElement>();
        VisualElement edge, play, pause, results, pipRow, card;
        Label title, streak, countdown, cardTitle, cardText, cardAction;
        Texture2D edgeTexture, shadeTexture;
        (TrainerScreen, bool, bool, Drill) shown;
        float edgeStrength;
        SparHud sparring;
        MenuHud menus;
        SettingsHud settings;
        VisualElement lit;
        bool stale;

        void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.styleSheets.Add(styles);
            root.AddToClassList("root");
            root.EnableInClassList("vr", VrRig.Active);
            keys.Clear();
            FontAsset lettering = Ui.Lettering();
            if (lettering != null) root.style.unityFontDefinition = new StyleFontDefinition(lettering);
            root.RegisterCallback<FocusInEvent>(OnFocus);

            edgeTexture = EdgeTexture();
            edge = Box(root, "edge");
            edge.style.backgroundImage = edgeTexture;
            edge.pickingMode = PickingMode.Ignore;
            play = BuildPlay(root);
            shadeTexture = Ui.ShadeTexture();
            menus = new MenuHud(root, game, portraits, shadeTexture);
            results = Box(root, "stage");
            sparring = new SparHud(root, game);
            pause = Box(root, "stage stage--pause");
            settings = new SettingsHud(root, game);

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
            GetComponent<UIDocument>().rootVisualElement?.UnregisterCallback<FocusInEvent>(OnFocus);
            Destroy(edgeTexture);
            Destroy(shadeTexture);
        }

        void Update()
        {
            if (stale || shown != (game.Screen, game.Paused, game.SettingsOpen, game.Drill)) Show();
            else if (game.Choosing) KeepFocus();
            sparring.Update();
            edgeStrength = Mathf.MoveTowards(edgeStrength, 0f, Time.deltaTime * 1.6f);
            edge.style.opacity = edgeStrength;
            if (game.Screen == TrainerScreen.Countdown) countdown.text = Mathf.CeilToInt(game.Countdown).ToString();
            if (game.Screen == TrainerScreen.Drill) UpdatePlay();
        }

        void Show()
        {
            bool playing = game.Screen == TrainerScreen.Countdown || game.Screen == TrainerScreen.Drill;
            bool newDrill = playing && shown.Item4 != game.Drill;
            bool covered = game.SettingsOpen;
            shown = (game.Screen, game.Paused, covered, game.Drill);
            lit = null;
            stale = false;

            Toggle(play, playing && !game.Paused);
            Toggle(results, game.Screen == TrainerScreen.Results);
            Toggle(pause, game.Paused && !covered);
            Toggle(countdown, game.Screen == TrainerScreen.Countdown);

            if (newDrill) ResetPlay();
            menus.Show(game.Screen, covered);
            settings.Show(covered);
            if (game.Screen == TrainerScreen.Results) FillResults();
            if (game.Paused && !covered) FillPause();
        }

        void OnFocus(FocusInEvent focus)
        {
            var element = focus.target as VisualElement;
            if (element == lit) return;
            lit = element;
            if (GameAudio.Current != null) GameAudio.Current.Tick();
        }

        /// <summary>A click beside the buttons must not leave the keyboard with nothing to move from.</summary>
        void KeepFocus()
        {
            if (lit?.panel != null && lit.panel.focusController.focusedElement == null && lit.canGrabFocus) lit.Focus();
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
            edgeStrength = clean ? 0.45f : SavedOptions.Current.FlashStrength;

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
            edgeStrength = blocked ? 0.35f : SavedOptions.Current.FlashStrength;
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

        bool settingsWereOpen;

        void FillPause()
        {
            pause.Clear();
            var slab = new Slab();
            slab.AddToClassList("pause__slab");
            pause.Add(slab);
            Ui.Heading(pause, "Paused");
            VisualElement list = Box(pause, "list");
            Button resume = Ui.Item(list, "Resume", () => game.SetPaused(false));
            Ui.Item(list, "Restart", game.Restart);
            Button options = Ui.Item(list, "Settings", () => { settingsWereOpen = true; game.OpenSettings(); });
            Ui.Item(list, "Main menu", game.OpenMenu);
            FocusSoon(settingsWereOpen ? options : resume);
            settingsWereOpen = false;
        }

        void FillResults()
        {
            results.Clear();
            DrillResult result = game.Result;
            VisualElement panel = Box(results, "result");
            VisualElement buttons = Box(results, "acts");

            if (game.Drill.IsLearn)
            {
                Ui.Heading(panel, "Lesson complete", "result__title");
                Text(panel, "You know the escapes. Now try them without hints.", "result__line");
                FocusSoon(Ui.Item(buttons, "Practice: " + Levels.All[0].Name, () => game.StartPractice(0), "act"));
                Ui.Item(buttons, "Repeat lesson", game.StartLearn, "act");
                Ui.Item(buttons, "Training", game.OpenTraining, "act");
                return;
            }

            Ui.Heading(panel, result.Passed ? "Passed" : "Not yet", "result__title" + (result.Passed ? "" : " result__title--lost"));
            Text(panel, result.Clean + " of " + result.Total + " escaped at " + Levels.All[game.LevelIndex].Name + " speed, with " + game.Partner.title
                + (game.JustUnlocked ? ". " + Levels.All[game.HighestUnlocked].Name + " speed unlocked!" : result.Passed ? "" : ". " + (Levels.CleanDodgesToPass - result.Clean) + " more to pass."), "result__line");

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

            int next = game.LevelIndex + 1;
            bool canAdvance = result.Passed && next < Levels.All.Length;
            Button first = canAdvance ? Ui.Item(buttons, "Next: " + Levels.All[next].Name, () => game.StartPractice(next), "act") : null;
            Button again = Ui.Item(buttons, "Try again", game.Restart, "act");
            Ui.Item(buttons, "Training", game.OpenTraining, "act");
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

        internal static Button Action(VisualElement parent, Action clicked, string classes)
        {
            var button = new Button(() =>
            {
                if (GameAudio.Current != null) GameAudio.Current.Select();
                clicked();
            });
            FocusOnHover(button);
            return Styled(button, parent, "button " + classes);
        }

        /// <summary>The mouse lights up the same single choice as the keyboard does.</summary>
        internal static void FocusOnHover(VisualElement element) => element.RegisterCallback<PointerMoveEvent>(_ =>
        {
            if (element.focusable && element.panel.focusController.focusedElement != element) element.Focus();
        });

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
