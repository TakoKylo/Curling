using UnityEngine;
using UnityEngine.UIElements;

namespace Curling
{
    /// <summary>
    /// The far house from above, small at the edge of the screen: how the stones lie there, where this one is aimed,
    /// which way it will go and where it stops. Up is away from whoever throws. From the hack the house itself is
    /// only a thin stripe far away.
    /// </summary>
    internal sealed class HouseCard : VisualElement
    {
        /// <summary>Pixels for a metre, and how far it goes past the tee line and short of it.</summary>
        private const float Scale = 15f, Past = 3.9f, Short = 12.6f;
        /// <summary>A stone's size on it, a little more than it really is.</summary>
        private const float StoneSize = 5f;

        private static readonly Color Ice = new Color(0.88f, 0.93f, 0.97f, 0.72f), Line = new Color(0.10f, 0.14f, 0.20f, 0.55f);
        private static readonly Color Green = new Color32(0x00, 0x6B, 0x3A, 215), White = new Color(0.97f, 0.98f, 0.99f, 0.88f), Lime = new Color32(0x8D, 0xC6, 0x3F, 230);
        private static readonly Color Granite = new Color(0.20f, 0.21f, 0.23f), Amber = new Color(1f, 0.72f, 0.18f);

        public HouseCard()
        {
            pickingMode = PickingMode.Ignore;
            style.width = Plan.SheetWidth * Scale;
            style.height = (Past + Short) * Scale;
            generateVisualContent = Draw;
        }

        private static Color ColorOf(PlayerTeam team) => PlayerUtils.GetTeamColor(team);

        private static Vector2 On(Vector2 lies) => new Vector2((Plan.HalfSheet + lies.x) * Scale, (Past - lies.y) * Scale);
        private static Vector2 On(Vector3 at) => On(Scoring.InHouse(at, Turn.Sheet, Turn.From));

        private void Draw(MeshGenerationContext context)
        {
            var rect = context.visualElement.contentRect;
            if (rect.width <= 0f) return;
            var painter = context.painter2D;
            Sheet(painter, rect);
            foreach (var stone in StoneView.All)
                if (stone.Info.Sheet == Turn.Sheet && !stone.Info.Out && stone != Turn.Stone) Stone(painter, rect, stone, 1f);
            if (Turn.Throw != null) Broom(painter);
            if (Wire.State.Guide && Forecast.IsOn && Turn.Stone) Way(painter, rect);
            if (Turn.Runs) Stone(painter, rect, Turn.Stone, 1f);
        }

        private static void Sheet(Painter2D painter, Rect rect)
        {
            Box(painter, rect, Ice);
            var tee = On(Vector2.zero);
            Circle(painter, tee, Plan.TwelveFoot, Green);
            Circle(painter, tee, Plan.EightFoot, White);
            Circle(painter, tee, Plan.FourFoot, Lime);
            Circle(painter, tee, Plan.Button, White);
            painter.strokeColor = Line;
            painter.lineWidth = 1f;
            Stroke(painter, new Vector2(tee.x, rect.yMin), new Vector2(tee.x, rect.yMax));
            Stroke(painter, new Vector2(rect.xMin, tee.y), new Vector2(rect.xMax, tee.y));
            float back = On(new Vector2(0f, Plan.Back - Plan.Tee)).y, hog = On(new Vector2(0f, Plan.Hog - Plan.Tee)).y;
            Stroke(painter, new Vector2(rect.xMin, back), new Vector2(rect.xMax, back));
            painter.lineWidth = 3f;
            Stroke(painter, new Vector2(rect.xMin, hog), new Vector2(rect.xMax, hog));
        }

        private static void Stone(Painter2D painter, Rect rect, StoneView stone, float alpha)
        {
            var at = On(stone.Position);
            if (!rect.Contains(at)) return;
            bool counts = Wire.State.Match && Scoring.Counts(stone.Info.Id);
            if (counts) UIUtils.FillCircle(painter, at, StoneSize + 1.8f, Color.white);
            UIUtils.FillCircle(painter, at, StoneSize, Granite);
            UIUtils.FillCircle(painter, at, StoneSize - 1.5f, ColorOf(stone.Info.Team));
        }

