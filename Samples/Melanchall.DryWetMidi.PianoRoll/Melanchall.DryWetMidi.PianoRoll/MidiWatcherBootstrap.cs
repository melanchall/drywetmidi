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
        public static string Status { get; private set; } = "MIDI has not been initialized.";

        public static void Initialize()
        {
            lock (SyncRoot)
            {
                if (_initialized)
                    return;

                _initialized = true;
                if (!OperatingSystem.IsWindows() && !OperatingSystem.IsMacOS())
                {
                    Status = "MIDI is unavailable on this platform. The editor works offline.";
                    return;
                }

                try
                {
                    // DryWetMIDI owns its native worker thread and falls back to the legacy
                    // Windows backend when Windows MIDI Services are not installed.
                    if (OperatingSystem.IsWindows())
                        LibraryConfiguration.UseWindowsMidiServices = true;

                    LibraryConfiguration.GetApiType();
                    IsAvailable = true;
                    Status = "MIDI ready.";
                    if (LibraryConfiguration.IsEndpointsWatcherApiAvailable())
                    {
                        _watcher = EndpointsWatcher.Instance;
                        _watcher.EndpointAdded += OnEndpointAdded;
                        _watcher.EndpointRemoved += OnEndpointRemoved;
                    }
                    else
                    {
                        Status = "MIDI ready. Device hot-plug monitoring is unavailable.";
                    }
                }
                catch (Exception ex)
                {
                    Status = IsAvailable
                        ? $"MIDI device monitoring is unavailable: {ex.Message}"
                        : $"MIDI is unavailable. The editor works offline. {ex.Message}";
                }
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
