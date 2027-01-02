using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static SlipTrainer.TrainerHud;

namespace SlipTrainer
{
    /// <summary>The start screen, the main menu, training, choosing an opponent and the versus screen.</summary>
    class MenuHud
    {
        readonly TrainerGame game;
        readonly Portraits portraits;
        readonly VisualElement screen, shade;
        int chosenLine;
        int page;

        public MenuHud(VisualElement root, TrainerGame game, Portraits portraits, Texture2D shadeTexture)
        {
            this.game = game;
            this.portraits = portraits;
            shade = Box(root, "shade");
            shade.pickingMode = PickingMode.Ignore;
            shade.style.backgroundImage = shadeTexture;
            screen = Box(root, "stage");
        }

        public void Show(TrainerScreen now, bool covered)
        {
            screen.Clear();
            bool mine = now == TrainerScreen.Title || now == TrainerScreen.Menu || now == TrainerScreen.Training || now == TrainerScreen.Opponents || now == TrainerScreen.Versus;
            Toggle(screen, mine && !covered);
            Toggle(shade, !covered && now != TrainerScreen.Title && now != TrainerScreen.Versus && game.Choosing && !game.Paused);
            if (!mine || covered) return;
            if (now == TrainerScreen.Title) FillTitle();
            if (now == TrainerScreen.Menu) FillMenu();
            if (now == TrainerScreen.Training) FillTraining();
            if (now == TrainerScreen.Opponents) FillOpponents();
            if (now == TrainerScreen.Versus) FillVersus();
        }

        const string Logo = "SLIP <color=#FFC83D>TRAINER</color>";

        void FillTitle()
        {
            chosenLine = 0;
            Button all = Action(screen, game.OpenMenu, "whole");
            Text(all, Logo, "logo").pickingMode = PickingMode.Ignore;
            Label press = Text(all, VrRig.Active ? "Pull a trigger to start" : "Press any key", "press");
            press.pickingMode = PickingMode.Ignore;
            press.schedule.Execute(() => press.ToggleInClassList("press--dim")).Every(900);
            FocusSoon(all);
        }

        void FillMenu()
        {
            Text(screen, Logo, "logo--small");
            AddBody(game.Chosen);
            VisualElement list = Box(screen, "list");
            Label what = Text(screen, "", "what");
            var lines = new List<Button>();

            void Line(string name, string about, Action open)
            {
                int index = lines.Count;
                Button line = Ui.Item(list, name, () => { chosenLine = index; open(); });
                line.RegisterCallback<FocusInEvent>(_ => what.text = about);
                lines.Add(line);
            }
            Line("Fight", "A full bout. Punch, move and stay on your feet.", game.OpenOpponents);
            Line("Training", game.LessonDone ? "Learn the punches and train your reactions." : "New here? Start with this.", game.OpenTraining);
            Line("My boxer", "Your height and reach.", game.OpenBody);
            Line("Settings", "Game, display, sound and controls.", game.OpenSettings);
            Line("Quit", "Close the game.", Application.Quit);

            Ui.Foot(screen, null, ("Up / Down", "Choose"), ("Enter", "Select"));
            FocusSoon(lines[chosenLine]);
        }

        // ---------- Training ----------

        void FillTraining()
        {
            Ui.Heading(screen, "Training");
            VisualElement picture = AddBody(game.Partner);
            VisualElement pane = Box(screen, "pane");

            Button learn = Ui.Row(pane, "Learn the punches", "Slow motion. Each punch waits for your escape.", game.StartLearn);
            Text(learn, game.LessonDone ? "Done" : "Start here", game.LessonDone ? "tag tag--quiet" : "tag");
            new ValueRow(pane, "Train with", "", () => game.Partner.title, step =>
            {
                int at = 0;
                for (int i = 0; i < game.Boxers.Count; i++) if (game.Boxers[i] == game.Partner) at = i;
                game.ChoosePartner(game.Boxers[Options.Step(at, step, 0, game.Boxers.Count - 1)]);
                ShowBody(picture, game.Partner);
            });

            Text(pane, "Practice speed: the time you have to react", "section");
            VisualElement row = Box(pane, "levels");
            for (int i = 0; i < Levels.All.Length; i++) AddLevel(row, i);
            Text(pane, "Escape " + Levels.CleanDodgesToPass + " of " + Levels.PunchesPerRound + " punches to unlock the next speed.", "note");

            Ui.Foot(screen, game.Back, ("Arrows", "Choose"), ("Enter", "Start"));
            FocusSoon(game.LessonDone ? row[game.HighestUnlocked] : learn);
        }

