using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Melanchall.DryWetMidi.Common;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed class PianoKeyboard : Control
    {
        private sealed record WhiteKeyBounds(PianoKeyViewModel Key, double Top, double Bottom);

        public static readonly StyledProperty<IReadOnlyList<PianoKeyViewModel>?> KeysProperty =
            AvaloniaProperty.Register<PianoKeyboard, IReadOnlyList<PianoKeyViewModel>?>(nameof(Keys));
        public static readonly StyledProperty<double> ZoomLevelYProperty =
            AvaloniaProperty.Register<PianoKeyboard, double>(nameof(ZoomLevelY), 1);

        private const double SharpKeyWidthRatio = 0.64;
        private const double SharpKeyVerticalMarginRatio = 0.05;

        private static readonly IBrush NaturalKeyBrush = new ImmutableSolidColorBrush(PianoRollColors.NaturalKeyColor);
        private static readonly IBrush PressedKeyBrush = new ImmutableSolidColorBrush(PianoRollColors.DryWetMidiBlueColor);
        private static readonly IPen KeyBorderPen = new ImmutablePen(Brushes.Gray, 1);
        private static readonly IPen PressedKeyBorderPen = new ImmutablePen(PianoRollColors.GetBorderBrush(PianoRollColors.DryWetMidiBlueColor), 1);

        private IPointer? _pressingPointer;

        public event EventHandler<PianoKeyEventArgs>? KeyPressed;
        public event EventHandler<PianoKeyEventArgs>? KeyReleased;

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

        public SevenBitNumber? PressedNoteNumber { get; private set; }

        static PianoKeyboard()
        {
            AffectsRender<PianoKeyboard>(KeysProperty, BoundsProperty, ZoomLevelYProperty);
        }

        public PianoKeyboard()
        {
            Height = PianoRollCoordinates.TotalRows * PianoRollCoordinates.RowHeight;
            ClipToBounds = true;
            Cursor = new Cursor(StandardCursorType.Hand);
        }

        public PianoKeyViewModel? GetKeyAt(Point point)
        {
            if (Keys == null || point.X < 0 || point.X > Bounds.Width)
                return null;

            var rowHeight = PianoRollCoordinates.RowHeight;

            if (point.X < Bounds.Width * SharpKeyWidthRatio)
            {
                var sharpKey = Keys.FirstOrDefault(key =>
                    key.IsSharp &&
                    point.Y >= key.Y + rowHeight * SharpKeyVerticalMarginRatio &&
                    point.Y <= key.Y + rowHeight * (1 - SharpKeyVerticalMarginRatio));
                if (sharpKey != null)
                    return sharpKey;
            }

            return GetWhiteKeysBounds()
                .Where(keyBounds => point.Y >= keyBounds.Top && point.Y < keyBounds.Bottom)
                .Select(keyBounds => keyBounds.Key)
                .FirstOrDefault();
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            if (Keys == null)
                return;

            var rowHeight = PianoRollCoordinates.RowHeight;
            var whiteKeysBounds = GetWhiteKeysBounds();

            foreach (var (key, top, bottom) in whiteKeysBounds)
            {
                context.DrawRectangle(NaturalKeyBrush, KeyBorderPen, new Rect(0, top, Bounds.Width, bottom - top));
            }

            // The pressed white key is drawn after the other white keys so their borders don't cover its border.
            var pressedWhiteKeyBounds = whiteKeysBounds.FirstOrDefault(keyBounds => keyBounds.Key.NoteNumber == PressedNoteNumber);
            if (pressedWhiteKeyBounds != null)
            {
                context.DrawRectangle(
                    PressedKeyBrush,
                    PressedKeyBorderPen,
                    new Rect(0, pressedWhiteKeyBounds.Top, Bounds.Width, pressedWhiteKeyBounds.Bottom - pressedWhiteKeyBounds.Top));
            }

            foreach (var key in Keys.Where(k => k.IsSharp))
            {
                var isPressed = key.NoteNumber == PressedNoteNumber;
                context.DrawRectangle(
                    isPressed ? PressedKeyBrush : Brushes.Black,
                    isPressed ? PressedKeyBorderPen : KeyBorderPen,
                    new Rect(0, key.Y + rowHeight * SharpKeyVerticalMarginRatio, Bounds.Width * SharpKeyWidthRatio, rowHeight * (1 - 2 * SharpKeyVerticalMarginRatio)));
            }

            var zoomY = double.IsFinite(ZoomLevelY) && ZoomLevelY > 0 ? ZoomLevelY : 1;
            foreach (var key in whiteKeysBounds.Select(keyBounds => keyBounds.Key).Where(k => k.Label.Length > 0))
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

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            if (_pressingPointer != null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            var key = GetKeyAt(e.GetPosition(this));
            if (key == null)
                return;

            _pressingPointer = e.Pointer;
            PressedNoteNumber = key.NoteNumber;
            InvalidateVisual();
            e.Pointer.Capture(this);
            e.Handled = true;

            KeyPressed?.Invoke(this, new PianoKeyEventArgs(key.NoteNumber));
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);

            if (!ReferenceEquals(e.Pointer, _pressingPointer))
                return;

            ReleaseKey();
            e.Handled = true;
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            ReleaseKey();
            base.OnPointerCaptureLost(e);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            ReleaseKey();
            base.OnDetachedFromVisualTree(e);
        }

        private void ReleaseKey()
        {
            if (PressedNoteNumber is not { } noteNumber)
                return;

            var pointer = _pressingPointer;
            _pressingPointer = null;
            PressedNoteNumber = null;
            InvalidateVisual();

            if (ReferenceEquals(pointer?.Captured, this))
                pointer.Capture(null);

            KeyReleased?.Invoke(this, new PianoKeyEventArgs(noteNumber));
        }

        private WhiteKeyBounds[] GetWhiteKeysBounds()
        {
            if (Keys == null)
                return Array.Empty<WhiteKeyBounds>();

            var rowHeight = PianoRollCoordinates.RowHeight;
            var whiteKeys = Keys.Where(k => !k.IsSharp).OrderBy(k => k.Y).ToArray();
            var result = new WhiteKeyBounds[whiteKeys.Length];

            for (var i = 0; i < whiteKeys.Length; i++)
            {
                var key = whiteKeys[i];
                var top = i == 0 ? 0 : (whiteKeys[i - 1].Y + key.Y + rowHeight) / 2;
                var bottom = i == whiteKeys.Length - 1 ? Height :
                    (key.Y + whiteKeys[i + 1].Y + rowHeight) / 2;
                result[i] = new WhiteKeyBounds(key, top, bottom);
            }

            return result;
        }
    }
}
