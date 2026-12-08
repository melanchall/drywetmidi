using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Tools;
using System;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public sealed partial class ProcessDataWindowViewModel : ViewModelBase
    {
        public ProcessDataWindowViewModel(TimeSpanType lengthType, ITimeSpan gridStep)
        {
            LengthType = lengthType;
            Distance = gridStep;
            Step = gridStep;
        }

        public TimeSpanType[] LengthTypes { get; } = Enum.GetValues<TimeSpanType>();

        public LengthedObjectTarget[] DistanceTargets { get; } = Enum.GetValues<LengthedObjectTarget>();

        public VelocityMergingPolicy[] VelocityMergingPolicies { get; } = Enum.GetValues<VelocityMergingPolicy>();

        public QuantizerTarget[] QuantizerTargets { get; } = { QuantizerTarget.Start, QuantizerTarget.End, QuantizerTarget.Start | QuantizerTarget.End };

        public QuantizingBeyondZeroPolicy[] QuantizingBeyondZeroPolicies { get; } = Enum.GetValues<QuantizingBeyondZeroPolicy>();

        public QuantizingBeyondFixedEndPolicy[] QuantizingBeyondFixedEndPolicies { get; } = Enum.GetValues<QuantizingBeyondFixedEndPolicy>();

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmSelectionCommand))]
        public partial bool IsSplitSelected { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmSelectionCommand))]
        public partial bool IsMergeSelected { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmSelectionCommand))]
        public partial bool IsQuantizeSelected { get; set; }

        [ObservableProperty]
        public partial TimeSpanType QuantizeDistanceCalculationType { get; set; } = new QuantizingSettings().DistanceCalculationType;

        [ObservableProperty]
        public partial TimeSpanType QuantizeLengthType { get; set; } = new QuantizingSettings().LengthType;

        [ObservableProperty]
        public partial decimal QuantizingLevel { get; set; } = (decimal)new QuantizingSettings().QuantizingLevel;

        [ObservableProperty]
        public partial QuantizerTarget QuantizerTarget { get; set; } = new QuantizingSettings().Target;

        [ObservableProperty]
        public partial bool FixOppositeEnd { get; set; } = new QuantizingSettings().FixOppositeEnd;

        [ObservableProperty]
        public partial QuantizingBeyondZeroPolicy QuantizingBeyondZeroPolicy { get; set; } = new QuantizingSettings().QuantizingBeyondZeroPolicy;

        [ObservableProperty]
        public partial QuantizingBeyondFixedEndPolicy QuantizingBeyondFixedEndPolicy { get; set; } = new QuantizingSettings().QuantizingBeyondFixedEndPolicy;

        [ObservableProperty]
        public partial bool IsRandomizingEnabled { get; set; }

        [ObservableProperty]
        public partial ITimeSpan? RandomizingLeftBound { get; set; } = new MidiTimeSpan(0);

        [ObservableProperty]
        public partial ITimeSpan? RandomizingRightBound { get; set; } = new MidiTimeSpan(0);

        [ObservableProperty]
        public partial bool IsRandomizingLeftBoundValidationRequested { get; set; }

        [ObservableProperty]
        public partial bool IsRandomizingRightBoundValidationRequested { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmSelectionCommand))]
        public partial bool IsSplitAtDistanceSelected { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmSelectionCommand))]
        public partial bool IsSplitByGridSelected { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmSelectionCommand))]
        public partial bool IsSplitByPartsNumberSelected { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmSelectionCommand))]
        public partial bool IsSplitByStepSelected { get; set; }

        [ObservableProperty]
        public partial int PartsNumber { get; set; } = 2;

        [ObservableProperty]
        public partial TimeSpanType LengthType { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmSelectionCommand))]
        public partial ITimeSpan? Step { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmSelectionCommand))]
        public partial bool SplitByRatio { get; set; }

        [ObservableProperty]
        public partial bool IsSplitByAbsoluteTimeSpanSelected { get; set; } = true;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ConfirmSelectionCommand))]
        public partial ITimeSpan? Distance { get; set; }

        [ObservableProperty]
        public partial bool IsDistanceValidationRequested { get; set; }

        [ObservableProperty]
        public partial bool IsStepValidationRequested { get; set; }

        [ObservableProperty]
        public partial bool IsToleranceValidationRequested { get; set; }

        [ObservableProperty]
        public partial ITimeSpan? Tolerance { get; set; } = new ObjectsMergingSettings().Tolerance;

        [ObservableProperty]
        public partial VelocityMergingPolicy VelocityMergingPolicy { get; set; } = new ObjectsMergingSettings().VelocityMergingPolicy;

        [ObservableProperty]
        public partial VelocityMergingPolicy OffVelocityMergingPolicy { get; set; } = new ObjectsMergingSettings().OffVelocityMergingPolicy;

        [ObservableProperty]
        public partial decimal Ratio { get; set; } = 0.5m;

        [ObservableProperty]
        public partial LengthedObjectTarget From { get; set; } = LengthedObjectTarget.Start;

        partial void OnSplitByRatioChanged(bool oldValue, bool newValue)
        {
            IsSplitByAbsoluteTimeSpanSelected = !newValue;
        }

        partial void OnIsSplitByAbsoluteTimeSpanSelectedChanged(bool oldValue, bool newValue)
        {
            if (newValue)
                SplitByRatio = false;
        }

        partial void OnDistanceChanged(ITimeSpan? oldValue, ITimeSpan? newValue)
        {
            if (newValue != null)
                IsDistanceValidationRequested = false;
        }

        partial void OnStepChanged(ITimeSpan? oldValue, ITimeSpan? newValue)
        {
            if (newValue != null)
                IsStepValidationRequested = false;
        }

        partial void OnToleranceChanged(ITimeSpan? oldValue, ITimeSpan? newValue)
        {
            if (newValue != null)
                IsToleranceValidationRequested = false;
        }

        partial void OnRandomizingLeftBoundChanged(ITimeSpan? oldValue, ITimeSpan? newValue)
        {
            if (newValue != null)
                IsRandomizingLeftBoundValidationRequested = false;
        }

        partial void OnRandomizingRightBoundChanged(ITimeSpan? oldValue, ITimeSpan? newValue)
        {
            if (newValue != null)
                IsRandomizingRightBoundValidationRequested = false;
        }

        private bool CanConfirmSelection() => IsMergeSelected || IsQuantizeSelected || (IsSplitSelected &&
            (IsSplitAtDistanceSelected || IsSplitByGridSelected || IsSplitByPartsNumberSelected || IsSplitByStepSelected));

        internal bool ValidateTimeSpans()
        {
            IsDistanceValidationRequested = false;
            IsStepValidationRequested = false;
            IsToleranceValidationRequested = false;
            IsRandomizingLeftBoundValidationRequested = false;
            IsRandomizingRightBoundValidationRequested = false;

            if (IsQuantizeSelected && IsRandomizingEnabled)
            {
                IsRandomizingLeftBoundValidationRequested = RandomizingLeftBound == null;
                IsRandomizingRightBoundValidationRequested = RandomizingRightBound == null;
                if (IsRandomizingLeftBoundValidationRequested || IsRandomizingRightBoundValidationRequested)
                    return false;
            }

            if (IsMergeSelected && Tolerance == null)
            {
                IsToleranceValidationRequested = true;
                return false;
            }

            if (IsSplitSelected && IsSplitAtDistanceSelected && !SplitByRatio && Distance == null)
            {
                IsDistanceValidationRequested = true;
                return false;
            }

            if (IsSplitSelected && IsSplitByStepSelected && Step == null)
            {
                IsStepValidationRequested = true;
                return false;
            }

            return true;
        }

        [RelayCommand(CanExecute = nameof(CanConfirmSelection))]
        private void ConfirmSelection(Window window)
        {
            if (!ValidateTimeSpans())
                return;

            var result = new ProcessDataWindowResult
            {
                IsSplitSelected = IsSplitSelected,
                IsMergeSelected = IsMergeSelected,
                IsQuantizeSelected = IsQuantizeSelected,
                QuantizingSettings = new QuantizingSettings
                {
                    DistanceCalculationType = QuantizeDistanceCalculationType,
                    LengthType = QuantizeLengthType,
                    QuantizingLevel = (double)QuantizingLevel,
                    Target = QuantizerTarget,
                    FixOppositeEnd = FixOppositeEnd,
                    QuantizingBeyondZeroPolicy = QuantizingBeyondZeroPolicy,
                    QuantizingBeyondFixedEndPolicy = QuantizingBeyondFixedEndPolicy,
                    RandomizingSettings = new RandomizingSettings
                    {
                        Bounds = IsQuantizeSelected && IsRandomizingEnabled
                            ? new ConstantBounds(RandomizingLeftBound!, RandomizingRightBound!)
                            : null
                    }
                },
                IsSplitByGridSelected = IsSplitByGridSelected,
                IsSplitByPartsNumberSelected = IsSplitByPartsNumberSelected,
                IsSplitAtDistanceSelected = IsSplitAtDistanceSelected,
                IsSplitByStepSelected = IsSplitByStepSelected,
                PartsNumber = PartsNumber,
                LengthType = LengthType,
                SplitByRatio = SplitByRatio,
                Distance = Distance,
                Step = Step,
                Ratio = (double)Ratio,
                From = From,
                Tolerance = Tolerance,
                VelocityMergingPolicy = VelocityMergingPolicy,
                OffVelocityMergingPolicy = OffVelocityMergingPolicy,
            };

            window.Close(result);
        }
    }
}
