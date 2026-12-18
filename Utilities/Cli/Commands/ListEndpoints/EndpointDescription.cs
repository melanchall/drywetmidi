using Melanchall.DryWetMidi.Multimedia;

namespace Melanchall.DryWetMidi.Cli.ListEndpoints
{
    internal sealed class EndpointDescription
    {
        public EndpointDescription(EndpointType type, string id, string name, DeviceInformation deviceInformation)
        {
            Type = type;
            Id = id;
            Name = name;
            DeviceInformation = deviceInformation;
        }

        public EndpointType Type { get; }

        public string Id { get; }

        public string Name { get; }

        public DeviceInformation DeviceInformation { get; }

        public string Label =>
            $"{(Type == EndpointType.Input ? "[IN] " : "[OUT]")} {Name}";

        public static EndpointDescription Create(MidiEndpoint endpoint, DeviceInformation deviceInformation)
        {
            var type = endpoint is InputEndpoint
                ? EndpointType.Input
                : EndpointType.Output;

            return new EndpointDescription(type, endpoint.Id, endpoint.Name, deviceInformation);
        }
    }
}
