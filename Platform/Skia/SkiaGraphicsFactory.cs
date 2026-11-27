/* ----- ----- ----- ----- */
// SkiaGraphicsFactory.cs
// Do not distribute or modify
// Author: DragonTaki (https://github.com/DragonTaki)
// Create Date: 2026/09/24
// Update Date: 2026/10/01
// Version: v1.1
/* ----- ----- ----- ----- */

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

using SkiaSharp;

namespace Engine.Platform.Skia
{
    /// <summary>SkiaSharp-backed <see cref="IGraphicsFactory"/> — the cross-platform backend.</summary>
    public sealed class SkiaGraphicsFactory : IGraphicsFactory
    {
        private readonly Dictionary<string, IFontFamily> _loadedFontFamilies = new();

        public IBrush CreateSolidBrush(Color color) =>
            new SkiaBrush(new SKPaint { Color = ToSKColor(color), Style = SKPaintStyle.Fill, IsAntialias = true });

        public IBrush CreateLinearGradientBrush(RectangleF bounds, Color start, Color end, GradientDirection direction)
        {
            var (p0, p1) = GradientEndpoints(bounds, direction);
            // The paint takes its own reference to the shader; release ours.
            using var shader = SKShader.CreateLinearGradient(p0, p1, new[] { ToSKColor(start), ToSKColor(end) }, null, SKShaderTileMode.Clamp);
            return new SkiaBrush(new SKPaint { Shader = shader, Style = SKPaintStyle.Fill, IsAntialias = true });
        }

        public IBrush CreateLinearGradientBrush(RectangleF bounds, GradientDirection direction, (float position, Color color)[] stops)
        {
            var (p0, p1) = GradientEndpoints(bounds, direction);
            var colors = new SKColor[stops.Length];
            var positions = new float[stops.Length];
            for (int i = 0; i < stops.Length; i++)
            {
                positions[i] = stops[i].position;
                colors[i] = ToSKColor(stops[i].color);
            }
            using var shader = SKShader.CreateLinearGradient(p0, p1, colors, positions, SKShaderTileMode.Clamp);
            return new SkiaBrush(new SKPaint { Shader = shader, Style = SKPaintStyle.Fill, IsAntialias = true });
        }

        private static (SKPoint, SKPoint) GradientEndpoints(RectangleF bounds, GradientDirection direction) =>
            direction == GradientDirection.Horizontal
                ? (new SKPoint(bounds.Left, bounds.Top), new SKPoint(bounds.Right, bounds.Top))
                : direction == GradientDirection.Diagonal
                    ? (new SKPoint(bounds.Left, bounds.Top), new SKPoint(bounds.Right, bounds.Bottom))
                    : (new SKPoint(bounds.Left, bounds.Top), new SKPoint(bounds.Left, bounds.Bottom));

        public IPen CreatePen(Color color, float width) =>
            new SkiaPen(new SKPaint { Color = ToSKColor(color), Style = SKPaintStyle.Stroke, StrokeWidth = width, IsAntialias = true });

        public void LoadFontFamily(string key, string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Font file not found: {filePath}");

            // FromFile returns null for an unreadable/unsupported file; fail here rather
            // than with a NullReferenceException at the first CreateFont.
            var typeface = SKTypeface.FromFile(filePath)
                ?? throw new InvalidDataException($"No typeface could be loaded from: {filePath}");
            _loadedFontFamilies[key] = new SkiaFontFamily(typeface);

            // Bundled fonts double as per-character fallbacks (after the system match) for
            // text in any font that lacks a glyph - e.g. NotoSerifCJKtc for CJK in a Latin font.
            SkiaFontFallback.RegisterBundledTypeface(typeface);
        }

        public IFontFamily GetLoadedFontFamily(string key)
        {
            if (!_loadedFontFamilies.TryGetValue(key, out var family))
                throw new ArgumentException($"Font key '{key}' not found. Did you call LoadFontFamily()?");

            return family;
        }

        public IFontFamily GetSystemFontFamily(string name)
        {
            try
            {
                var typeface = SKTypeface.FromFamilyName(name);

                // FromFamilyName doesn't return null for an unknown family: it returns the
                // platform's fallback typeface. Detect that by name so the "not found" path
                // (and its log line) actually runs, matching the WinForms backend, which
                // throws for unknown names.
                // (Not disposed: the fallback can be the same managed instance as
                // SKTypeface.Default, which GenericSansSerifFontFamily holds.)
                if (typeface == null || !string.Equals(typeface.FamilyName, name, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine($"System font '{name}' not found, using default system font.");
                    return GenericSansSerifFontFamily;
                }
                return new SkiaFontFamily(typeface);
            }
            catch
            {
                Console.WriteLine($"System font '{name}' not found, using default system font.");
                return GenericSansSerifFontFamily;
            }
        }

        public IFontFamily GenericSansSerifFontFamily { get; } = new SkiaFontFamily(SKTypeface.Default);

        public IFont CreateFont(IFontFamily fontFamily, float size, FontStyleFlags style = FontStyleFlags.Regular)
        {
            var typeface = ((SkiaFontFamily)fontFamily).Native;
            var font = new SKFont(typeface, size);

            // The custom-loaded font files here are single-weight, so bold/
            // italic are synthesized rather than switched to a real bold/
            // italic typeface variant.
            if ((style & FontStyleFlags.Bold) != 0) font.Embolden = true;
            // Skia's synthetic oblique leans right with a negative x-skew (-0.25 is its documented typical value).
            if ((style & FontStyleFlags.Italic) != 0) font.SkewX = -0.25f;

            return new SkiaFont(font, fontFamily, style);
        }

        public IGraphicsPath CreatePath() => new SkiaGraphicsPath(new SKPath());
        public IMatrix CreateMatrix() => new SkiaMatrix();
        public IRegion CreateRegion(IGraphicsPath path) => new SkiaRegion(new SKRegion(((SkiaGraphicsPath)path).Native));
        public IStringFormat CreateStringFormat() => new SkiaStringFormat();

        public IGraphics CreateMeasurementContext() => SkiaGraphics.CreateMeasurementContext();

        private static SKColor ToSKColor(Color c) => new SKColor(c.R, c.G, c.B, c.A);
    }
}
