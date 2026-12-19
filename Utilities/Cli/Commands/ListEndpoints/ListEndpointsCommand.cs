using Melanchall.DryWetMidi.Cli.Ui;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Multimedia;
using System;
using System.Collections.Generic;
using System.CommandLine;
using System.Linq;
using System.Text;
using System.Threading;

namespace Melanchall.DryWetMidi.Cli.ListEndpoints
{
    internal static class ListEndpointsCommand
    {
        private const string AddedEndpointMarker = "+";
        private const string RemovedEndpointMarker = "-";
        private const int ExitRequestedEventIndex = 0;

        private static readonly TimeSpan KeyPollingInterval = TimeSpan.FromMilliseconds(50);

        private static readonly object _lockObject = new();
        private static readonly EndpointsTree _endpointsTree = new();
        private static readonly AutoResetEvent _renderRequestedEvent = new(false);

        private static IReadOnlyList<string> _lastChangesDescriptions = Array.Empty<string>();
        private static int _renderedLinesCount;
        private static bool _isWatchingStopped;
        private static bool _isTreeChanged;

        public static Command Create()
        {
            var command = new Command("list-endpoints", "Shows the tree of input and output MIDI endpoints grouped by devices. The tree is updated when endpoints are added to or removed from the system. Press Esc (or Ctrl+C if the standard input is redirected) to exit.");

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

            try
            {
                lock (_lockObject)
                {
                    if (isEndpointsWatcherApiAvailable)
                    {
                        EndpointsWatcher.Instance.EndpointAdded += OnEndpointAddedOrRemoved;
                        EndpointsWatcher.Instance.EndpointRemoved += OnEndpointAddedOrRemoved;
                    }

                    UpdateEndpointsTree();

                    if (!isEndpointsWatcherApiAvailable)
                    {
                        UiUtilities.WriteLine("Endpoints watcher API is not available, so the tree won't be updated.");
                        UiUtilities.WriteLine();
                        RenderTree();
                        return 0;
                    }

                    UiUtilities.WriteLine($"Watching for endpoints changes... Press {(Console.IsInputRedirected ? "Ctrl+C" : "Esc")} to exit");
                    UiUtilities.WriteLine();
                    RenderTree();
                }

                WaitForExit();
            }
            finally
            {
                lock (_lockObject)
                {
                    _isWatchingStopped = true;

                    if (isEndpointsWatcherApiAvailable)
                    {
                        EndpointsWatcher.Instance.EndpointAdded -= OnEndpointAddedOrRemoved;
                        EndpointsWatcher.Instance.EndpointRemoved -= OnEndpointAddedOrRemoved;
                    }
                }
            }

            UiUtilities.WriteLine();
            UiUtilities.WriteLine("Exited.");

            return 0;
        }

        // The tree is rendered on the main thread only. On Unix getting the cursor position blocks
        // while another thread is in Console.ReadKey, so rendering within an endpoints watcher
        // callback would hang until a key is pressed
        private static void WaitForExit()
        {
            if (!Console.IsInputRedirected)
            {
                WaitForEscapeKey();
                return;
            }

            using var exitRequestedEvent = new ManualResetEvent(false);

            ConsoleCancelEventHandler cancelKeyPressHandler = (_, e) =>
            {
                e.Cancel = true;
                exitRequestedEvent.Set();
            };

            Console.CancelKeyPress += cancelKeyPressHandler;

            try
            {
                var waitHandles = new WaitHandle[] { exitRequestedEvent, _renderRequestedEvent };

                while (WaitHandle.WaitAny(waitHandles) != ExitRequestedEventIndex)
                {
                    RenderTreeIfChanged();
                }
            }
            finally
            {
                Console.CancelKeyPress -= cancelKeyPressHandler;
            }
        }

        private static void WaitForEscapeKey()
        {
            while (true)
            {
                while (Console.KeyAvailable)
                {
                    if (Console.ReadKey(true).Key == ConsoleKey.Escape)
                        return;
                }

                if (_renderRequestedEvent.WaitOne(KeyPollingInterval))
                    RenderTreeIfChanged();
            }
        }

