using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static SlipTrainer.TrainerHud;

namespace SlipTrainer
{
    /// <summary>The settings, opened from the main menu or while a fight is paused.</summary>
    class SettingsHud
    {
        static readonly string[] Levels3 = { "Low", "Medium", "High" }, Flash = { "Off", "Low", "Full" };

        readonly TrainerGame game;
        readonly VisualElement screen;
        readonly List<Button> tabs = new List<Button>();
        VisualElement page;
        int open;

        static Options Options => SavedOptions.Current;

        public SettingsHud(VisualElement root, TrainerGame game)
        {
            this.game = game;
            screen = Box(root, "stage stage--dark");
        }

        public void Show(bool visible)
        {
            Toggle(screen, visible);
            screen.Clear();
            tabs.Clear();
            if (!visible) return;

            Ui.Heading(screen, "Settings");
            VisualElement list = Box(screen, "tabs");
            page = Box(screen, "page");
            foreach (string name in new[] { "Game", "Display", "Sound", "Controls" })
            {
                int index = tabs.Count;
                Button tab = Ui.Item(list, name, () => FocusSoon(page.Q(className: "row") ?? tabs[index]), "item tab");
                tab.RegisterCallback<FocusInEvent>(_ => Open(index));
                tabs.Add(tab);
            }
            Ui.Foot(screen, game.Back, ("Arrows", "Choose and change"));
            open = -1;
            Open(0);
            FocusSoon(tabs[0]);
        }

        void Open(int index)
        {
            if (open == index) return;
            open = index;
            for (int i = 0; i < tabs.Count; i++) tabs[i].EnableInClassList("tab--open", i == index);
            Fill();
        }

        void Fill()
        {
            page.Clear();
            if (open == 0) FillGame();
            if (open == 1) FillDisplay();
            if (open == 2) FillSound();
            if (open == 3) FillControls();
            // The way back to the list: up from the first line.
            VisualElement first = page.Q(className: "row");
            first?.RegisterCallback<NavigationMoveEvent>(move =>
            {
                if (move.direction != NavigationMoveEvent.Direction.Up) return;
                tabs[open].Focus();
                move.StopPropagation();
                first.focusController.IgnoreEvent(move);
            });
        }

        void FillGame()
        {
            new ValueRow(page, "Round length", game.Paused ? "Starts with the next fight" : "", () => Options.RoundMinutes + (Options.RoundMinutes == 1 ? " minute" : " minutes"),
                step => Options.RoundMinutes = Options.Step(Options.RoundMinutes, step, Options.ShortestRound, Options.LongestRound));
            if (!VrRig.Active)
                new ValueRow(page, "Key hints", "The list of keys along the bottom during a fight", () => Options.KeyHints ? "On" : "Off", _ => Options.KeyHints = !Options.KeyHints);
            // Levels that are being played right now cannot be taken away.
            if (!game.Paused) Ui.Row(page, "Reset progress", "Best scores and unlocked speeds", AskReset);
        }

        void AskReset()
        {
            page.Clear();
            Text(page, "Forget your best scores and lock the speeds again? This cannot be undone.", "question");
            VisualElement choices = Box(page, "acts acts--flow");
            Button keep = Ui.Item(choices, "Keep them", () => { Fill(); FocusSoon(tabs[open]); }, "act");
            Ui.Item(choices, "Reset", () =>
            {
                game.ResetProgress();
                Fill();
                Text(page, "Progress reset.", "note");
                FocusSoon(tabs[open]);
            }, "act");
            FocusSoon(keep);
        }

        void FillDisplay()
        {
            if (!VrRig.Active)
                new ValueRow(page, "Full screen", "", () => wantsFull ?? SavedOptions.FullScreen ? "On" : "Off", _ =>
                {
                    wantsFull = !(wantsFull ?? SavedOptions.FullScreen);
                    SavedOptions.FullScreen = wantsFull.Value;
                    page.schedule.Execute(() => wantsFull = null).StartingIn(500);
                });
            if (!Application.isMobilePlatform)
                new ValueRow(page, "Graphics quality", "", () => Levels3[Options.Quality], step => Options.Quality = Options.Step(Options.Quality, step, 0, Options.Qualities - 1));
            new ValueRow(page, "Hit flash", "The red flash when you get hit", () => Flash[Options.HitFlash], step => Options.HitFlash = Options.Step(Options.HitFlash, step, 0, Options.Flashes - 1));
        }

        /// <summary>The window only changes at the end of the frame, so until then this is what was asked for.</summary>
        bool? wantsFull;

        void FillSound()
        {
            Volume("Master volume", () => Options.Master, value => Options.Master = value);
            Volume("Crowd", () => Options.Crowd, value => Options.Crowd = value);
            Volume("Punches, bell and menus", () => Options.Effects, value => Options.Effects = value);
        }

        void Volume(string name, Func<int> get, Action<int> set) =>
            new ValueRow(page, name, "", () => get().ToString(), step => set(get() + step * 10), () => get() / (float)Options.Loudest);

        void FillControls()
        {
            VisualElement list = Box(page, "controls-list");
            foreach ((string use, string key) in VrRig.Active
                ? new[] { ("Punch", "Punch for real"), ("Guard", "Gloves at your face"), ("Dodge", "Move your head"), ("Walk", "Left stick"), ("Turn", "Right stick"), ("Get up", "Triggers"), ("Recentre", "B or Y"), ("Pause", "Left menu button") }
                : new[] { ("Move", "W A S D"), ("Jab", "J"), ("Cross", "K"), ("Hooks", "U, I"), ("Uppercut", "O"), ("Punch the body", "+ Shift"), ("Guard", "Space"), ("Get up", "Space"), ("Dodge", "Arrow keys"), ("Pause", "Esc") })
            {
                VisualElement line = Box(list, "control");
                Text(line, use, "control__use");
                Text(line, key, "control__key");
            }
        }
    }
}
