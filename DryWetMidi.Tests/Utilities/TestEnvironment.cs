#if !NATIVELESS
using Melanchall.DryWetMidi.Configuration;
using System;
using System.Runtime.CompilerServices;

namespace Melanchall.DryWetMidi.Tests
{
    public static class TestEnvironment
    {
        #region Constants

        public const string DisableWindowsMidiServicesEnvironmentVariableName = "DRYWETMIDI_TEST_DISABLE_WMS";

        public const string TestEndpointsMultiClientAccessEnvironmentVariableName = "DRYWETMIDI_TEST_ENDPOINTS_MULTI_CLIENT_ACCESS";

        #endregion

        #region Properties

        public static bool IsWindowsMidiServicesDisabled { get; } = IsEnvironmentVariableEnabled(DisableWindowsMidiServicesEnvironmentVariableName);

        public static bool IsTestEndpointsMultiClientAccessEnabled { get; } = IsEnvironmentVariableEnabled(TestEndpointsMultiClientAccessEnvironmentVariableName);

        public static bool IsTestEndpointsMultiClientAccessSpecified { get; } = Environment.GetEnvironmentVariable(TestEndpointsMultiClientAccessEnvironmentVariableName) != null;

        #endregion

        #region Methods

        // Runs when the tests assembly is loaded, i.e. before NUnit applies attributes like
        // AdvancedApiRequired which initialize the native MIDI API.
        [ModuleInitializer]
        internal static void Initialize()
        {
            if (IsWindowsMidiServicesDisabled)
                LibraryConfiguration.WindowsConfiguration.UseWindowsMidiServices = false;
        }

        private static bool IsEnvironmentVariableEnabled(string variableName)
        {
            var value = Environment.GetEnvironmentVariable(variableName);
            return
                string.Equals(value, bool.TrueString, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "1", StringComparison.Ordinal);
        }

        #endregion
    }
}
#endif
