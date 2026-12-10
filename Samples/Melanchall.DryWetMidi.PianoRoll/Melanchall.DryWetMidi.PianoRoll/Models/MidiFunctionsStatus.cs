using System;
using System.Collections.Generic;

namespace Melanchall.DryWetMidi.PianoRoll
{
    /// <summary>
    /// Describes which DryWetMIDI multimedia functions are available on the current system.
    /// </summary>
    public sealed class MidiFunctionsStatus
    {
        public const string AllFunctionsAvailableText = "All MIDI functions OK";
        public const string SomeFunctionsUnavailableText = "Some MIDI functions are not available";

        private MidiFunctionsStatus(string unavailableFunctionsDescription)
        {
            UnavailableFunctionsDescription = unavailableFunctionsDescription;
        }

        public bool AreAllFunctionsAvailable => UnavailableFunctionsDescription.Length == 0;

        public bool HasUnavailableFunctions => !AreAllFunctionsAvailable;

        public string Text => AreAllFunctionsAvailable
            ? AllFunctionsAvailableText
            : SomeFunctionsUnavailableText;

        public string UnavailableFunctionsDescription { get; }

        /// <summary>
        /// Creates the status from the reasons why MIDI functions are unavailable.
        /// </summary>
        /// <param name="endpointsUnavailableReason">Why MIDI endpoints can't be used, or <c>null</c> if they can.</param>
        /// <param name="endpointsWatcherUnavailableReason">Why endpoints can't be watched, or <c>null</c> if they can.</param>
        public static MidiFunctionsStatus Create(string? endpointsUnavailableReason, string? endpointsWatcherUnavailableReason)
        {
            var descriptions = new List<string>();

            if (endpointsUnavailableReason != null)
            {
                descriptions.Add(
                    $"Working with MIDI endpoints is not available: {TrimReason(endpointsUnavailableReason)}. " +
                    "Playback and piano keys can't send notes to an output endpoint, and notes can't be recorded from an input endpoint.");
            }
            else if (endpointsWatcherUnavailableReason != null)
            {
                descriptions.Add(
                    $"Watching MIDI endpoints is not available: {TrimReason(endpointsWatcherUnavailableReason)}. " +
                    "Devices connected or disconnected while the app is running won't be added to or removed from the endpoint lists.");
            }

            return new MidiFunctionsStatus(string.Join(Environment.NewLine + Environment.NewLine, descriptions));
        }

        private static string TrimReason(string reason) =>
            reason.Trim().TrimEnd('.');
    }
}
