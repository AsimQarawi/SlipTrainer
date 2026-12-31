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
        readonly VisualElement setup, bout, decision;
        readonly Bars me, them;
        readonly Label round, clock, score, word, big, detail;
        readonly VisualElement message;
        (TrainerScreen, BodyProfile, bool) shown;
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
            if (!VrRig.Active)
                ShowControls(Box(bout, "controls"));
            setup = Box(root, "screen");
            decision = Box(root, "screen");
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
            var now = (screen, spar.Body, spar.Measuring);
            if (!drawn || !now.Equals(shown))
            {
                bool opened = !drawn || shown.Item1 != screen || shown.Item3 != spar.Measuring;
                shown = now;
                drawn = true;
                bool choosing = screen == TrainerScreen.Body || screen == TrainerScreen.Opponents || screen == TrainerScreen.Warning;
                Toggle(setup, choosing);
                Toggle(bout, screen == TrainerScreen.Sparring);
                Toggle(decision, screen == TrainerScreen.Decision);
                if (screen == TrainerScreen.Body && opened) FillBody();
                if (screen == TrainerScreen.Body) ShowBody();
                if (screen == TrainerScreen.Opponents) FillOpponents();
                if (screen == TrainerScreen.Warning) FillWarning();
                if (screen == TrainerScreen.Decision) FillDecision();
            }
            if (screen == TrainerScreen.Sparring) ShowBout();
        }

        // ---------- Before the bout ----------

        Label heightText, armText;

        void FillBody()
        {
            setup.Clear();
            VisualElement panel = Box(setup, "dialog dialog--wide");
            if (spar.Measuring)
            {
                Text(panel, "Measuring", "dialog__title");
                Text(panel, "Stand up straight and hold both arms straight out to the sides. Then pull a trigger.", "subtitle");
                return;
            }
            Text(panel, "Your body", "dialog__title");
            Text(panel, "Used in sparring: how high you see, how far you reach and where they aim.", "subtitle");
            heightText = Measure(panel, "Height", spar.ChangeHeight);
            armText = Measure(panel, "Arm, shoulder to fist", spar.ChangeArm);
            VisualElement buttons = Box(panel, "choices choices--spaced");
            if (VrRig.CanMeasureBody) Choice(buttons, "Measure me", spar.StartMeasuring);
            FocusSoon(Choice(buttons, "Done", game.OpenMenu, true));
        }

        static Label Measure(VisualElement panel, string name, Action<float> change)
        {
            VisualElement row = Box(panel, "measure");
            Text(row, name, "measure__name");
            foreach (int step in new[] { -10, -1 }) Step(row, step, change);
            Label value = Text(row, "", "measure__value");
            foreach (int step in new[] { 1, 10 }) Step(row, step, change);
            return value;
        }

        static void Step(VisualElement row, int centimetres, Action<float> change)
        {
            Button button = Action(row, () => change(centimetres / 100f), "measure__step");
            button.text = (centimetres > 0 ? "+" : "-") + Mathf.Abs(centimetres);
        }

        void ShowBody()
        {
            if (spar.Measuring) return;
            heightText.text = Centimetres(spar.Body.Height);
            armText.text = Centimetres(spar.Body.ArmLength);
        }

        void FillOpponents()
        {
            setup.Clear();
            VisualElement panel = Box(setup, "menu");
            Text(panel, "Choose your opponent", "dialog__title");
            Text(panel, "Three rounds of 2 minutes. Win by knockout or on points.", "subtitle");
            VisualElement row = Box(panel, "levels");
            Button first = null;
            foreach (BoxerCard boxer in BoxerPage(game.Boxers, page))
            {
                Button card = Opponent(row, boxer);
                first ??= card;
            }
            VisualElement buttons = Box(panel, "choices choices--spaced");
            Choice(buttons, "Your body: " + Centimetres(spar.Body.Height) + ", arm " + Centimetres(spar.Body.ArmLength), game.OpenBody);
            if (game.Boxers.Count > BoxersPerPage) Choice(buttons, "More boxers", () => { page++; FillOpponents(); });
            Choice(buttons, "Menu", game.OpenMenu);
            FocusSoon(first);
        }

        int page;

        Button Opponent(VisualElement row, BoxerCard boxer)
        {
            Button card = Action(row, () => game.ChooseOpponent(boxer), "level");
            Text(card, boxer.title, "level__name");
            Text(card, boxer.label, "opponent__label");
            Difficulty(card, boxer.difficulty);
            Text(card, boxer.description, "opponent__text");
            return card;
        }

        void FillWarning()
        {
            setup.Clear();
            VisualElement panel = Box(setup, "dialog dialog--wide");
            Text(panel, "Make space first", "dialog__title");
            Text(panel, "You will punch and step for real. Keep clear space around you and your headset boundary on.", "subtitle");
            Text(panel, "Left stick: walk     Right stick: turn     Left menu button: pause", "tip");
            Text(panel, "Both gloves up at your face block a punch. Lower hands do not, so slip.", "note");
            FocusSoon(Choice(panel, "I have space, start", game.AcceptWarning, true));
            Choice(panel, "Back", game.OpenOpponents);
        }

        // ---------- The bout ----------

        void ShowBout()
        {
            SparMatch match = spar.Match;
            if (match == null) return;
            me.Show("You", spar.Me);
            them.Show(spar.Rival.title, spar.Them);
            round.text = "Round " + match.Round + " of " + SparMatch.Rounds;
            float left = match.Phase == SparPhase.Ready ? SparMatch.RoundSeconds : match.Clock;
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
            VisualElement panel = Box(decision, "dialog dialog--wide");
            Text(panel, "SPARRING: " + spar.Rival.title.ToUpperInvariant(), "section");
            Text(panel, draw ? "Draw" : won ? "You win!" : "You lose", "dialog__title dialog__title--result " + (won ? "good" : draw ? "" : "bad"));
            Text(panel, match.Ending == SparEnding.Knockout ? "By knockout in round " + match.Round : "On points, " + Points(match), "verdict");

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

            VisualElement buttons = Box(panel, "choices choices--spaced");
            FocusSoon(Choice(buttons, "Again", game.Restart, true));
            Choice(buttons, "Other opponent", game.OpenOpponents);
            Choice(buttons, "Menu", game.OpenMenu);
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
