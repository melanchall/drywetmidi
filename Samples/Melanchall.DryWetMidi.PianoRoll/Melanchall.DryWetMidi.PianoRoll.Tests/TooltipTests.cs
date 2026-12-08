using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Xunit;

namespace Melanchall.DryWetMidi.PianoRoll.Tests;

public class TooltipTests
{
    private static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(TooltipTests).Assembly);

    [Fact]
    public Task DialogControlsHaveDescriptiveTooltips() => Session.Dispatch(() =>
    {
        var generate = new GenerateDataWindow();
        var process = new ProcessDataWindow();
        var help = new PianoRollHelpWindow();
        try
        {
            generate.Show();
            process.Show();
            help.Show();
            foreach (var window in new Window[] { generate, process, help })
            {
                var controls = window.GetLogicalDescendants().OfType<Control>()
                    .Where(c => c is Button or ComboBox or NumericUpDown or TextBox)
                    .ToArray();
                Assert.NotEmpty(controls);
                foreach (var control in controls)
                    Assert.False(string.IsNullOrWhiteSpace(ToolTip.GetTip(control) as string),
                        $"{window.GetType().Name}: {control.GetType().Name} needs a tooltip");
            }
        }
        finally
        {
            help.Close();
            process.Close();
            generate.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task MainToolbarAndZoomControlsHaveTooltips() => Session.Dispatch(() =>
    {
        var window = new MainWindow { Width = 1400, Height = 900 };
        try
        {
            window.Show();
            var controls = window.GetLogicalDescendants().OfType<Control>()
                .Where(c => c is Button or ComboBox or NumericUpDown or Slider)
                .ToArray();
            Assert.NotEmpty(controls);
            foreach (var control in controls)
                Assert.False(string.IsNullOrWhiteSpace(ToolTip.GetTip(control) as string),
                    $"{control.GetType().Name} needs a tooltip");

            var zoomSliders = window.GetVisualDescendants().OfType<Slider>()
                .Where(s => s.Classes.Contains("Zoom")).ToArray();
            Assert.Equal(2, zoomSliders.Length);
            Assert.All(zoomSliders, slider => Assert.False(string.IsNullOrWhiteSpace(ToolTip.GetTip(slider) as string)));
            Assert.False(string.IsNullOrWhiteSpace(ToolTip.GetTip(window.FindControl<PianoRollRuler>("PianoRollRuler")!) as string));
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);
}
