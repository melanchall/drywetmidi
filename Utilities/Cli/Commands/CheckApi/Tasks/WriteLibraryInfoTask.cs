using Melanchall.DryWetMidi.Configuration;

namespace Melanchall.DryWetMidi.Cli.CheckApi
{
    internal sealed class WriteLibraryInfoTask : ITask
    {
        public string GetTitle() =>
            "Write library information";

        public string GetDescription() =>
            "Writes information about DryWetMIDI.";

        public void Execute(CheckApiOptions toolOptions, ReportWriter reportWriter)
        {
            reportWriter.WriteOperationTitle(LibraryConfiguration.GetConfigurationSummary());
        }
    }
}
