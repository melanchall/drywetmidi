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

        public EndpointKey Key =>
            new(Type, Id);

        public string Label =>
            $"{(Type == EndpointType.Input ? "[IN] " : "[OUT]")} {Name}";

        public static EndpointDescription Create(MidiEndpoint endpoint, DeviceInformation deviceInformation)
        {
            return new EndpointDescription(GetEndpointType(endpoint), endpoint.Id, endpoint.Name, deviceInformation);
        }

        public static EndpointType GetEndpointType(MidiEndpoint endpoint)
        {
            return endpoint is InputEndpoint
                ? EndpointType.Input
                : EndpointType.Output;
        }
    }
}
