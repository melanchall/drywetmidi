using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.VisualTree;
using Melanchall.DryWetMidi.Interaction;
using System;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll;

public partial class ProcessDataWindow : Window
{
    public ProcessDataWindow() : this(TimeSpanType.Midi, new MidiTimeSpan(120))
    {
    }

    public ProcessDataWindow(TimeSpanType lengthType, ITimeSpan gridStep)
    {
        var vm = new ProcessDataWindowViewModel(lengthType, gridStep);
        DataContext = vm;

        InitializeComponent();
        Icon = WindowIconFactory.FromResource("ProcessDataIcon");
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OptionCard_Tapped(object sender, TappedEventArgs e)
    {
        if (sender is not Border card || card.Classes.Contains("selected") ||
            e.Source is not Avalonia.Visual source ||
            source.GetSelfAndVisualAncestors().TakeWhile(v => v != card).OfType<Button>().Any())
            return;

        var option = card.GetVisualDescendants().OfType<RadioButton>().FirstOrDefault();
        if (option != null)
            option.IsChecked = true;
    }

    private async void HelpButton_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string url)
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel != null && Uri.TryCreate(url, UriKind.Absolute, out var uri))
                await topLevel.Launcher.LaunchUriAsync(uri);
        }
    }
}