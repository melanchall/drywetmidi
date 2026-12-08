using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.VisualTree;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll;

public partial class GenerateDataWindow : Window
{
    public GenerateDataWindow()
    {
        var vm = new GenerateDataWindowViewModel();
        DataContext = vm;

        InitializeComponent();
        Icon = WindowIconFactory.FromResource("GenerateDataIcon");
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close(); // Closes the dialog
    }

    private void OptionCard_Tapped(object sender, TappedEventArgs e)
    {
        if (sender is Border card && !card.Classes.Contains("selected") &&
            e.Source is Avalonia.Visual source &&
            !source.GetSelfAndVisualAncestors().TakeWhile(v => v != card).OfType<Button>().Any())
            ScaleOption.IsChecked = true;
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        Close(); // Closes the dialog
    }
}