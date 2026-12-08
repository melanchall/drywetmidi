using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Melanchall.DryWetMidi.PianoRoll;

public partial class PianoRollHelpWindow : Window
{
    public PianoRollHelpWindow()
    {
        InitializeComponent();
        Icon = WindowIconFactory.FromResource("PianoRollHelpIcon");
        SectionsItemsControl.ItemsSource = PianoRollHelpContent.GetSections();
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e) => Close();
}
