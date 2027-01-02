using System;
using UnityEngine;
using UnityEngine.UIElements;
using static SlipTrainer.TrainerHud;

namespace SlipTrainer
{
    /// <summary>The sparring screens: the player's body, choosing an opponent, the bout and the decision.</summary>
    class SparHud
    {
        /// <summary>One boxer's name, health and stamina.</summary>
        class Bars
        {
            readonly Label name;
            readonly VisualElement health, stamina;

            public Bars(VisualElement parent, string side)
            {
                VisualElement box = Box(parent, "fighter " + side);
                name = Text(box, "", "fighter__name");
                health = Box(Box(box, "bar fighter__health"), "bar__fill");
                stamina = Box(Box(box, "bar fighter__stamina"), "bar__fill stamina__fill");
            }

            public void Show(string who, Fighter fighter)
            {
                name.text = who;
                health.style.width = Length.Percent(fighter.Health);
                health.EnableInClassList("bar__fill--weak", fighter.Health <= 30f);
                stamina.style.width = Length.Percent(fighter.Stamina);
            }
        }

        readonly TrainerGame game;
        readonly SparGame spar;
        readonly VisualElement setup, bout, decision, controls;
        readonly Bars me, them;
        readonly Label round, clock, score, word, big, detail;
        readonly VisualElement message;
        (TrainerScreen, bool, bool, bool) shown;
        bool drawn;

        public SparHud(VisualElement root, TrainerGame game)
        {
            this.game = game;
            spar = game.Spar;
            bout = Box(root, "play");
            bout.pickingMode = PickingMode.Ignore;
            VisualElement top = Box(bout, "bout");
            me = new Bars(top, "fighter--me");
            VisualElement middle = Box(top, "bout__middle");
            round = Text(middle, "", "bout__round");
            clock = Text(middle, "", "bout__clock");
            score = Text(middle, "", "bout__score");
            them = new Bars(top, "fighter--them");
            word = Text(bout, "", "word");
            message = Box(bout, "message");
            big = Text(message, "", "message__big");
            detail = Text(message, "", "message__detail");
            controls = Box(bout, "controls");
            ShowControls(controls);
            setup = Box(root, "stage");
            decision = Box(root, "stage");
        }

        static void ShowControls(VisualElement bar)
        {
            foreach ((string key, string use) in new[]
            {
                ("WASD", "move"), ("J", "jab"), ("K", "cross"), ("U I", "hooks"), ("O", "uppercut"), ("+ Shift", "to the body"), ("Space", "guard"), ("Arrows", "dodge")
            })
            {
                Text(bar, key, "controls__key");
                Text(bar, use, "controls__use");
            }
        }

        public void Update()
        {
            TrainerScreen screen = game.Screen;
            var now = (screen, spar.Measuring, game.SettingsOpen, game.Paused);
            if (!drawn || !now.Equals(shown))
            {
                shown = now;
                drawn = true;
                bool choosing = screen == TrainerScreen.Body || screen == TrainerScreen.Warning;
                Toggle(setup, choosing);
                Toggle(bout, screen == TrainerScreen.Sparring && !game.Paused);
                Toggle(decision, screen == TrainerScreen.Decision);
                if (screen == TrainerScreen.Body) FillBody();
                Toggle(controls, !VrRig.Active && SavedOptions.Current.KeyHints);
                if (screen == TrainerScreen.Warning) FillWarning();
                if (screen == TrainerScreen.Decision) FillDecision();
            }
            if (screen == TrainerScreen.Sparring) ShowBout();
        }

        // ---------- Before the bout ----------

        void FillBody()
        {
            setup.Clear();
            Ui.Heading(setup, spar.Measuring ? "Measuring" : "My boxer");
            VisualElement pane = Box(setup, "pane");
            if (spar.Measuring)
            {
                Text(pane, "Stand up straight and hold both arms straight out to the sides. Then pull a trigger.", "question");
                return;
            }
            ValueRow arm = null;
            var height = new ValueRow(pane, "Height", "", () => Centimetres(spar.Body.Height), step =>
            {
                spar.ChangeHeight(step / 100f);
                arm?.Refresh(); // the usual arm length follows the height until it is set
            });
            arm = new ValueRow(pane, "Arm", "Shoulder to fist", () => Centimetres(spar.Body.ArmLength), step => spar.ChangeArm(step / 100f));
            if (VrRig.CanMeasureBody) Ui.Row(pane, "Measure me", "Stand straight with your arms out", spar.StartMeasuring);
            Text(pane, "This sets how high you see, how far you reach and where opponents aim.", "note");
            Ui.Foot(setup, game.Back, ("Left / Right", "Change, or hold"));
            FocusSoon(height);
        }

