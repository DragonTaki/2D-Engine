/* ----- ----- ----- ----- */
// DesignSurface.cs
// Do not distribute or modify
// Author: DragonTaki (https://github.com/DragonTaki)
// Create Date: 2026/10/14
// Update Date: 2026/10/15
// Version: v1.1
/* ----- ----- ----- ----- */

using System;
using System.Drawing;
using Engine.Geometry;
using Engine.GraphicsUtils.GraphicsPaths;
using Engine.Mathematics;
using Engine.Platform;

namespace Engine.Styles
{
    public enum DesignShape { Rectangle, SmallRadius, MediumRadius, LargeRadius, Pill }
    public enum ColorTreatment { Solid, VerticalGradient, HorizontalGradient, Glass, Outline, Glow, TwoTone }

    public sealed class DesignSurface : IStatefulButtonDrawStyle
    {
        public DesignShape Shape { get; set; }
        public ColorTreatment Treatment { get; set; }
        public Color Accent { get; set; }
        public float FontSize { get; set; } = 17f;
        public float CornerRadius => Shape switch { DesignShape.SmallRadius => 2f, DesignShape.MediumRadius => 6f, DesignShape.LargeRadius => 12f, DesignShape.Pill => float.MaxValue, _ => 0f };
        public DesignSurface WithAccent(Color accent) => new DesignSurface { Shape = Shape, Treatment = Treatment, Accent = accent, FontSize = FontSize };
        public static Color Mix(Color a, Color b, float amount) => Color.FromArgb(a.A,
            (int)(a.R + (b.R - a.R) * amount), (int)(a.G + (b.G - a.G) * amount), (int)(a.B + (b.B - a.B) * amount));

        public IGraphicsPath CreatePath(RectangleF r)
        {
            float radius = FrameGeometry.ClampRadius(CornerRadius, r.Width, r.Height);
            if (radius > 0f)
            {
                var rounded = RoundedRectPath.Create(r.Width, r.Height, radius);
                using var matrix = GraphicsBackend.Factory.CreateMatrix();
                matrix.Translate(r.X, r.Y);
                rounded.Transform(matrix);
                return rounded;
            }
            var path = GraphicsBackend.Factory.CreatePath();
            PointF[] points = { new PointF(r.Left, r.Top), new PointF(r.Right, r.Top),
                new PointF(r.Right, r.Bottom), new PointF(r.Left, r.Bottom) };
            for (int i = 0; i < points.Length; i++)
            {
                var a = points[i]; var b = points[(i + 1) % points.Length];
                path.AddLine(a.X, a.Y, b.X, b.Y);
            }
            path.CloseFigure();
            return path;
        }

        public void Draw(IGraphics g, LayoutF bounds) => DrawSurface(g, bounds, true);
        public void Draw(IGraphics g, Vector2F position, Vector2F size) => Draw(g, new LayoutF(position, size));
        public void Draw(IGraphics g, string text, Vector2F position, Vector2F size) => Draw(g, text, new LayoutF(position, size));
        public void Draw(IGraphics g, string text, LayoutF bounds) => Draw(g, text, bounds, new ButtonVisualState(true, false, false));
        public void Draw(IGraphics g, string text, LayoutF bounds, ButtonVisualState state)
        {
            DrawSurface(g, bounds, state.Enabled, state.Hovered, state.Pressed);
            using var font = GraphicsBackend.Factory.CreateFont(GraphicsBackend.Factory.GenericSansSerifFontFamily, FontSize);
            var textColor = Treatment is ColorTreatment.Outline or ColorTreatment.Glass
                ? Mix(Accent, Color.White, 0.65f) : Color.White;
            using var brush = GraphicsBackend.Factory.CreateSolidBrush(Color.FromArgb(state.Enabled ? 255 : 100, textColor));
            ButtonText.DrawCentered(g, text, font, brush, bounds);
        }

        public void DrawSurface(IGraphics g, LayoutF bounds, bool enabled, bool hovered = false, bool pressed = false, bool active = true)
        {
            var r = bounds.Inset(Math.Min(Treatment == ColorTreatment.Glow ? 4f : 2f, Math.Min(bounds.Width, bounds.Height) / 8f)).ToRectangleF();
            if (r.Width <= 0 || r.Height <= 0) return;
            Color color = active ? Accent : Mix(Accent, Color.FromArgb(35, 40, 50), 0.75f);
            if (hovered) color = Mix(color, Color.White, 0.2f);
            if (pressed) color = Mix(color, Color.Black, 0.3f);
            Color Fade(Color value) => Color.FromArgb((int)(value.A * (enabled ? 1f : 0.4f)), value);
            using var path = CreatePath(r);
            if (Treatment == ColorTreatment.Glow)
                for (int width = 8; width >= 4; width -= 2)
                {
                    using var glow = GraphicsBackend.Factory.CreatePen(Fade(Color.FromArgb(22, color)), width);
                    g.DrawPath(glow, path);
                }
            Color fill = Treatment switch
            {
                ColorTreatment.Glass => Color.FromArgb(55, color),
                ColorTreatment.TwoTone => Mix(color, Color.Black, 0.8f),
                ColorTreatment.Outline => Color.Transparent,
                _ => Mix(color, Color.Black, 0.35f)
            };
            IBrushFactory factory = Treatment is ColorTreatment.VerticalGradient or ColorTreatment.HorizontalGradient
                ? new LinearGradientBrushFactory(Fade(Mix(color, Color.White, 0.3f)), Fade(Mix(color, Color.Black, 0.65f)), Treatment == ColorTreatment.VerticalGradient ? GradientDirection.Vertical : GradientDirection.Horizontal)
                : new SolidBrushFactory(Fade(fill));
            using var brush = factory.Create(r);
            g.FillPath(brush, path);
            using var pen = GraphicsBackend.Factory.CreatePen(Fade(Treatment == ColorTreatment.Glass ? Mix(color, Color.White, 0.7f) : color), hovered || pressed ? 2.5f : 1.5f);
            g.DrawPath(pen, path);
            if (Treatment == ColorTreatment.TwoTone)
                g.DrawLine(pen, r.Left+4f, r.Bottom-3f, r.Right-4f, r.Bottom-3f);
        }
    }
}
