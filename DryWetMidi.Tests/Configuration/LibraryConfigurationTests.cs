using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Multimedia;
using Melanchall.DryWetMidi.Tests.Attributes;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Runtime.InteropServices;

namespace Melanchall.DryWetMidi.Tests.Configuration
{
    [TestFixture]
    public sealed partial class LibraryConfigurationTests
    {
        [Test]
        public void GetConfigurationSummary()
        {
            var summary = LibraryConfiguration.GetConfigurationSummary();
            ClassicAssert.IsNotNull(summary, "Summary is null.");
            ClassicAssert.IsNotEmpty(summary, "Summary is empty.");
        }

#if !NATIVELESS
        [Test]
        public void IsEndpointsMultiClientAccessAvailable_UnsupportedOperatingSystem()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ||
                RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                Assert.Ignore("The operating system supports the native MIDI API.");

            ClassicAssert.IsFalse(LibraryConfiguration.IsEndpointsMultiClientAccessAvailable(), "Multi-client access is available on an unsupported operating system.");
        }

        [NativeApiRequired]
        [AdvancedApiRequired]
        [Test]
        public void IsEndpointsMultiClientAccessAvailable()
        {
            ClassicAssert.IsTrue(LibraryConfiguration.IsEndpointsMultiClientAccessAvailable(), "Invalid endpoints multi-client access availability.");
        }

        [NativeApiRequired]
        [AdvancedApiRequired]
        [Test]
        public void IsEndpointsWatcherApiAvailable()
        {
            ClassicAssert.IsTrue(LibraryConfiguration.IsEndpointsWatcherApiAvailable(), "Invalid endpoints watcher API availability.");
        }

        [NativeApiRequired]
        [AdvancedApiRequired]
        [Test]
        public void IsVirtualDeviceApiAvailable()
        {
            ClassicAssert.IsTrue(LibraryConfiguration.IsVirtualDeviceApiAvailable(), "Invalid virtual device API availability.");
        }

        [NativeApiRequired]
        [Test]
        public void NativeApiMessageReceived()
        {
            var message = string.Empty;

            LibraryConfiguration.LibraryActivityMessageReceived += (_, args) => message = args.Message;

            var configurationHandle = MidiConfiguration.GetConfigurationHandle();
            MidiConfigurationApi.Api_CheckNativeApiActivityCallback(configurationHandle);

            ClassicAssert.IsNotNull(message, "Message is null.");
            ClassicAssert.IsNotEmpty(message, "Message is empty.");

            Console.WriteLine(message);
        }

        private bool ResetEnvironment()
        {
            var oldUseWms = LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices;
            MidiConfiguration.ResetHandle();
            MidiOperationsExecutor.ResetInstance();
            return oldUseWms;
        }
#endif
    }
}
