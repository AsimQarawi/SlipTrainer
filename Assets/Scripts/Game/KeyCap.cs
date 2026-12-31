using UnityEngine;
using UnityEngine.UIElements;

namespace SlipTrainer
{
    /// <summary>A keyboard key with a drawn arrow, so it does not depend on the font.</summary>
    public class KeyCap : VisualElement
    {
        readonly VisualElement arrow = new VisualElement();
        readonly float turn;

        public KeyCap(Dodge dodge)
        {
            turn = dodge == Dodge.SlipRight ? 0f : dodge == Dodge.RollUnder ? 90f : dodge == Dodge.SlipLeft ? 180f : 270f;
            AddToClassList("keycap");
            arrow.AddToClassList("keycap__arrow");
            arrow.generateVisualContent += DrawArrow;
            Add(arrow);
        }

        void DrawArrow(MeshGenerationContext context)
        {
            Rect area = arrow.contentRect;
            float size = Mathf.Min(area.width, area.height) * 0.5f;
            Painter2D painter = context.painter2D;
            painter.fillColor = arrow.resolvedStyle.color;
            painter.BeginPath();
            painter.MoveTo(Point(area.center, size, 0f));
            painter.LineTo(Point(area.center, size, 125f));
            painter.LineTo(Point(area.center, size, 235f));
            painter.ClosePath();
            painter.Fill();
        }

        Vector2 Point(Vector2 centre, float size, float angle)
        {
            float radians = (angle + turn) * Mathf.Deg2Rad;
            return centre + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * size;
        }
    }
}