        void FillWarning()
        {
            setup.Clear();
            Ui.Heading(setup, "Make space first");
            VisualElement pane = Box(setup, "pane");
            Text(pane, "You will punch and step for real. Keep clear space around you and your headset boundary on.", "question");
            Text(pane, "Left stick to walk, right stick to turn, left menu button to pause.", "tip");
            Text(pane, "Both gloves up at your face block a punch. Lower hands do not, so slip.", "note");
            VisualElement buttons = Box(setup, "acts");
            FocusSoon(Ui.Item(buttons, "I have space, start", game.AcceptWarning, "act"));
            Ui.Item(buttons, "Back", game.Back, "act");
        }

        // ---------- The bout ----------

        void ShowBout()
        {
            SparMatch match = spar.Match;
            if (match == null) return;
            me.Show("You", spar.Me);
            them.Show(spar.Rival.title, spar.Them);
            round.text = "Round " + match.Round + " of " + SparMatch.Rounds;
            float left = match.Phase == SparPhase.Ready ? match.RoundLength : match.Clock;
            int seconds = Mathf.CeilToInt(left);
            clock.text = seconds / 60 + ":" + (seconds % 60).ToString("00");
            score.text = match.Cards.Count == 0 ? "" : "Points " + Points(match);

            word.text = match.Phase == SparPhase.Fighting ? spar.Word : "";
            word.style.visibility = word.text.Length > 0 ? Visibility.Visible : Visibility.Hidden;
            word.EnableInClassList("good", spar.WordIsGood);
            word.EnableInClassList("bad", !spar.WordIsGood);

            string large = "", small = "";
            switch (match.Phase)
            {
                case SparPhase.Ready:
                    large = Mathf.CeilToInt(match.Clock).ToString();
                    small = "Get ready";
                    break;
                case SparPhase.Count:
                    large = Mathf.Max(1, match.Count).ToString();
                    small = match.PlayerDown ? (VrRig.Active ? "Pull the triggers to get up: " : "Press Space to get up: ") + match.PressesLeft : spar.Rival.title + " is down!";
                    break;
                case SparPhase.Rest:
                    large = "Rest";
                    small = "Round " + (match.Round + 1) + " in " + seconds + " s.  Last round: " + match.Cards[match.Cards.Count - 1];
                    break;
                case SparPhase.Over:
                    large = match.Ending == SparEnding.Knockout ? "Knockout!" : "Time!";
                    break;
            }
            Toggle(message, large.Length > 0);
            big.text = large;
            detail.text = small;
        }

        void FillDecision()
        {
            decision.Clear();
            SparMatch match = spar.Match;
            bool won = match.Winner == SparWinner.Player, draw = match.Winner == SparWinner.Draw;
            VisualElement panel = Box(decision, "result");
            Ui.Heading(panel, draw ? "Draw" : won ? "You win" : "You lose", "result__title" + (won || draw ? "" : " result__title--lost"));
            Text(panel, (match.Ending == SparEnding.Knockout ? "Knockout in round " + match.Round : "On points, " + Points(match)) + ", against " + spar.Rival.title, "result__line");

            VisualElement stats = Box(panel, "stats");
            Stat(stats, spar.Landed + " / " + spar.Thrown, "you landed");
            Stat(stats, spar.TheirLanded + " / " + spar.TheirThrown, "they landed");
            if (VrRig.Active) Stat(stats, spar.FastestPunch.ToString("0.0") + " m/s", "fastest punch");
            else Stat(stats, match.OpponentKnockdowns + " - " + match.PlayerKnockdowns, "knockdowns");
            for (int i = 0; i < match.Cards.Count; i++)
            {
                VisualElement line = Box(panel, "card-line");
                Text(line, "Round " + (i + 1), "punch__name");
                Text(line, match.Cards[i].ToString(), "punch__score");
            }

            VisualElement buttons = Box(decision, "acts");
            FocusSoon(Ui.Item(buttons, "Fight again", game.Restart, "act"));
            Ui.Item(buttons, "Other opponent", game.OpenOpponents, "act");
            Ui.Item(buttons, "Main menu", game.OpenMenu, "act");
        }

        static string Points(SparMatch match)
        {
            int player = 0, opponent = 0;
            foreach (ScoreCard card in match.Cards)
            {
                player += card.Player;
                opponent += card.Opponent;
            }
            return player + " - " + opponent;
        }

        public static string Centimetres(float metres) => Mathf.RoundToInt(metres * 100f) + " cm";
    }
}
