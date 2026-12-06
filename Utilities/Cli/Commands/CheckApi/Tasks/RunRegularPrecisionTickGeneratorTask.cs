using Melanchall.DryWetMidi.Multimedia;

namespace Melanchall.DryWetMidi.Cli.CheckApi
{
    internal sealed class RunRegularPrecisionTickGeneratorTask : RunTickGeneratorTask<RegularPrecisionTickGenerator>
    {
        public RunRegularPrecisionTickGeneratorTask()
            : base(500)
        {
        }

        public override string GetTitle() =>
            "Run regular precision tick generator";

        public override string GetDescription() => @"
The tool will run RegularPrecisionTickGenerator collecting tick times to check
how stable the requested interval is.";
    }
}
