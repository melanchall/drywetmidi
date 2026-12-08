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
        [MacOnly]
        [Test]
        public void IsEndpointsMultiClientAccessAvailable_Mac([Values] bool useWms)
        {
            var oldUseWms = LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices;

            try
            {
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = useWms;

                ClassicAssert.IsTrue(LibraryConfiguration.IsEndpointsMultiClientAccessAvailable(), "Multi-client access is unavailable on macOS.");
            }
            finally
            {
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = oldUseWms;
            }
        }

        [MacOnly]
        [Test]
        public void GetWindowsMidiServicesStatus_Mac()
        {
            ClassicAssert.AreEqual(
                WindowsMidiServicesStatus.UnsupportedOperatingSystem,
                LibraryConfiguration.WindowsConfiguration.WindowsMidiServicesStatus,
                "Invalid Windows MIDI Services status.");
        }

        [MacOnly]
        [NativeApiRequired]
        [Test]
        public void GetApiType_Mac()
        {
            ResetEnvironment();

            var apiType = LibraryConfiguration.GetApiType();
            ClassicAssert.AreEqual(ApiType.CoreMidi, apiType, "Invalid API type.");
            ClassicAssert.IsFalse(MidiOperationsExecutor.Instance.IsWorkerThreadUsed, "Worker thread is used.");
        }
#endif
    }
}
