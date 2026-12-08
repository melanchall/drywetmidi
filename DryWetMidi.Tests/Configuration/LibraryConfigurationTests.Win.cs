using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Tests.Attributes;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;

namespace Melanchall.DryWetMidi.Tests.Configuration
{
    [TestFixture]
    public sealed partial class LibraryConfigurationTests
    {
#if !NATIVELESS
        [NativeApiRequired]
        [AdvancedApiRequired]
        [WinOnly]
        [Test]
        public void CheckCapabilitiesWithWindowsMidiServicesUsage([Values] bool useWms)
        {
            var oldUseWms = ResetEnvironment();

            try
            {
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = useWms;

                ClassicAssert.IsTrue(LibraryConfiguration.IsEndpointsMultiClientAccessAvailable(), "Endpoints multi-client access is unavailable on a WMS-enabled system.");
                ClassicAssert.AreEqual(useWms, LibraryConfiguration.IsEndpointsWatcherApiAvailable(), "Invalid endpoints watcher API availability.");
                ClassicAssert.AreEqual(useWms, LibraryConfiguration.IsVirtualDeviceApiAvailable(), "Invalid virtual device API availability.");
                ClassicAssert.AreEqual(
                    useWms ? ApiType.WindowsMidiServices : ApiType.WinMM,
                    LibraryConfiguration.GetApiType(),
                    "Checking multi-client access changed the selected MIDI backend.");
            }
            finally
            {
                MidiConfiguration.ResetHandle();
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = oldUseWms;
            }
        }

        [NativeApiRequired]
        [WinOnly]
        [Test]
        public void IsEndpointsMultiClientAccessAvailable_Win_LegacySystem([Values] bool useWms)
        {
            const int windows11Version24H2BuildNumber = 26100;
            var oldUseWms = ResetEnvironment();

            try
            {
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = true;

                var wmsStatus = LibraryConfiguration.WindowsConfiguration.WindowsMidiServicesStatus;
                var isOlderWindows = Environment.OSVersion.Version.Build < windows11Version24H2BuildNumber;
                if (!isOlderWindows &&
                    wmsStatus != WindowsMidiServicesStatus.LegacyApiMode &&
                    wmsStatus != WindowsMidiServicesStatus.HybridLegacyApiMode)
                    Assert.Ignore("The system is not using the legacy MIDI stack.");

                ResetEnvironment();
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = useWms;

                var isMultiClientAccessAvailable = LibraryConfiguration.IsEndpointsMultiClientAccessAvailable();

                ClassicAssert.IsFalse(isMultiClientAccessAvailable, "Multi-client access is available on a legacy MIDI system.");
            }
            finally
            {
                MidiConfiguration.ResetHandle();
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = oldUseWms;
            }
        }

        [WinOnly]
        [NativeApiRequired]
        [Test]
        public void GetApiType_Win_Default()
        {
            ResetEnvironment();

            var apiType = LibraryConfiguration.GetApiType();
            Console.WriteLine($"API type: {apiType}");

            ClassicAssert.IsTrue(apiType == ApiType.WinMM || apiType == ApiType.WindowsMidiServices, "Invalid API type.");

            if (apiType == ApiType.WindowsMidiServices)
                ClassicAssert.IsTrue(LibraryConfiguration.WindowsConfiguration.IsWorkerThreadUsed, "Worker thread is not used for WMS.");
            else
                ClassicAssert.IsFalse(LibraryConfiguration.WindowsConfiguration.IsWorkerThreadUsed, "Worker thread is used for WinMM.");
        }

        [NativeApiRequired]
        [AdvancedApiRequired]
        [WinOnly]
        [Test]
        public void GetApiType_Win_WmsAvailable([Values] bool useWms)
        {
            var oldUseWms = ResetEnvironment();

            try
            {
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = useWms;

                ClassicAssert.AreEqual(
                    useWms ? ApiType.WindowsMidiServices : ApiType.WinMM,
                    LibraryConfiguration.GetApiType(),
                    "Invalid API type.");

                if (useWms)
                    ClassicAssert.IsTrue(LibraryConfiguration.WindowsConfiguration.IsWorkerThreadUsed, "Worker thread is not used for WMS.");
                else
                    ClassicAssert.IsFalse(LibraryConfiguration.WindowsConfiguration.IsWorkerThreadUsed, "Worker thread is used for WinMM.");
            }
            finally
            {
                MidiConfiguration.ResetHandle();
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = oldUseWms;
            }
        }

        [NativeApiRequired]
        [SimpleApiRequired]
        [WinOnly]
        [Test]
        public void GetWindowsMidiServicesStatus_Win_WmsNotAvailable()
        {
            ResetEnvironment();

            var wmsStatus = LibraryConfiguration.WindowsConfiguration.WindowsMidiServicesStatus;
            Console.WriteLine($"Windows MIDI Services status: {wmsStatus}");

            ClassicAssert.AreNotEqual(WindowsMidiServicesStatus.Available, wmsStatus, "Windows MIDI Services status is Available.");
            ClassicAssert.AreNotEqual(WindowsMidiServicesStatus.UnsupportedOperatingSystem, wmsStatus, "Windows MIDI Services status is UnsupportedOperatingSystem on Windows.");
            ClassicAssert.AreEqual(ApiType.WinMM, LibraryConfiguration.GetApiType(), "Invalid API type.");
        }

