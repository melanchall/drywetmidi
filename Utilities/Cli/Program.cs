using Melanchall.DryWetMidi.Cli.CheckApi;
using Melanchall.DryWetMidi.Cli.ListEndpoints;
using Melanchall.DryWetMidi.Cli.Receive;
using Melanchall.DryWetMidi.Cli.Send;
using System.CommandLine;

namespace Melanchall.DryWetMidi.Cli
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            var rootCommand = new RootCommand("Command-line tool built on top of the DryWetMIDI library. Run 'drywetmidi <command> --help' to see the description and syntax of a command.")
            {
                CheckApiCommand.Create(),
                SendCommand.Create(),
                ReceiveCommand.Create(),
                ListEndpointsCommand.Create(),
            };

            return rootCommand.Parse(args).Invoke();
        }
    }
}
