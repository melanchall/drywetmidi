using Melanchall.DryWetMidi.Cli.Ui;
using Melanchall.DryWetMidi.Multimedia;
using System;
using System.CommandLine;
using System.Linq;

namespace Melanchall.DryWetMidi.Cli.Send
{
    internal static class SendCommand
    {
        public static Command Create()
        {
            var endpointOption = new Option<string>("--endpoint", "-e")
            {
                Description = "Name of the output MIDI endpoint to send data to. If not specified, the endpoint is selected interactively from the list of all output endpoints."
            };

            var command = new Command("send", @"Sends note and other events to the selected output MIDI endpoint. Data to send is entered interactively either as a note (for example, 'C4', 'C4 1/8' or 'C4 0:0:2 100' where optional second and third parts are length and velocity) or as a sequence of hex bytes (for example, '90 3C 64').")
            {
                endpointOption,
            };

            command.SetAction(parseResult => Run(parseResult.GetValue(endpointOption)));
            return command;
        }

        private static int Run(string endpointName)
        {
            UiUtilities.WriteHello();
            UiUtilities.WriteUtilityDescription(@"
The tool sends note and other events to the selected
output MIDI endpoint");

            if (!UiUtilities.CheckDevicesApiSupported())
                return 1;

            OutputEndpoint outputEndpoint;

            if (string.IsNullOrEmpty(endpointName))
            {
                UiUtilities.WriteLine("Here the list of all output MIDI endpoints in the system:");
                UiUtilities.WriteLine();

                var outputEndpoints = OutputEndpoint.GetAll();
                UiUtilities.WriteNumberedList(outputEndpoints, d => d.Name);
                UiUtilities.WriteLine();

                outputEndpoint = UiUtilities.SelectElementByNumber("Select endpoint to send data to (type number)", outputEndpoints);
                UiUtilities.WriteLine();
            }
            else
            {
                outputEndpoint = OutputEndpoint.GetAll().FirstOrDefault(e => e.Name == endpointName);
                if (outputEndpoint == null)
                {
                    Console.Error.WriteLine($"Output MIDI endpoint '{endpointName}' not found.");
                    return 1;
                }
            }

            UiUtilities.WriteLine($"Selected endpoint: {outputEndpoint.Name}");
            outputEndpoint.EventSent += OnEventSent;

            while (true)
            {
                var operations = Enum.GetValues<Operation>();
                UiUtilities.WriteNumberedList(operations, o => o.ToString());
                UiUtilities.WriteLine();

                var operation = UiUtilities.SelectElementByNumber("Select operation (type number)", operations);
                UiUtilities.WriteLine();

                if (operation == Operation.Exit)
                    break;

                while (true)
                {
                    var result = DataSender.SendData(outputEndpoint);
                    if (result == SendResult.Sent)
                        break;
                }
            }

            UiUtilities.WriteLine("Releasing the endpoint...");
            outputEndpoint.EventSent -= OnEventSent;
            outputEndpoint.Dispose();
            UiUtilities.WriteLine("Exited.");

            return 0;
        }

        private static void OnEventSent(object sender, MidiEventSentEventArgs e)
        {
            UiUtilities.WriteLine($"Event sent: {e.Event}");
        }
    }
}
