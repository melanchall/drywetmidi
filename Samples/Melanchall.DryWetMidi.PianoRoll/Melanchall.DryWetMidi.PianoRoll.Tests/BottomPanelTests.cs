using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class BottomPanelTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(BottomPanelTests).Assembly);

    private static readonly TimeSpan PlaybackWaitTimeout = TimeSpan.FromSeconds(10);

    [Fact]
    public Task AreasHaveEqualWidthsAndAreSeparatedByDividers() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();

            var bottomPanelGrid = window.FindControl<Grid>("BottomPanelGrid")!;
            var columns = bottomPanelGrid.ColumnDefinitions;

            Assert.True(columns.Count == 7, "Bottom panel must have four areas separated by three dividers.");

            var areaWidth = columns[0].ActualWidth;

            Assert.True(areaWidth > 0, "Bottom panel areas must have nonzero width.");

            foreach (var areaColumnIndex in new[] { 2, 4, 6 })
            {
                Assert.True(
                    Math.Abs(columns[areaColumnIndex].ActualWidth - areaWidth) <= 1,
                    $"Area in column {areaColumnIndex} must have the same width as the status area: {string.Join(", ", columns.Select(c => c.ActualWidth))}.");
            }

            foreach (var dividerColumnIndex in new[] { 1, 3, 5 })
            {
                var hasDivider = bottomPanelGrid.Children
                    .OfType<Border>()
                    .Any(border => Grid.GetColumn(border) == dividerColumnIndex && border.Bounds.Width > 0);

                Assert.True(hasDivider, $"Bottom panel must have a divider in column {dividerColumnIndex}.");
            }

            var statusPanel = window.FindControl<StackPanel>("MidiStatusPanel")!;
            var lastPlayedEventText = window.FindControl<TextBlock>("LastPlayedEventText")!;
            var noActiveNotesText = window.FindControl<TextBlock>("NoActiveNotesText")!;
            var activeNotesPanel = window.FindControl<StackPanel>("ActiveNotesPanel")!;

            Assert.True(Grid.GetColumn(statusPanel) == 0, "Status must be in the first area.");
            Assert.True(Grid.GetColumn(lastPlayedEventText) == 2, "Last played event must be in the second area.");
            Assert.True(Grid.GetColumn(noActiveNotesText) == 6, "Notes placeholder must be in the last area.");
            Assert.True(Grid.GetColumn(activeNotesPanel) == 6, "Active notes and chord must be in the last area.");
            Assert.True(lastPlayedEventText.Text == "No events played", "Last played event area must show a placeholder before playback.");
            Assert.True(noActiveNotesText.IsVisible, "Notes area must show a placeholder when no notes are playing.");
            Assert.False(activeNotesPanel.IsVisible, "Active notes panel must be hidden when no notes are playing.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task PlaybackShowsPlayedEventAndChordAndStopClearsThem() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            var owner = (MainWindowViewModel)window.DataContext!;
            window.Show();

            var noteNumber = (SevenBitNumber)60;
            var note = owner.CreateNoteViewModel(new Note(noteNumber, 100000, 0)
            {
                Velocity = (SevenBitNumber)100,
            });
            owner.Notes.Add(note);

            var lastPlayedEventText = window.FindControl<TextBlock>("LastPlayedEventText")!;
            var noActiveNotesText = window.FindControl<TextBlock>("NoActiveNotesText")!;
            var activeNotesPanel = window.FindControl<StackPanel>("ActiveNotesPanel")!;

            // The default output endpoint may be unusable on CI machines without audio devices.
            owner.MediaCenter.SelectedOutputEndpoint = null;
            owner.MediaCenter.SetPlaying(true);
            try
            {
                var isNotePlaying = WaitFor(() => owner.HasActiveNotes && owner.ActiveEvent is NoteOnEvent);

                Assert.True(isNotePlaying, $"Played note must be shown in the bottom panel during playback. MIDI error: {owner.MediaCenter.MidiOperationError}");
                Assert.True(owner.ActiveNotesString == "C4", $"Active notes must contain the played note, but were '{owner.ActiveNotesString}'.");
                Assert.True(lastPlayedEventText.Text != "No events played", "Last played event area must show the played event.");
                Assert.True(activeNotesPanel.IsVisible, "Active notes panel must be visible while a note is playing.");
                Assert.False(noActiveNotesText.IsVisible, "Notes placeholder must be hidden while a note is playing.");
            }
            finally
            {
                owner.MediaCenter.SetPlaying(false);
            }

            Dispatcher.UIThread.RunJobs();

            Assert.True(owner.ActiveEvent == null, "Last played event must be cleared when playback is stopped.");
            Assert.False(owner.HasActiveNotes, "Notes played by playback must be cleared when playback is stopped.");
            Assert.True(lastPlayedEventText.Text == "No events played", "Last played event area must show the placeholder after playback is stopped.");
            Assert.True(noActiveNotesText.IsVisible, "Notes placeholder must be shown after playback is stopped.");
            Assert.False(activeNotesPanel.IsVisible, "Active notes panel must be hidden after playback is stopped.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    private static bool WaitFor(Func<bool> condition)
    {
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < PlaybackWaitTimeout)
        {
            Dispatcher.UIThread.RunJobs();
            if (condition())
                return true;

            Thread.Sleep(10);
        }

        return false;
    }
}
