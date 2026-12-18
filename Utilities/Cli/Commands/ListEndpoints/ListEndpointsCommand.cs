using Melanchall.DryWetMidi.Cli.Ui;
using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Multimedia;
using System;
using System.Collections.Generic;
using System.CommandLine;
using System.Linq;
using System.Text;

namespace Melanchall.DryWetMidi.Cli.ListEndpoints
{
    internal static class ListEndpointsCommand
    {
        private const string AddedEndpointMarker = "+";
        private const string RemovedEndpointMarker = "-";

        private static readonly object _lockObject = new();
        private static readonly EndpointsTree _endpointsTree = new();

        private static string _lastChangeDescription;
        private static int _renderedLinesCount;
        private static bool _isWatchingStopped;

        public static Command Create()
        {
            var command = new Command("list-endpoints", "Shows the tree of input and output MIDI endpoints grouped by devices. The tree is updated when endpoints are added to or removed from the system. Press Esc to exit.");

            command.SetAction(parseResult => Run());
            return command;
        }

        private static int Run()
        {
            UiUtilities.WriteHello();
            UiUtilities.WriteUtilityDescription(@"
The tool shows the tree of input and output MIDI endpoints
grouped by devices and updates it on endpoints changes");

            if (!UiUtilities.CheckDevicesApiSupported())
                return 1;

            if (!Console.IsOutputRedirected)
                Console.OutputEncoding = Encoding.UTF8;

            var isEndpointsWatcherApiAvailable = LibraryConfiguration.IsEndpointsWatcherApiAvailable();
            if (isEndpointsWatcherApiAvailable)
            {
                EndpointsWatcher.Instance.EndpointAdded += OnEndpointAdded;
                EndpointsWatcher.Instance.EndpointRemoved += OnEndpointRemoved;
            }

            lock (_lockObject)
            {
                AddEndpoints(InputEndpoint.GetAll());
                AddEndpoints(OutputEndpoint.GetAll());

                if (!isEndpointsWatcherApiAvailable)
                {
                    UiUtilities.WriteLine("Endpoints watcher API is not available, so the tree won't be updated.");
                    UiUtilities.WriteLine();
                    RenderTree();
                    return 0;
                }

                UiUtilities.WriteLine("Watching for endpoints changes... Press Esc to exit");
                UiUtilities.WriteLine();
                RenderTree();
            }

            UiUtilities.WaitForOneOfKeys(ConsoleKey.Escape);

            lock (_lockObject)
            {
                _isWatchingStopped = true;
                EndpointsWatcher.Instance.EndpointAdded -= OnEndpointAdded;
                EndpointsWatcher.Instance.EndpointRemoved -= OnEndpointRemoved;
            }

            UiUtilities.WriteLine();
            UiUtilities.WriteLine("Exited.");

            return 0;
        }

        private static void AddEndpoints(IEnumerable<MidiEndpoint> endpoints)
        {
            foreach (var endpoint in endpoints)
            {
                using (endpoint)
                {
                    _endpointsTree.Add(EndpointDescription.Create(endpoint, GetDeviceInformation(endpoint)));
                }
            }
        }

        private static void OnEndpointAdded(object sender, EndpointAddedRemovedEventArgs e)
        {
            using var endpoint = e.Endpoint;
            var endpointDescription = EndpointDescription.Create(endpoint, GetDeviceInformation(endpoint));

            lock (_lockObject)
            {
                if (_isWatchingStopped || !_endpointsTree.Add(endpointDescription))
                    return;

                _lastChangeDescription = GetChangeDescription(AddedEndpointMarker, endpointDescription);
                RenderTree();
            }
        }

        private static void OnEndpointRemoved(object sender, EndpointAddedRemovedEventArgs e)
        {
            using var endpoint = e.Endpoint;
            var endpointType = endpoint is InputEndpoint
                ? EndpointType.Input
                : EndpointType.Output;

            lock (_lockObject)
            {
                if (_isWatchingStopped)
                    return;

                var endpointDescription = _endpointsTree.Remove(endpointType, endpoint.Id);
                if (endpointDescription == null)
                    return;

                _lastChangeDescription = GetChangeDescription(RemovedEndpointMarker, endpointDescription);
                RenderTree();
            }
        }

        private static DeviceInformation GetDeviceInformation(MidiEndpoint endpoint)
        {
            try
            {
                return endpoint.GetDeviceInformation();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string GetChangeDescription(string changeMarker, EndpointDescription endpointDescription)
        {
            var deviceName = endpointDescription.DeviceInformation?.Name;
            var devicePart = string.IsNullOrEmpty(deviceName) ? string.Empty : $" ({deviceName})";

            return $"Last change: {DateTime.Now:HH:mm:ss} {changeMarker} {endpointDescription.Label}{devicePart}";
        }

        private static void RenderTree()
        {
            var lines = _endpointsTree.GetLines().ToList();

            if (_lastChangeDescription != null)
            {
                lines.Add(string.Empty);
                lines.Add(_lastChangeDescription);
            }

            if (Console.IsOutputRedirected)
            {
                WriteLines(lines);
                Console.WriteLine();
                return;
            }

            var lineWidth = Math.Max(1, Console.BufferWidth - 1);
            var top = Math.Max(0, Console.CursorTop - _renderedLinesCount);
            Console.SetCursorPosition(0, top);

            foreach (var line in lines)
            {
                var visibleLine = line.Length > lineWidth ? line.Substring(0, lineWidth) : line;
                Console.WriteLine(visibleLine.PadRight(lineWidth));
            }

            var staleLinesCount = _renderedLinesCount - lines.Count;

            for (var i = 0; i < staleLinesCount; i++)
            {
                Console.WriteLine(new string(' ', lineWidth));
            }

            if (staleLinesCount > 0)
                Console.SetCursorPosition(0, Console.CursorTop - staleLinesCount);

            _renderedLinesCount = lines.Count;
        }

        private static void WriteLines(IEnumerable<string> lines)
        {
            foreach (var line in lines)
            {
                Console.WriteLine(line);
            }
        }
    }
}