        void AddLevel(VisualElement row, int index)
        {
            Level level = Levels.All[index];
            bool open = index <= game.HighestUnlocked;
            int best = game.BestScore(index);
            Button card = Action(row, () => game.StartPractice(index), "level");
            card.SetEnabled(open);
            Text(card, level.Name, "level__name");
            Text(card, level.ReactionWindow.ToString("0.0#") + " s", "level__speed");
            Text(card, !open ? "Locked" : best > 0 ? "Best " + best + " / " + Levels.PunchesPerRound : "Not played yet", "level__best");
        }

        // ---------- Fight ----------

        const int TilesPerPage = 6;

        void FillOpponents()
        {
            Ui.Heading(screen, "Choose your opponent", "heading heading--small");
            VisualElement picture = AddBody(game.Chosen);
            VisualElement about = Box(screen, "about");
            VisualElement row = Box(screen, "roster");

            int pages = (game.Boxers.Count + TilesPerPage - 1) / TilesPerPage;
            int first = page % pages * TilesPerPage, end = Mathf.Min(first + TilesPerPage, game.Boxers.Count);
            Button focus = null;
            for (int i = first; i < end; i++)
            {
                BoxerCard boxer = game.Boxers[i];
                Button tile = Action(row, () => game.ChooseOpponent(boxer), "tile");
                VisualElement face = Box(tile, "tile__face");
                face.pickingMode = PickingMode.Ignore;
                face.style.backgroundImage = Background.FromRenderTexture(portraits.Face(boxer));
                Text(tile, boxer.title, "tile__name").pickingMode = PickingMode.Ignore;
                tile.RegisterCallback<FocusInEvent>(_ =>
                {
                    game.LookAt(boxer);
                    ShowAbout(about, boxer);
                    ShowBody(picture, boxer);
                });
                if (focus == null || boxer == game.Chosen) focus = tile;
            }
            if (pages > 1)
            {
                Button more = Action(row, () => { page++; Show(TrainerScreen.Opponents, false); }, "tile tile--more");
                Text(more, "More", "tile__more").pickingMode = PickingMode.Ignore;
            }

            Ui.Foot(screen, game.Back, ("Left / Right", "Choose"), ("Enter", "Fight"));
            FocusSoon(focus);
        }

        static void ShowAbout(VisualElement about, BoxerCard boxer)
        {
            about.Clear();
            Ui.Heading(about, boxer.title, "about__name");
            Text(about, boxer.label, "about__label");
            VisualElement hard = Box(about, "hard");
            for (int i = 1; i <= 5; i++)
            {
                var step = new Slab();
                step.AddToClassList("hard__step");
                step.EnableInClassList("hard__step--on", i <= boxer.difficulty);
                hard.Add(step);
            }
            Text(hard, "difficulty", "hard__text");
            Text(about, boxer.description, "about__text");
        }

        void FillVersus()
        {
            Button all = Action(screen, game.SkipVersus, "whole");
            ShowBody(Box(all, "body body--versus"), game.Chosen);
            var blue = new BlueCorner();
            blue.AddToClassList("corner");
            all.Add(blue);
            VisualElement words = Box(all, "corner");
            BodyProfile body = game.Spar.Body;
            Text(words, "YOU", "versus__you");
            Text(words, SparHud.Centimetres(body.Height) + " tall\n" + SparHud.Centimetres(body.ArmLength) + " reach", "versus__facts");
            int minutes = SavedOptions.Current.RoundMinutes;
            Text(words, SparMatch.Rounds + " rounds of " + minutes + (minutes == 1 ? " minute" : " minutes"), "versus__rounds");
            Text(words, "VS", "versus__vs");
            Text(words, game.Chosen.title.ToUpperInvariant(), "versus__them");
            words.Query().ForEach(e => e.pickingMode = PickingMode.Ignore);
            FocusSoon(all);
        }

        // ---------- The boxer, for the headset ----------

        /// <summary>On a screen the real boxer stands behind the menu. The headset shows their picture instead.</summary>
        VisualElement AddBody(BoxerCard boxer)
        {
            VisualElement picture = Box(screen, "body");
            picture.pickingMode = PickingMode.Ignore;
            ShowBody(picture, boxer);
            return picture;
        }

        void ShowBody(VisualElement picture, BoxerCard boxer)
        {
            RenderTexture body = portraits.Body(boxer);
            Toggle(picture, body != null);
            if (body != null) picture.style.backgroundImage = Background.FromRenderTexture(body);
        }
    }
}
