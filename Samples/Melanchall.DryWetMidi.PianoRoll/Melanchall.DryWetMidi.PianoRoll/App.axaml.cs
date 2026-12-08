using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Melanchall.DryWetMidi.PianoRoll
{
    public partial class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new MainWindow
                {
                    //DataContext = new MainWindowViewModel(),
                };

                if (Environment.GetEnvironmentVariable("PIANOROLL_MAXIMIZE_WINDOW") == "1")
                    desktop.MainWindow.WindowState = WindowState.Maximized;
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}