        /// <summary>What is thrown at.</summary>
        private static void Broom(Painter2D painter)
        {
            var at = On(new Vector2(Turn.Aim, 0f));
            painter.lineCap = LineCap.Round;
            foreach (bool under in new[] { true, false })
            {
                painter.strokeColor = under ? new Color(0f, 0f, 0f, 0.6f) : Color.white;
                painter.lineWidth = under ? 4f : 2f;
                Stroke(painter, at, at + new Vector2(0f, -15f));
                Stroke(painter, at + new Vector2(-4f, 0f), at + new Vector2(4f, 0f));
            }
            painter.lineCap = LineCap.Butt;
        }

        private static void Way(Painter2D painter, Rect rect)
        {
            var color = ColorOf(Turn.Stone.Info.Team);
            painter.strokeColor = color;
            painter.lineWidth = 2f;
            var way = Forecast.Way;
            for (int i = way.Count - 1; i > 0; i -= 2)
            {
                Vector2 a = On(way[i]), b = On(way[i - 1]);
                if (rect.Contains(a) && rect.Contains(b)) Stroke(painter, a, b);
            }
            Vector2 end = On(Forecast.End), swept = On(Forecast.SweptEnd);
            if (Turn.Throw?.Stage != DeliveryStage.InHack && !Forecast.Hits && (swept - end).sqrMagnitude > 9f && Cut(rect, ref end, ref swept, out bool sweptSeen))
            {
                painter.strokeColor = Amber;
                painter.lineWidth = 2f;
                Stroke(painter, end, swept);
                if (sweptSeen) Ring(painter, swept, StoneSize, 1.5f, Amber);
            }
            end = On(Forecast.End);
            if (rect.Contains(end))
            {
                UIUtils.FillCircle(painter, end, StoneSize, new Color(color.r, color.g, color.b, 0.35f));
                Ring(painter, end, StoneSize, 2f, Color.white);
            }
            // Off the card: which way.
            else if (end.y > rect.yMax) Arrow(painter, new Vector2(Mathf.Clamp(end.x, 10f, rect.width - 10f), rect.yMax - 5f), 1f);
            else Arrow(painter, new Vector2(Mathf.Clamp(end.x, 10f, rect.width - 10f), rect.yMin + 5f), -1f);
        }

        /// <summary>The part of a line that is on the card. It goes up, more or less.</summary>
        private static bool Cut(Rect rect, ref Vector2 low, ref Vector2 high, out bool highSeen)
        {
            highSeen = rect.Contains(high);
            if (low.y <= rect.yMin || high.y >= rect.yMax) return false;
            Vector2 a = low, b = high;
            float Share(float y) => Mathf.Approximately(a.y, b.y) ? 0f : (y - a.y) / (b.y - a.y);
            if (a.y > rect.yMax) low = Vector2.Lerp(a, b, Share(rect.yMax));
            if (b.y < rect.yMin) high = Vector2.Lerp(a, b, Share(rect.yMin));
            low.x = Mathf.Clamp(low.x, rect.xMin, rect.xMax);
            high.x = Mathf.Clamp(high.x, rect.xMin, rect.xMax);
            return true;
        }

        private static void Arrow(Painter2D painter, Vector2 tip, float down)
        {
            painter.fillColor = Color.white;
            painter.BeginPath();
            painter.MoveTo(tip);
            painter.LineTo(tip + new Vector2(-6f, -8f * down));
            painter.LineTo(tip + new Vector2(6f, -8f * down));
            painter.ClosePath();
            painter.Fill();
        }

        private static void Box(Painter2D painter, Rect rect, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(rect.min);
            painter.LineTo(new Vector2(rect.xMax, rect.yMin));
            painter.LineTo(rect.max);
            painter.LineTo(new Vector2(rect.xMin, rect.yMax));
            painter.ClosePath();
            painter.Fill();
        }

        private static void Circle(Painter2D painter, Vector2 middle, float metres, Color color) => UIUtils.FillCircle(painter, middle, metres * Scale, color);

        private static void Ring(Painter2D painter, Vector2 middle, float radius, float width, Color color)
        {
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            painter.Arc(middle, radius, new Angle(0f, AngleUnit.Degree), new Angle(360f, AngleUnit.Degree));
            painter.Stroke();
        }

        private static void Stroke(Painter2D painter, Vector2 from, Vector2 to)
        {
            painter.BeginPath();
            painter.MoveTo(from);
            painter.LineTo(to);
            painter.Stroke();
        }
    }
}
