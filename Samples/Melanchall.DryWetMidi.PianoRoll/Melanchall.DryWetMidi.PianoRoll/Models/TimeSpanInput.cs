using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Melanchall.DryWetMidi.Interaction;
using System;

namespace Melanchall.DryWetMidi.PianoRoll
{
    [PseudoClasses(":invalid")]
    public sealed class TimeSpanInput : TextBox
    {
        public static readonly StyledProperty<ITimeSpan?> ValueProperty =
            AvaloniaProperty.Register<TimeSpanInput, ITimeSpan?>(nameof(Value));

        public static readonly StyledProperty<bool> ValidationRequestedProperty =
            AvaloniaProperty.Register<TimeSpanInput, bool>(nameof(ValidationRequested));

        protected override Type StyleKeyOverride => typeof(TextBox);

        private bool _updatingValue;
        private bool _updatingText;

        public TimeSpanInput()
        {
            TextChanged += OnTextChanged;
        }

        public ITimeSpan? Value
        {
            get => GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public bool ValidationRequested
        {
            get => GetValue(ValidationRequestedProperty);
            set => SetValue(ValidationRequestedProperty, value);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == ValueProperty && !_updatingValue)
                SetText(Value?.ToString() ?? string.Empty);

            if (change.Property == ValueProperty || change.Property == ValidationRequestedProperty)
                UpdateValidationState();
        }

        private void OnTextChanged(object? sender, TextChangedEventArgs e)
        {
            if (_updatingText)
                return;

            _updatingValue = true;
            try
            {
                if (TimeSpanUtilities.TryParse(Text.AsSpan(), out var value))
                {
                    SetCurrentValue(ValueProperty, value);
                }
                else
                {
                    SetCurrentValue(ValueProperty, null);
                }
            }
            finally
            {
                _updatingValue = false;
            }

            UpdateValidationState();
        }

        private void UpdateValidationState()
        {
            PseudoClasses.Set(":invalid", ValidationRequested &&
                !TimeSpanUtilities.TryParse(Text.AsSpan(), out _));
        }

        private void SetText(string text)
        {
            if (Text == text)
                return;

            _updatingText = true;
            Text = text;
            _updatingText = false;
        }
    }
}
