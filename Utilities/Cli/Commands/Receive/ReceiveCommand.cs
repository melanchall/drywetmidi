using Melanchall.DryWetMidi.Cli.Ui;
using Melanchall.DryWetMidi.Multimedia;
using System;
using System.Collections.Generic;
using System.CommandLine;
using System.Linq;

namespace Melanchall.DryWetMidi.Cli.Receive
{
    internal static class ReceiveCommand
    {
        private const string AllDevicesName = "ALL DEVICES";

        private static bool _listenToAllEndpoints = false;

        public static Command Create()
        {
            var endpointOption = new Option<string>("--endpoint", "-e")
            {
                Description = "Name of the input MIDI endpoint to listen data from. If neither this option nor --all is specified, the endpoint is selected interactively from the list of all input endpoints."
            };

            var allOption = new Option<bool>("--all", "-a")
            {
                Description = "Listen data from all input MIDI endpoints in the system."
            };

            var command = new Command("receive", "Listens for incoming MIDI data from the selected input MIDI endpoint (or all of them) and immediately prints the data. Press Esc to stop listening.")
            {
                endpointOption,
                allOption,
            };

            command.Validators.Add(result =>
            {
                if (result.GetValue(allOption) && !string.IsNullOrEmpty(result.GetValue(endpointOption)))
                    result.AddError("Options --endpoint and --all cannot be used together.");
            });

            command.SetAction(parseResult => Run(
                parseResult.GetValue(endpointOption),
                parseResult.GetValue(allOption)));

            return command;
        }

        private static int Run(string endpointName, bool all)
        {
            UiUtilities.WriteHello();
            UiUtilities.WriteUtilityDescription(@"
The tool listens for incoming MIDI data from the selected
input MIDI endpoint and immediately prints the data");

            if (!UiUtilities.CheckDevicesApiSupported())
                return 1;

            var inputEndpoints = InputEndpoint.GetAll().Concat(new InputEndpoint[] { null }).ToArray();
            InputEndpoint inputEndpoint = null;

            if (!string.IsNullOrEmpty(endpointName))
            {
                inputEndpoint = inputEndpoints.FirstOrDefault(e => e?.Name == endpointName);
                if (inputEndpoint == null)
                {
                    Console.Error.WriteLine($"Input MIDI endpoint '{endpointName}' not found.");
                    return 1;
                }
            }
            else if (!all)
            {
                UiUtilities.WriteLine("Here the list of all input MIDI endpoints in the system:");
                UiUtilities.WriteLine();

                UiUtilities.WriteNumberedList(inputEndpoints, d => d?.Name ?? AllDevicesName);
                UiUtilities.WriteLine();

                inputEndpoint = UiUtilities.SelectElementByNumber("Select endpoint to listen data from (type number)", inputEndpoints);
                UiUtilities.WriteLine();
            }

            _listenToAllEndpoints = inputEndpoint == null;

            UiUtilities.WriteLine($"Selected endpoint: {inputEndpoint?.Name ?? AllDevicesName}");
            UiUtilities.WriteLine("Starting listening MIDI data...");

            if (_listenToAllEndpoints)
                StartEventsListeningOnAllEndpoints(inputEndpoints);
            else
                StartEventsListeningOnSpecificEndpoint(inputEndpoint);

            UiUtilities.WriteLine("Listening... Press Esc to stop the utility");
            UiUtilities.WriteLine();

            UiUtilities.WaitForOneOfKeys(ConsoleKey.Escape);

            UiUtilities.WriteLine("Releasing the device...");

            if (_listenToAllEndpoints)
                StopEventsListeningOnAllEndpoints(inputEndpoints);
            else
                StopEventsListeningOnSpecificEndpoint(inputEndpoint);

            UiUtilities.WriteLine("Exited.");

            return 0;
        }

        private static void StartEventsListeningOnSpecificEndpoint(InputEndpoint inputEndpoint)
        {
            inputEndpoint.EventReceived += OnEventReceived;
            inputEndpoint.StartEventsListening();
        }

        private static void StopEventsListeningOnSpecificEndpoint(InputEndpoint inputEndpoint)
        {
            inputEndpoint.EventReceived -= OnEventReceived;
            inputEndpoint.Dispose();
        }

        private static void StartEventsListeningOnAllEndpoints(ICollection<InputEndpoint> inputEndpoints)
        {
            foreach (var inputEndpoint in inputEndpoints)
            {
                if (inputEndpoint == null)
                    continue;

                StartEventsListeningOnSpecificEndpoint(inputEndpoint);
            }
        }

        private static void StopEventsListeningOnAllEndpoints(ICollection<InputEndpoint> inputEndpoints)
        {
            foreach (var inputEndpoint in inputEndpoints)
            {
                if (inputEndpoint == null)
                    continue;

                StopEventsListeningOnSpecificEndpoint(inputEndpoint);
            }
        }

        private static void OnEventReceived(object sender, MidiEventReceivedEventArgs e)
        {
            var endpointName = _listenToAllEndpoints ? $"{((InputEndpoint)sender).Name}: " : string.Empty;
            UiUtilities.WriteLine($"{endpointName}{e.Event}");
        }
    }
}