        [NativeApiRequired]
        [AdvancedApiRequired]
        [WinOnly]
        [Test]
        public void GetWindowsMidiServicesStatus_Win_WmsAvailable()
        {
            ResetEnvironment();

            var wmsStatus = LibraryConfiguration.WindowsConfiguration.WindowsMidiServicesStatus;
            Console.WriteLine($"Windows MIDI Services status: {wmsStatus}");

            ClassicAssert.AreEqual(WindowsMidiServicesStatus.Available, wmsStatus, "Invalid Windows MIDI Services status.");
            ClassicAssert.AreEqual(ApiType.WindowsMidiServices, LibraryConfiguration.GetApiType(), "Invalid API type.");
        }

        [NativeApiRequired]
        [WinOnly]
        [Test]
        public void GetWindowsMidiServicesStatus_Win_WmsDisabledByConfiguration()
        {
            var oldUseWms = ResetEnvironment();

            try
            {
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = false;

                ClassicAssert.AreEqual(
                    WindowsMidiServicesStatus.DisabledByConfiguration,
                    LibraryConfiguration.WindowsConfiguration.WindowsMidiServicesStatus,
                    "Invalid Windows MIDI Services status.");
                ClassicAssert.AreEqual(ApiType.WinMM, LibraryConfiguration.GetApiType(), "Invalid API type.");
            }
            finally
            {
                MidiConfiguration.ResetHandle();
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = oldUseWms;
            }
        }

        [NativeApiRequired]
        [WinOnly]
        [Test]
        public void GetWindowsMidiServicesStatus_Win_WmsDisabledByTestEnvironment()
        {
            if (!TestEnvironment.IsWindowsMidiServicesDisabled)
                Assert.Ignore($"Windows MIDI Services is not disabled via the {TestEnvironment.DisableWindowsMidiServicesEnvironmentVariableName} environment variable.");

            ResetEnvironment();

            ClassicAssert.IsFalse(LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices, "Windows MIDI Services usage is enabled.");
            ClassicAssert.AreEqual(
                WindowsMidiServicesStatus.DisabledByConfiguration,
                LibraryConfiguration.WindowsConfiguration.WindowsMidiServicesStatus,
                "Invalid Windows MIDI Services status.");
            ClassicAssert.AreEqual(ApiType.WinMM, LibraryConfiguration.GetApiType(), "Invalid API type.");
            ClassicAssert.IsFalse(LibraryConfiguration.WindowsConfiguration.IsWorkerThreadUsed, "Worker thread is used for WinMM.");
        }

        [NativeApiRequired]
        [WinOnly]
        [Test]
        public void GetConfigurationSummary_Win_WindowsConfiguration()
        {
            ResetEnvironment();

            var summary = LibraryConfiguration.GetConfigurationSummary();
            Console.WriteLine(summary);

            var wmsStatus = LibraryConfiguration.WindowsConfiguration.WindowsMidiServicesStatus;
            StringAssert.Contains($"WindowsMidiServicesStatus: {wmsStatus}", summary, "Summary doesn't contain Windows MIDI Services status.");
            StringAssert.Contains($"UseWindowsMidiServices: {LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices}", summary, "Summary doesn't contain Windows MIDI Services usage setting.");
        }

        [NativeApiRequired]
        [WinOnly]
        [Test]
        public void NativeApiMessageReceivedOnWinRtError()
        {
            var message = string.Empty;

            LibraryConfiguration.LibraryActivityMessageReceived += (_, args) => message = args.Message;

            var configurationHandle = MidiConfiguration.GetConfigurationHandle();
            MidiConfigurationApi.Api_CheckWinRtErrorHandling_Win(configurationHandle);

            ClassicAssert.IsNotNull(message, "Message is null.");
            ClassicAssert.IsNotEmpty(message, "Message is empty.");

            Console.WriteLine(message);
        }

        [NativeApiRequired]
        [WinOnly]
        [Test]
        public void NativeApiMessageReceivedOnStdException()
        {
            var message = string.Empty;

            LibraryConfiguration.LibraryActivityMessageReceived += (_, args) => message = args.Message;

            var configurationHandle = MidiConfiguration.GetConfigurationHandle();
            MidiConfigurationApi.Api_CheckStdExceptionHandling_Win(configurationHandle);

            ClassicAssert.IsNotNull(message, "Message is null.");
            ClassicAssert.IsNotEmpty(message, "Message is empty.");

            Console.WriteLine(message);
        }
#endif
    }
}
