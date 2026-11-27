/* ----- ----- ----- ----- */
// DesignStyles.cs
// Do not distribute or modify
// Author: DragonTaki (https://github.com/DragonTaki)
// Create Date: 2026/10/14
// Update Date: 2026/10/15
// Version: v1.1
/* ----- ----- ----- ----- */

using System;
using System.Drawing;
using Engine.Platform;

namespace Engine.Styles.Catalog
{
    public static class DesignStyles
    {
        public static Color DefaultAccent => Color.CornflowerBlue;
        public static readonly Color[] PreviewAccents = { Color.Firebrick, Color.Coral, Color.DarkOrange, Color.Gold,
            Color.YellowGreen, Color.MediumSeaGreen, Color.Teal, Color.DeepSkyBlue, Color.RoyalBlue,
            Color.MediumPurple, Color.DeepPink, Color.SlateGray };
        public static readonly (string Name, DesignShape Shape, ColorTreatment Treatment)[] Designs = {
            ("Square-Solid", DesignShape.Rectangle, ColorTreatment.Solid),
            ("Square-Outline", DesignShape.Rectangle, ColorTreatment.Outline),
            ("Square-VerticalGradient", DesignShape.Rectangle, ColorTreatment.VerticalGradient),
            ("Small-Solid", DesignShape.SmallRadius, ColorTreatment.Solid),
            ("Small-Glass", DesignShape.SmallRadius, ColorTreatment.Glass),
            ("Small-Outline", DesignShape.SmallRadius, ColorTreatment.Outline),
            ("Medium-Solid", DesignShape.MediumRadius, ColorTreatment.Solid),
            ("Medium-HorizontalGradient", DesignShape.MediumRadius, ColorTreatment.HorizontalGradient),
            ("Large-Solid", DesignShape.LargeRadius, ColorTreatment.Solid),
            ("Large-Glow", DesignShape.LargeRadius, ColorTreatment.Glow),
            ("Large-TwoTone", DesignShape.LargeRadius, ColorTreatment.TwoTone)
        };

        public static System.Collections.Generic.IEnumerable<(string Name, DesignShape Shape, ColorTreatment Treatment)> ForKind(ComponentKind kind)
        {
            foreach (var design in Designs) yield return design;
            if (kind is ComponentKind.Button or ComponentKind.TabBar or ComponentKind.ToggleSwitch or ComponentKind.Slider)
                yield return ("Pill-Solid", DesignShape.Pill, ColorTreatment.Solid);
        }

        internal static void Register(StyleCatalog catalog)
        {
            foreach (var kind in Enum.GetValues<ComponentKind>())
                foreach (var design in ForKind(kind))
                    catalog.RegisterAccent(kind, kind + "/" + design.Name,
                        accent => Create(kind, design.Shape, design.Treatment, accent));
        }

        public static object Create(ComponentKind kind, DesignShape shape, ColorTreatment treatment, Color accent)
        {
            DesignSurface Surface() => new DesignSurface { Shape = shape, Treatment = treatment, Accent = accent };
            var surface = Surface();
            var dark = DesignSurface.Mix(accent, Color.Black, 0.8f);
            var pale = DesignSurface.Mix(accent, Color.White, 0.7f);
            switch (kind)
            {
                case ComponentKind.Button: case ComponentKind.Frame: case ComponentKind.DialogPanel: return surface;
                case ComponentKind.Label: return new LabelStyle { BackgroundDesign = surface, TextColor = pale, FontSize = 18f,
                    FontWeight = FontStyleFlags.Regular };
                case ComponentKind.ToggleSwitch: return new ToggleSwitchStyle { TrackDesign = surface, KnobDesign = surface.WithAccent(pale),
                    TrackOnColor = accent, TrackOffColor = dark, KnobColor = pale, BorderColor = accent, KnobInset = 3f, DisabledOpacity = 0.4f };
                case ComponentKind.Checkbox: return new CheckboxStyle { BoxDesign = surface, CheckedColor = accent, UncheckedColor = dark,
                    BorderColor = accent, TextColor = pale, CheckColor = Color.White, FocusColor = pale, BoxSize = 32f };
                case ComponentKind.TextField: case ComponentKind.NumberField: return new TextFieldStyle { Box = surface,
                    FocusedBox = surface.WithAccent(pale), TextColor = pale, PlaceholderColor = accent, CaretColor = pale,
                    CaretWidth = 2f, TextInset = 20f, DisabledOpacity = 0.4f };
                case ComponentKind.Dropdown: return new DropdownStyle { Box = surface, OpenBox = surface.WithAccent(pale),
                    ListBox = new DesignSurface { Shape = shape, Treatment = ColorTreatment.TwoTone, Accent = accent },
                    TextColor = pale, SelectedTextColor = pale, HoverColor = Color.FromArgb(100, accent), ArrowColor = pale,
                    ArrowWidth = 12f, ArrowInset = 20f, TextInset = 20f, ItemHeight = 34f, MaxVisibleItems = 4,
                    ListGap = 6f, ListPadding = 14f, ScrollBarColor = accent, ScrollBarWidth = 4f, DisabledOpacity = 0.4f };
                case ComponentKind.Slider: return new SliderStyle { TrackDesign = surface.WithAccent(dark), FillDesign = surface,
                    KnobDesign = surface.WithAccent(pale), TrackColor = dark, FillColor = accent, KnobColor = pale,
                    KnobBorderColor = accent, KnobBorderWidth = 2f, TrackHeight = 28f, KnobDiameter = 30f,
                    LabelColor = pale, LabelWidth = 40f, LabelGap = 8f, DisabledOpacity = 0.4f };
                case ComponentKind.TabBar: return new TabBarStyle { TabStyle = surface.WithAccent(dark), SelectedTabStyle = surface,
                    TabGap = 4f, IndicatorColor = pale, IndicatorHeight = 3f, IndicatorInset = 16f };
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static DesignSurface SurfaceOf(object style) => style switch
        {
            DesignSurface surface => surface,
            LabelStyle label => label.BackgroundDesign,
            ToggleSwitchStyle toggle => toggle.TrackDesign,
            CheckboxStyle checkbox => checkbox.BoxDesign,
            TextFieldStyle field => field.Box as DesignSurface,
            DropdownStyle dropdown => dropdown.Box as DesignSurface,
            SliderStyle slider => slider.TrackDesign,
            TabBarStyle tabs => tabs.SelectedTabStyle as DesignSurface,
            _ => null
        };
    }
}
