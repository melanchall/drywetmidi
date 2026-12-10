using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Multimedia;
using System;

namespace Melanchall.DryWetMidi.PianoRoll
{
    internal static class MidiWatcherBootstrap
    {
        private static readonly object SyncRoot = new();
        private static bool _initialized;
        private static EndpointsWatcher? _watcher;

        public static event EventHandler<EndpointAddedRemovedEventArgs>? EndpointAdded;
        public static event EventHandler<EndpointAddedRemovedEventArgs>? EndpointRemoved;

        public static bool IsAvailable { get; private set; }

        public static MidiFunctionsStatus Status { get; private set; } =
            MidiFunctionsStatus.Create("MIDI has not been initialized", null);

        public static void Initialize()
        {
            lock (SyncRoot)
            {
                if (_initialized)
                    return;

                _initialized = true;

                string? endpointsUnavailableReason = null;
                string? endpointsWatcherUnavailableReason = null;

                try
                {
                    // DryWetMIDI owns its native worker thread and falls back to the legacy
                    // Windows backend when Windows MIDI Services are not installed.
                    if (OperatingSystem.IsWindows())
                        LibraryConfiguration.UseWindowsMidiServices = true;

                    LibraryConfiguration.GetApiType();
                    IsAvailable = true;
                }
                catch (Exception ex)
                {
                    endpointsUnavailableReason = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
                        ? ex.Message
                        : "DryWetMIDI supports MIDI endpoints only on Windows and macOS";
                }

                if (IsAvailable)
                    endpointsWatcherUnavailableReason = StartWatcher();

                Status = MidiFunctionsStatus.Create(endpointsUnavailableReason, endpointsWatcherUnavailableReason);
            }
        }

        public static void Shutdown()
        {
            lock (SyncRoot)
            {
                if (_watcher == null)
                    return;

                _watcher.EndpointAdded -= OnEndpointAdded;
                _watcher.EndpointRemoved -= OnEndpointRemoved;
                _watcher = null;
            }
        }

        private static string? StartWatcher()
        {
            try
            {
                if (!LibraryConfiguration.IsEndpointsWatcherApiAvailable())
                    return "the endpoints watcher API is not supported by the current MIDI API";

                _watcher = EndpointsWatcher.Instance;
                _watcher.EndpointAdded += OnEndpointAdded;
                _watcher.EndpointRemoved += OnEndpointRemoved;
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        private static void OnEndpointAdded(object? sender, EndpointAddedRemovedEventArgs e)
        {
            var handler = EndpointAdded;
            if (handler != null)
                handler.Invoke(sender, e);
            else
                e.Endpoint.Dispose();
        }

        private static void OnEndpointRemoved(object? sender, EndpointAddedRemovedEventArgs e)
        {
            var handler = EndpointRemoved;
            if (handler != null)
                handler.Invoke(sender, e);
            else
                e.Endpoint.Dispose();
        }
    }
}
