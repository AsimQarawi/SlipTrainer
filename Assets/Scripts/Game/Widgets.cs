using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using static SlipTrainer.TrainerHud;

namespace SlipTrainer
{
    /// <summary>A bar with slanted ends, in the element's text colour.</summary>
    class Slab : VisualElement
    {
        /// <summary>How far the top leans to the right, as a share of the height.</summary>
        public const float Lean = 0.14f;

        public Slab()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += context =>
            {
                Rect area = contentRect;
                float lean = area.height * Lean;
                Fill(context.painter2D, resolvedStyle.color, new Vector2(lean, 0f), new Vector2(area.width, 0f), new Vector2(area.width - lean, area.height), new Vector2(0f, area.height));
            };
        }

        public static void Fill(Painter2D painter, Color colour, params Vector2[] corners)
        {
            painter.fillColor = colour;
            painter.BeginPath();
            painter.MoveTo(corners[0]);
            for (int i = 1; i < corners.Length; i++) painter.LineTo(corners[i]);
            painter.ClosePath();
            painter.Fill();
        }
    }

    /// <summary>The blue corner, with a red edge, across the left of the versus screen.</summary>
    class BlueCorner : VisualElement
    {
        static readonly Color Blue = new Color32(31, 49, 176, 255), Red = new Color32(224, 38, 46, 255), Ink = new Color32(5, 7, 13, 255);

        public BlueCorner()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += context =>
            {
                Side(context.painter2D, Red, 26f);
                Side(context.painter2D, Ink, 8f);
                Side(context.painter2D, Blue, 0f);
            };
        }

        void Side(Painter2D painter, Color colour, float extra)
        {
            Rect area = contentRect;
            Slab.Fill(painter, colour, Vector2.zero, new Vector2(area.width * 0.55f + extra, 0f), new Vector2(area.width * 0.43f + extra, area.height), new Vector2(0f, area.height));
        }
    }

    /// <summary>A line in a menu whose value is changed with left and right, or with its two arrows.</summary>
    class ValueRow : VisualElement
    {
        readonly Action<int> change;
        readonly Func<string> text;
        readonly Func<float> share;
        readonly Label value;
        readonly VisualElement fill;

        /// <summary>"share" draws a bar from 0 to 1 next to the value.</summary>
        public ValueRow(VisualElement parent, string name, string detail, Func<string> text, Action<int> change, Func<float> share = null)
        {
            this.text = text;
            this.change = change;
            this.share = share;
            focusable = true;
            AddToClassList("row");
            Names(this, name, detail);
            VisualElement right = Box(this, "row__value");
            Arrow(right, -1);
            if (share != null) fill = Box(Box(right, "meter"), "meter__fill");
            value = Text(right, "", share != null ? "row__number" : "row__text");
            Arrow(right, 1);
            RegisterCallback<NavigationMoveEvent>(OnMove);
            RegisterCallback<NavigationSubmitEvent>(e => { if (e.target == this) Change(1); });
            FocusOnHover(this);
            parent.Add(this);
            Refresh();
        }

        public static void Names(VisualElement row, string name, string detail)
        {
            VisualElement names = Box(row, "row__names");
            names.pickingMode = PickingMode.Ignore;
            Text(names, name, "row__name");
            if (detail.Length > 0) Text(names, detail, "row__detail");
        }

        void OnMove(NavigationMoveEvent move)
        {
            bool left = move.direction == NavigationMoveEvent.Direction.Left;
            if (!left && move.direction != NavigationMoveEvent.Direction.Right) return;
            Change(left ? -1 : 1);
            move.StopPropagation();
            focusController.IgnoreEvent(move);
        }

        void Change(int step)
        {
            change(step);
            Refresh();
            if (GameAudio.Current != null) GameAudio.Current.Tick();
        }

        public void Refresh()
        {
            value.text = text();
            if (fill != null) fill.style.width = Length.Percent(share() * 100f);
        }

        void Arrow(VisualElement parent, int step)
        {
            // Holding the mouse button keeps changing the value.
            var button = new Button { focusable = VrRig.Active };
            button.clickable = new Clickable(() => Change(step), 400, 70);
            button.AddToClassList("arrow");
            button.generateVisualContent += context =>
            {
                Vector2 middle = button.contentRect.center + new Vector2(button.resolvedStyle.paddingLeft, button.resolvedStyle.paddingTop);
                Slab.Fill(context.painter2D, button.resolvedStyle.color, middle + new Vector2(8f * step, 0f), middle + new Vector2(-6f * step, 9f), middle + new Vector2(-6f * step, -9f));
            };
            parent.Add(button);
        }
    }

    /// <summary>Parts that several screens share.</summary>
    static class Ui
    {
        /// <summary>A large slanted line of a menu, which slides out in gold when it is chosen.</summary>
        public static Button Item(VisualElement parent, string text, Action clicked, string classes = "item")
        {
            Button button = Action(parent, clicked, classes + " slanted");
            button.Add(new Slab());
            button[0].AddToClassList("slab");
            Text(button, text.ToUpperInvariant(), "slanted__text").pickingMode = PickingMode.Ignore;
            return button;
        }

        public static Button Row(VisualElement parent, string name, string detail, Action clicked)
        {
            Button button = Action(parent, clicked, "row");
            ValueRow.Names(button, name, detail);
            return button;
        }

        public static Label Heading(VisualElement parent, string text, string classes = "heading") => Text(parent, text.ToUpperInvariant(), classes);

        /// <summary>The keys that work on this screen. The headset has no keys, so it gets a back button.</summary>
        public static void Foot(VisualElement parent, Action back, params (string key, string use)[] keys)
        {
            VisualElement foot = Box(parent, "foot");
            if (VrRig.Active)
            {
                if (back != null) Item(foot, "Back", back, "act");
                return;
            }
            foreach ((string key, string use) in keys)
            {
                Text(foot, key, "foot__key");
                Text(foot, use, "foot__use");
            }
            if (back == null) return;
            Button esc = Action(foot, back, "foot__back");
            esc.focusable = false; // for the mouse only; the keyboard has Esc
            Text(esc, "Esc", "foot__key");
            Text(esc, "Back", "foot__use");
        }

        /// <summary>Dark on the left, where the words are, and clear on the right.</summary>
        public static Texture2D ShadeTexture()
        {
            const int Width = 128;
            var texture = new Texture2D(Width, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < Width; x++)
                texture.SetPixel(x, 0, new Color(0.02f, 0.027f, 0.05f, 0.96f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.72f, (x + 0.5f) / Width)))));
            texture.Apply();
            return texture;
        }

        /// <summary>Windows' own sports lettering, read from the player's computer. Null where it does not exist.</summary>
        public static FontAsset Lettering()
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.WindowsEditor) return null;
            return FontAsset.CreateFontAsset("Bahnschrift", "Bold SemiCondensed") ?? FontAsset.CreateFontAsset("Bahnschrift", "Regular");
        }
    }
}
