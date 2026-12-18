using System;
using System.Collections.Generic;
using System.Linq;

namespace Melanchall.DryWetMidi.Cli.ListEndpoints
{
    internal sealed class EndpointsTree
    {
        private const string UnknownDeviceName = "Unknown device";

        private const string BranchPrefix = "├─ ";
        private const string LastBranchPrefix = "└─ ";
        private const string ContinuationPrefix = "│  ";
        private const string LastContinuationPrefix = "   ";

        private readonly Dictionary<EndpointKey, EndpointDescription> _endpoints = new();

        public bool Add(EndpointDescription endpointDescription)
        {
            return _endpoints.TryAdd(endpointDescription.Key, endpointDescription);
        }

        public EndpointDescription Remove(EndpointKey endpointKey)
        {
            return _endpoints.Remove(endpointKey, out var endpointDescription)
                ? endpointDescription
                : null;
        }

        public EndpointDescription Get(EndpointKey endpointKey)
        {
            return _endpoints.TryGetValue(endpointKey, out var endpointDescription)
                ? endpointDescription
                : null;
        }

        public IReadOnlyCollection<EndpointKey> GetKeys()
        {
            return _endpoints.Keys.ToArray();
        }

        public IReadOnlyList<string> GetLines()
        {
            if (_endpoints.Count == 0)
                return new[] { "No MIDI endpoints found." };

            var deviceGroups = _endpoints.Values
                .GroupBy(e => e.DeviceInformation?.Id)
                .OrderBy(g => g.Key == null)
                .ThenBy(g => g.First().DeviceInformation?.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(g => g.Key, StringComparer.Ordinal)
                .ToArray();

            var lines = new List<string>();

            for (var deviceIndex = 0; deviceIndex < deviceGroups.Length; deviceIndex++)
            {
                var deviceGroup = deviceGroups[deviceIndex];
                var isLastDevice = deviceIndex == deviceGroups.Length - 1;
                var deviceName = deviceGroup.First().DeviceInformation?.Name ?? UnknownDeviceName;

                lines.Add($"{(isLastDevice ? LastBranchPrefix : BranchPrefix)}{deviceName}");

                var endpointDescriptions = deviceGroup
                    .OrderBy(e => e.Type)
                    .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                var continuationPrefix = isLastDevice ? LastContinuationPrefix : ContinuationPrefix;

                for (var endpointIndex = 0; endpointIndex < endpointDescriptions.Length; endpointIndex++)
                {
                    var isLastEndpoint = endpointIndex == endpointDescriptions.Length - 1;
                    lines.Add($"{continuationPrefix}{(isLastEndpoint ? LastBranchPrefix : BranchPrefix)}{endpointDescriptions[endpointIndex].Label}");
                }
            }

            return lines;
        }
    }
}
