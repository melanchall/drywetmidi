using Melanchall.DryWetMidi.Multimedia;

namespace Melanchall.DryWetMidi.Cli.CheckApi
{
    internal sealed class RunHighPrecisionTickGeneratorTask : RunTickGeneratorTask<HighPrecisionTickGenerator>
    {
        public RunHighPrecisionTickGeneratorTask()
            : base(500)
        {
        }

        public override string GetTitle() =>
            "Run high precision tick generator";

        public override string GetDescription() => @"
The tool will run HighPrecisionTickGenerator collecting tick times to check
how stable the requested interval is.";
    }
}
