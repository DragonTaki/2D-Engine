/* ----- ----- ----- ----- */
// WinFormsGraphicsFactory.cs
// Do not distribute or modify
// Author: DragonTaki (https://github.com/DragonTaki)
// Create Date: 2026/09/23
// Update Date: 2026/10/14
// Version: v1.1
/* ----- ----- ----- ----- */

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;

namespace Engine.Platform.WinForms
{
    /// <summary>GDI+-backed <see cref="IGraphicsFactory"/> — the WinForms platform backend.</summary>
    public sealed class WinFormsGraphicsFactory : IGraphicsFactory
    {
        // One collection per file: PrivateFontCollection.Families is sorted by
        // family name, not insertion order, so "the last family" of a shared
        // collection isn't necessarily the file just added. The collections must
        // stay alive as long as their FontFamily objects are in use.
        private readonly List<PrivateFontCollection> _loadedFontFiles = new();
        private readonly Dictionary<string, IFontFamily> _loadedFontFamilies = new();

        public IBrush CreateSolidBrush(Color color) => new WinFormsBrush(new SolidBrush(color));

        public IBrush CreateLinearGradientBrush(RectangleF bounds, Color start, Color end, GradientDirection direction)
        {
            var mode = direction == GradientDirection.Horizontal ? LinearGradientMode.Horizontal
                : direction == GradientDirection.Diagonal ? LinearGradientMode.ForwardDiagonal : LinearGradientMode.Vertical;
            return new WinFormsBrush(new LinearGradientBrush(bounds, start, end, mode));
        }

        public IBrush CreateLinearGradientBrush(RectangleF bounds, GradientDirection direction, (float position, Color color)[] stops)
        {
            var mode = direction == GradientDirection.Horizontal ? LinearGradientMode.Horizontal
                : direction == GradientDirection.Diagonal ? LinearGradientMode.ForwardDiagonal : LinearGradientMode.Vertical;
            var brush = new LinearGradientBrush(bounds, Color.Empty, Color.Empty, mode);
            brush.InterpolationColors = new ColorBlend
            {
                Positions = Array.ConvertAll(stops, s => s.position),
                Colors = Array.ConvertAll(stops, s => s.color),
            };
            return new WinFormsBrush(brush);
        }

        public IPen CreatePen(Color color, float width) => new WinFormsPen(new Pen(color, width));

        public void LoadFontFamily(string key, string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Font file not found: {filePath}");

            var collection = new PrivateFontCollection();
            collection.AddFontFile(filePath);
            if (collection.Families.Length == 0)
            {
                collection.Dispose();
                throw new InvalidDataException($"No font family could be loaded from: {filePath}");
            }

            _loadedFontFiles.Add(collection);
            _loadedFontFamilies[key] = new WinFormsFontFamily(collection.Families[0]);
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
                return new WinFormsFontFamily(new FontFamily(name));
            }
            catch
            {
                Console.WriteLine($"System font '{name}' not found, using default system font.");
                return GenericSansSerifFontFamily;
            }
        }

        public IFontFamily GenericSansSerifFontFamily { get; } = new WinFormsFontFamily(FontFamily.GenericSansSerif);

        public IFont CreateFont(IFontFamily fontFamily, float size, FontStyleFlags style = FontStyleFlags.Regular)
        {
            var nativeFamily = ((WinFormsFontFamily)fontFamily).Native;

            var nativeStyle = FontStyle.Regular;
            if ((style & FontStyleFlags.Bold) != 0) nativeStyle |= FontStyle.Bold;
            if ((style & FontStyleFlags.Italic) != 0) nativeStyle |= FontStyle.Italic;

            var nativeFont = new Font(nativeFamily, size, nativeStyle, GraphicsUnit.Pixel);
            return new WinFormsFont(nativeFont, fontFamily);
        }

        public IGraphicsPath CreatePath() => new WinFormsGraphicsPath(new GraphicsPath());
        public IMatrix CreateMatrix() => new WinFormsMatrix(new Matrix());
        public IRegion CreateRegion(IGraphicsPath path) => new WinFormsRegion(new Region(((WinFormsGraphicsPath)path).Native));
        public IStringFormat CreateStringFormat() => new WinFormsStringFormat(new StringFormat());

        public IGraphics CreateMeasurementContext() =>
            new WinFormsGraphics(Graphics.FromHwnd(IntPtr.Zero), ownsNative: true);
    }
}
