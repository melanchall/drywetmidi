using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Multimedia;
using Melanchall.DryWetMidi.Tests.Attributes;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace Melanchall.DryWetMidi.Tests.Configuration
{
    [TestFixture]
    public sealed partial class LibraryConfigurationTests
    {
#if !NATIVELESS
        [LinuxOnly]
        [Test]
        public void GetWindowsMidiServicesStatus_Linux()
        {
            ClassicAssert.AreEqual(
                WindowsMidiServicesStatus.UnsupportedOperatingSystem,
                LibraryConfiguration.WindowsConfiguration.WindowsMidiServicesStatus,
                "Invalid Windows MIDI Services status.");
        }

        [LinuxOnly]
        [NativeApiRequired]
        [Test]
        public void GetApiType_Linux()
        {
            ResetEnvironment();

            var apiType = LibraryConfiguration.GetApiType();
            ClassicAssert.AreEqual(ApiType.Alsa, apiType, "Invalid API type.");
            ClassicAssert.IsFalse(MidiOperationsExecutor.Instance.IsWorkerThreadUsed, "Worker thread is used.");
        }
#endif
    }
}
