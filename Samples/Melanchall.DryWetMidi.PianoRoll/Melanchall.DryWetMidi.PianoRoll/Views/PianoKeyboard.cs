using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class PianoKeyboard : Control
    {
        public static readonly StyledProperty<IReadOnlyList<PianoKeyViewModel>?> KeysProperty =
            AvaloniaProperty.Register<PianoKeyboard, IReadOnlyList<PianoKeyViewModel>?>(nameof(Keys));
        public static readonly StyledProperty<double> ZoomLevelYProperty =
            AvaloniaProperty.Register<PianoKeyboard, double>(nameof(ZoomLevelY), 1);

        public double ZoomLevelY
        {
            get => GetValue(ZoomLevelYProperty);
            set => SetValue(ZoomLevelYProperty, value);
        }

        public IReadOnlyList<PianoKeyViewModel>? Keys
        {
            get => GetValue(KeysProperty);
            set => SetValue(KeysProperty, value);
        }

        static PianoKeyboard()
        {
            AffectsRender<PianoKeyboard>(KeysProperty, BoundsProperty, ZoomLevelYProperty);
        }

        public PianoKeyboard()
        {
            Height = PianoRollCoordinates.TotalRows * PianoRollCoordinates.RowHeight;
            ClipToBounds = true;
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            if (Keys == null)
                return;

            var rowHeight = PianoRollCoordinates.RowHeight;
            var whiteKeys = Keys.Where(k => !k.IsSharp).OrderBy(k => k.Y).ToArray();
            var border = new Pen(Brushes.Gray, 1);
            for (var i = 0; i < whiteKeys.Length; i++)
            {
                var key = whiteKeys[i];
                var top = i == 0 ? 0 : (whiteKeys[i - 1].Y + key.Y + rowHeight) / 2;
                var bottom = i == whiteKeys.Length - 1 ? Height :
                    (key.Y + whiteKeys[i + 1].Y + rowHeight) / 2;
                context.DrawRectangle(Brushes.White, border, new Rect(0, top, Bounds.Width, bottom - top));
            }

            foreach (var key in Keys.Where(k => k.IsSharp))
                context.DrawRectangle(Brushes.Black, border,
                    new Rect(0, key.Y + rowHeight * 0.05, Bounds.Width * 0.64, rowHeight * 0.9));

            var zoomY = double.IsFinite(ZoomLevelY) && ZoomLevelY > 0 ? ZoomLevelY : 1;
            foreach (var key in whiteKeys.Where(k => k.Label.Length > 0))
            {
                var text = new FormattedText(key.Label, CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, new Typeface(FontFamily.Default), 12, Brushes.Black);
                var labelScale = Math.Min(1, rowHeight * zoomY * 0.98 / text.Height);
                using (context.PushTransform(Matrix.CreateScale(labelScale, labelScale / zoomY)))
                {
                    context.DrawText(text, new Point(Math.Max(0, (Bounds.Width - 8) / labelScale - text.Width),
                        (key.Y + rowHeight / 2) * zoomY / labelScale - text.Height / 2));
                }
            }
        }
    }
}
