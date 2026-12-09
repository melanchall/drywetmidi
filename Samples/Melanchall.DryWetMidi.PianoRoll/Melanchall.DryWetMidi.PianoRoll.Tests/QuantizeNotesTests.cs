using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Tools;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class QuantizeNotesTests
{
    private static readonly ITimeSpan GridStep = new MidiTimeSpan(100);
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(QuantizeNotesTests).Assembly);

    [Fact]
    public void QuantizesUsingGridAndSettings()
    {
        var note = new Note((SevenBitNumber)60, 130, 70);
        var result = MainWindowViewModel.ProcessNotes(new[] { note }, new ProcessDataWindowResult
        {
            IsQuantizeSelected = true,
            QuantizingSettings = new QuantizingSettings
            {
                Target = QuantizerTarget.Start | QuantizerTarget.End,
                QuantizingLevel = 0.5,
                FixOppositeEnd = true
            }
        }, GridStep, TempoMap.Default);

        Assert.Same(note, Assert.Single(result));
        Assert.Equal(85, note.Time);
        Assert.Equal(115, note.Length);
    }

    [Fact]
    public void FixedEndPolicyCanSkipQuantization()
    {
        var note = new Note((SevenBitNumber)60, 10, 70);
        MainWindowViewModel.ProcessNotes(new[] { note }, new ProcessDataWindowResult
        {
            IsQuantizeSelected = true,
            QuantizingSettings = new QuantizingSettings
            {
                FixOppositeEnd = true,
                QuantizingBeyondFixedEndPolicy = QuantizingBeyondFixedEndPolicy.Skip
            }
        }, GridStep, TempoMap.Default);

        Assert.Equal(70, note.Time);
        Assert.Equal(10, note.Length);
    }

    [Fact]
    public void DialogUsesLibraryQuantizingDefaults()
    {
        var defaults = new QuantizingSettings();
        var vm = new ProcessDataWindowViewModel(TimeSpanType.Midi, GridStep);
        Assert.Equal(defaults.DistanceCalculationType, vm.QuantizeDistanceCalculationType);
        Assert.Equal(defaults.LengthType, vm.QuantizeLengthType);
        Assert.Equal((decimal)defaults.QuantizingLevel, vm.QuantizingLevel);
        Assert.Equal(defaults.Target, vm.QuantizerTarget);
        Assert.Equal(defaults.FixOppositeEnd, vm.FixOppositeEnd);
        Assert.Equal(defaults.QuantizingBeyondZeroPolicy, vm.QuantizingBeyondZeroPolicy);
        Assert.Equal(defaults.QuantizingBeyondFixedEndPolicy, vm.QuantizingBeyondFixedEndPolicy);
        Assert.False(vm.IsRandomizingEnabled);
    }

    [Fact]
    public void InvalidBoundsAreRequiredOnlyWhenRandomizingQuantizedNotes()
    {
        var vm = new ProcessDataWindowViewModel(TimeSpanType.Midi, GridStep)
        {
            IsQuantizeSelected = true,
            IsRandomizingEnabled = true,
            RandomizingLeftBound = null,
            RandomizingRightBound = null
        };
        Assert.True(vm.ConfirmSelectionCommand.CanExecute(null));
        Assert.False(vm.ValidateTimeSpans());
        Assert.True(vm.IsRandomizingLeftBoundValidationRequested);
        Assert.True(vm.IsRandomizingRightBoundValidationRequested);
        vm.RandomizingLeftBound = new MidiTimeSpan(10);
        vm.RandomizingRightBound = new MidiTimeSpan(20);
        Assert.False(vm.IsRandomizingLeftBoundValidationRequested);
        Assert.False(vm.IsRandomizingRightBoundValidationRequested);
        Assert.True(vm.ValidateTimeSpans());
        vm.RandomizingLeftBound = null;
        vm.IsRandomizingEnabled = false;
        Assert.True(vm.ValidateTimeSpans());
    }

    [Fact]
    public Task ProcessingOptionsArePeersAndMutuallyExclusive() => Session.Dispatch(() =>
    {
        var dialog = new ProcessDataWindow(TimeSpanType.Midi, GridStep);
        try
        {
            dialog.Show();
            var options = dialog.GetVisualDescendants().OfType<RadioButton>()
                .Where(button => button.GroupName == "ProcessOptions").ToArray();
            var split = Assert.Single(options, button => (string?)button.Content == "Split notes");
            var merge = Assert.Single(options, button => (string?)button.Content == "Merge notes");
            var quantize = Assert.Single(options, button => (string?)button.Content == "Quantize notes");
            var splitPanel = split.GetVisualAncestors().OfType<Border>().First();
            var mergePanel = merge.GetVisualAncestors().OfType<Border>().First();
            var quantizePanel = quantize.GetVisualAncestors().OfType<Border>().First();
            Assert.Same(splitPanel.GetVisualParent(), mergePanel.GetVisualParent());
            Assert.Same(splitPanel.GetVisualParent(), quantizePanel.GetVisualParent());

            var vm = (ProcessDataWindowViewModel)dialog.DataContext!;
            quantize.IsChecked = true;
            Assert.True(vm.IsQuantizeSelected);
            Assert.True(vm.ConfirmSelectionCommand.CanExecute(null));
            merge.IsChecked = true;
            Assert.True(vm.IsMergeSelected);
            Assert.False(vm.IsQuantizeSelected);
            split.IsChecked = true;
            Assert.True(vm.IsSplitSelected);
            Assert.False(vm.IsMergeSelected);
            quantize.IsChecked = true;
            Assert.True(vm.IsQuantizeSelected);
            Assert.False(vm.IsSplitSelected);
        }
        finally
        {
            dialog.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task OptionCardsSelectOnClickAndScrollFullyIntoView() => Session.Dispatch(() =>
    {
        var dialog = new ProcessDataWindow(TimeSpanType.Midi, GridStep) { Height = 380 };
        try
        {
            dialog.Show();
            var cards = dialog.GetVisualDescendants().OfType<Border>()
                .Where(border => border.Classes.Contains("Card")).ToArray();
            var scroll = dialog.GetVisualDescendants().OfType<ScrollViewer>().First();
            var vm = (ProcessDataWindowViewModel)dialog.DataContext!;

            var start = cards[0].TranslatePoint(new Point(5, 5), dialog)!.Value;
            dialog.MouseMove(start);
            Assert.Equal(Color.Parse("#303030"), ((ISolidColorBrush)cards[0].Background!).Color);
            dialog.MouseDown(start, MouseButton.Left);
            dialog.MouseMove(new Point(start.X, start.Y + 40), RawInputModifiers.LeftMouseButton);
            dialog.MouseUp(new Point(start.X, start.Y + 40), MouseButton.Left);
            Assert.False(vm.IsSplitSelected);
            ClickCard(dialog, cards[0]);
            Assert.True(vm.IsSplitSelected);
            dialog.UpdateLayout();

            var subCards = cards[0].GetVisualDescendants().OfType<Border>()
                .Where(border => border.Classes.Contains("SubCard")).ToArray();
            ClickCard(dialog, subCards[0]);
            Assert.True(vm.IsSplitAtDistanceSelected);
            dialog.UpdateLayout();
            Assert.Equal(Color.Parse("#5295D0"), ((ISolidColorBrush)subCards[0].BorderBrush!).Color);
            Assert.Equal(Color.Parse("#262626"), ((ISolidColorBrush)subCards[1].BorderBrush!).Color);
            ClickCard(dialog, subCards[0]);
            Assert.True(vm.IsSplitAtDistanceSelected);
            subCards[1].BringIntoView();
            dialog.UpdateLayout();
            dialog.MouseMove(subCards[1].TranslatePoint(new Point(5, 5), dialog)!.Value);
            Assert.Equal(Color.Parse("#353535"), ((ISolidColorBrush)subCards[1].Background!).Color);
            ClickCard(dialog, subCards[1]);
            Assert.True(vm.IsSplitByGridSelected);
            Assert.False(vm.IsSplitAtDistanceSelected);
            Assert.Equal(Color.Parse("#5295D0"), ((ISolidColorBrush)subCards[1].BorderBrush!).Color);
            Assert.Equal(Color.Parse("#262626"), ((ISolidColorBrush)subCards[0].BorderBrush!).Color);

            subCards[0].BringIntoView();
            dialog.UpdateLayout();
            ClickCard(dialog, subCards[0]);
            dialog.UpdateLayout();

            scroll.Offset = new Vector(0, scroll.Extent.Height);
            dialog.UpdateLayout();
            Assert.True(scroll.Offset.Y > 0);
            var bottom = cards[2].TranslatePoint(new Point(0, cards[2].Bounds.Height), scroll)!.Value.Y;
            Assert.True(bottom <= scroll.Bounds.Height, $"Last card bottom {bottom}, viewport {scroll.Bounds.Height}");
            ClickCard(dialog, cards[2]);
            Assert.True(vm.IsQuantizeSelected);
            Assert.False(vm.IsSplitSelected);
        }
        finally
        {
            dialog.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task CheckedTransportUsesBlueBorderWithoutBlueFill() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();
            var toggle = window.GetVisualDescendants().OfType<ToggleButton>()
                .Single(button => (string?)ToolTip.GetTip(button) == "Follow playhead");
            toggle.IsChecked = true;
            window.UpdateLayout();
            var presenter = toggle.GetVisualDescendants().OfType<ContentPresenter>()
                .Single(p => p.Name == "PART_ContentPresenter");
            Assert.Equal(Color.Parse("#5295D0"), ((ISolidColorBrush)presenter.BorderBrush!).Color);
            Assert.Equal(Color.Parse("#262626"), ((ISolidColorBrush)presenter.Background!).Color);
            Assert.True(presenter.BorderThickness.Left > 0);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task GenerateCardSelectsOnClick() => Session.Dispatch(() =>
    {
        var dialog = new GenerateDataWindow();
        try
        {
            dialog.Show();
            var card = dialog.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("Card"));
            ClickCard(dialog, card);
            Assert.True(((GenerateDataWindowViewModel)dialog.DataContext!).IsGenerateByScaleSelected);
            ClickCard(dialog, card);
            Assert.True(((GenerateDataWindowViewModel)dialog.DataContext!).IsGenerateByScaleSelected);
        }
        finally
        {
            dialog.Close();
        }
    }, CancellationToken.None);

    private static void ClickCard(Window window, Border card)
    {
        var point = card.TranslatePoint(new Point(5, 5), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
    }

    [Fact]
    public Task DialogReturnsAllQuantizingSettings() => Session.Dispatch(async () =>
    {
        var owner = new Window();
        var dialog = new ProcessDataWindow(TimeSpanType.Midi, GridStep);
        try
        {
            owner.Show();
            var resultTask = dialog.ShowDialog<ProcessDataWindowResult>(owner);
            var vm = (ProcessDataWindowViewModel)dialog.DataContext!;
            vm.IsQuantizeSelected = true;
            vm.QuantizeDistanceCalculationType = TimeSpanType.Musical;
            vm.QuantizeLengthType = TimeSpanType.Metric;
            vm.QuantizingLevel = 0.25m;
            vm.QuantizerTarget = QuantizerTarget.Start | QuantizerTarget.End;
            vm.FixOppositeEnd = true;
            vm.QuantizingBeyondZeroPolicy = QuantizingBeyondZeroPolicy.Skip;
            vm.QuantizingBeyondFixedEndPolicy = QuantizingBeyondFixedEndPolicy.SwapEnds;
            vm.IsRandomizingEnabled = true;
            vm.RandomizingLeftBound = new MidiTimeSpan(10);
            vm.RandomizingRightBound = new MidiTimeSpan(20);
            vm.ConfirmSelectionCommand.Execute(dialog);
            var result = await resultTask;
            Assert.True(result.IsQuantizeSelected);
            var settings = result.QuantizingSettings;
            Assert.Equal(TimeSpanType.Musical, settings.DistanceCalculationType);
            Assert.Equal(TimeSpanType.Metric, settings.LengthType);
            Assert.Equal(0.25, settings.QuantizingLevel);
            Assert.Equal(QuantizerTarget.Start | QuantizerTarget.End, settings.Target);
            Assert.True(settings.FixOppositeEnd);
            Assert.Equal(QuantizingBeyondZeroPolicy.Skip, settings.QuantizingBeyondZeroPolicy);
            Assert.Equal(QuantizingBeyondFixedEndPolicy.SwapEnds, settings.QuantizingBeyondFixedEndPolicy);
            var bounds = Assert.IsType<ConstantBounds>(settings.RandomizingSettings.Bounds);
            Assert.Equal(10, Assert.IsType<MidiTimeSpan>(bounds.LeftSize).TimeSpan);
            Assert.Equal(20, Assert.IsType<MidiTimeSpan>(bounds.RightSize).TimeSpan);
        }
        finally
        {
            dialog.Close();
            owner.Close();
        }

        return true;
    }, CancellationToken.None);
}
