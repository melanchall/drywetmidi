using Avalonia.Input;
using Melanchall.DryWetMidi.Multimedia;
using System.Collections.ObjectModel;
using System.Linq;

namespace Melanchall.DryWetMidi.PianoRoll
{
    // InputElement lets ComboBox skip disabled headers before their containers are realized.
    public sealed class EndpointSelectionItem : InputElement
    {
        public EndpointSelectionItem(string name, string? deviceId, bool hasDeviceInformation, MidiEndpoint? endpoint)
        {
            DisplayName = name;
            DeviceId = deviceId;
            HasDeviceInformation = hasDeviceInformation;
            Endpoint = endpoint;
            IsEnabled = endpoint != null;
        }

        public string DisplayName { get; }
        public string? DeviceId { get; }
        public bool HasDeviceInformation { get; }
        public MidiEndpoint? Endpoint { get; }
        public bool IsGroupHeader => Endpoint == null;
        public string SearchText => IsEnabled ? DisplayName : string.Empty;
    }

    public sealed class EndpointSelectionItems : ObservableCollection<EndpointSelectionItem>
    {
        public void AddEndpoint(MidiEndpoint endpoint, DeviceInformation? device)
        {
            var hasDeviceInformation = device != null;
            var deviceId = device?.Id;
            var header = this.FirstOrDefault(x =>
                x.IsGroupHeader &&
                x.HasDeviceInformation == hasDeviceInformation &&
                x.DeviceId == deviceId);
            if (header == null)
            {
                header = new EndpointSelectionItem(
                    device?.Name ?? "No device info",
                    deviceId,
                    hasDeviceInformation,
                    null);
                Add(header);
            }

            var insertionIndex = IndexOf(header) + 1;
            while (insertionIndex < Count &&
                   !this[insertionIndex].IsGroupHeader &&
                   this[insertionIndex].HasDeviceInformation == hasDeviceInformation &&
                   this[insertionIndex].DeviceId == deviceId)
                insertionIndex++;
            Insert(insertionIndex, new EndpointSelectionItem(
                endpoint.Name,
                deviceId,
                hasDeviceInformation,
                endpoint));
        }

        public void RemoveEndpoint(MidiEndpoint endpoint)
        {
            var item = this.FirstOrDefault(x => ReferenceEquals(x.Endpoint, endpoint));
            if (item == null)
                return;

            Remove(item);
            if (this.Any(x =>
                    x.IsEnabled &&
                    x.HasDeviceInformation == item.HasDeviceInformation &&
                    x.DeviceId == item.DeviceId))
                return;

            var header = this.FirstOrDefault(x =>
                x.IsGroupHeader &&
                x.HasDeviceInformation == item.HasDeviceInformation &&
                x.DeviceId == item.DeviceId);
            if (header != null)
                Remove(header);
        }
    }
}
