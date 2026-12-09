using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using System.IO;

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

                var screenshot = Environment.GetEnvironmentVariable("PIANOROLL_SCREENSHOT");
                if (!string.IsNullOrEmpty(screenshot))
                {
                    var mainWindow = (MainWindow)desktop.MainWindow;
                    var readyFile = Environment.GetEnvironmentVariable("PIANOROLL_SCREENSHOT_READY_FILE")!;
                    mainWindow.Opened += (_, _) =>
                    {
                        if (screenshot == "Main")
                            File.WriteAllText(readyFile, screenshot);
                        else
                            mainWindow.ShowScreenshotDialog(screenshot, () => File.WriteAllText(readyFile, screenshot));
                    };
                }
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}