        private static void RenderTreeIfChanged()
        {
            lock (_lockObject)
            {
                if (!_isTreeChanged)
                    return;

                _isTreeChanged = false;
                RenderTree();
            }
        }

        private static void OnEndpointAddedOrRemoved(object sender, EndpointAddedRemovedEventArgs e)
        {
            e.Endpoint.Dispose();

            // Notifications can be delivered concurrently and out of order, so the tree is reconciled
            // against the current endpoints of the system instead of applying the reported change
            lock (_lockObject)
            {
                if (_isWatchingStopped)
                    return;

                IReadOnlyList<string> changesDescriptions;

                try
                {
                    changesDescriptions = UpdateEndpointsTree();
                }
                catch (NativeApiException)
                {
                    return;
                }

                if (changesDescriptions.Count == 0)
                    return;

                _lastChangesDescriptions = changesDescriptions;
                _isTreeChanged = true;
                _renderRequestedEvent.Set();
            }
        }

        private static IReadOnlyList<string> UpdateEndpointsTree()
        {
            var currentEndpointsDescriptions = new Dictionary<EndpointKey, EndpointDescription>();
            AddEndpointsDescriptions(currentEndpointsDescriptions, InputEndpoint.GetAll());
            AddEndpointsDescriptions(currentEndpointsDescriptions, OutputEndpoint.GetAll());

            var changeTime = DateTime.Now;
            var changesDescriptions = new List<string>();

            foreach (var endpointKey in _endpointsTree.GetKeys())
            {
                if (currentEndpointsDescriptions.ContainsKey(endpointKey))
                    continue;

                var removedEndpointDescription = _endpointsTree.Remove(endpointKey);
                changesDescriptions.Add(GetChangeDescription(changeTime, RemovedEndpointMarker, removedEndpointDescription));
            }

            foreach (var endpointDescription in currentEndpointsDescriptions.Values)
            {
                if (_endpointsTree.Add(endpointDescription))
                    changesDescriptions.Add(GetChangeDescription(changeTime, AddedEndpointMarker, endpointDescription));
            }

            return changesDescriptions;
        }

        private static void AddEndpointsDescriptions(
            Dictionary<EndpointKey, EndpointDescription> endpointsDescriptions,
            IEnumerable<MidiEndpoint> endpoints)
        {
            foreach (var endpoint in endpoints)
            {
                using (endpoint)
                {
                    var endpointDescription = GetEndpointDescription(endpoint);
                    if (endpointDescription != null)
                        endpointsDescriptions.TryAdd(endpointDescription.Key, endpointDescription);
                }
            }
        }

        private static EndpointDescription GetEndpointDescription(MidiEndpoint endpoint)
        {
            // An endpoint can be removed from the system while its metadata is being read;
            // such an endpoint is skipped since its removal will be reconciled anyway
            try
            {
                var endpointKey = new EndpointKey(EndpointDescription.GetEndpointType(endpoint), endpoint.Id);
                return _endpointsTree.Get(endpointKey) ?? EndpointDescription.Create(endpoint, GetDeviceInformation(endpoint));
            }
            catch (NativeApiException)
            {
                return null;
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

        private static string GetChangeDescription(DateTime changeTime, string changeMarker, EndpointDescription endpointDescription)
        {
            var deviceName = endpointDescription.DeviceInformation?.Name;
            var devicePart = string.IsNullOrEmpty(deviceName) ? string.Empty : $" ({deviceName})";

            return $"Last change: {changeTime:HH:mm:ss} {changeMarker} {endpointDescription.Label}{devicePart}";
        }

        private static void RenderTree()
        {
            var lines = _endpointsTree.GetLines().ToList();

            if (_lastChangesDescriptions.Count > 0)
            {
                lines.Add(string.Empty);
                lines.AddRange(_lastChangesDescriptions);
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
                Console.WriteLine(ConsoleTextUtilities.FitToColumnsCount(line, lineWidth));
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
