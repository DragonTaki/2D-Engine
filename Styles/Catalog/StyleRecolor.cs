/* ----- ----- ----- ----- */
// StyleRecolor.cs
// Do not distribute or modify
// Author: DragonTaki (https://github.com/DragonTaki)
// Create Date: 2026/10/14
// Update Date: 2026/10/14
// Version: v1.0
/* ----- ----- ----- ----- */

using System;
using System.Drawing;
using System.Reflection;

namespace Engine.Styles.Catalog
{
    internal static class StyleRecolor
    {
        internal static object Create(object source, Color accent)
        {
            if (source == null || source is FrameStyle) return source;
            if (source is Color color)
            {
                if (color.IsEmpty || color.A == 0) return color;
                float brightness = Math.Clamp(color.GetBrightness(), 0.2f, 0.85f);
                var tinted = brightness > 0.5f ? DesignSurface.Mix(accent, Color.White, (brightness - 0.5f) * 2f)
                    : DesignSurface.Mix(accent, Color.Black, 1f - brightness * 2f);
                return Color.FromArgb(color.A, tinted);
            }
            if (source is SolidBrushFactory solid) return new SolidBrushFactory((Color)Create(solid.Color, accent));
            if (source is LinearGradientBrushFactory gradient) return new LinearGradientBrushFactory(
                (Color)Create(gradient.TopColor, accent), (Color)Create(gradient.BottomColor, accent), gradient.Direction);
            var type = source.GetType();
            if (type.Namespace != "Engine.Styles" || type.GetConstructor(Type.EmptyTypes) == null) return source;
            var clone = Activator.CreateInstance(type);
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                if (property.CanRead && property.CanWrite && property.GetIndexParameters().Length == 0)
                    property.SetValue(clone, Create(property.GetValue(source), accent));
            return clone;
        }
    }
}
