namespace Melanchall.DryWetMidi.Cli.CheckApi
{
    internal interface ITask
    {
        string GetTitle();

        string GetDescription();

        void Execute(CheckApiOptions toolOptions, ReportWriter reportWriter);
    }
}
