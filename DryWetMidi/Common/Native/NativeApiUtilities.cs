using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Melanchall.DryWetMidi.Multimedia;

namespace Melanchall.DryWetMidi.Common
{
    internal static class NativeApiUtilities
    {
        #region Fields

        private static readonly Lazy<bool> IsLinuxNativeLibraryAvailable = new Lazy<bool>(CheckLinuxNativeLibraryAvailable);

        #endregion

        #region Methods

        public static bool IsOsSupported() =>
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ||
            RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ||
            (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) && IsLinuxNativeLibraryAvailable.Value);

        public static void EnsureOsIsSupported()
        {
            if (IsOsSupported())
                return;

            throw new FeatureNotAvailableException("Current operating system is not supported.");
        }

        public static void HandleEndpointNativeApiResult<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | (DynamicallyAccessedMemberTypes)CodeAnalysisUtilities.DynamicallyAccessedMemberTypes_Interfaces)] TResult>(
            TResult result,
            int errorCode)
        {
            NativeApi.HandleResult(
                result,
                errorCode,
                (message, mainErrorCode, additionalErrorCode) => new NativeApiException(message, mainErrorCode, additionalErrorCode));
        }

        // Linux distributions vary a lot (musl, 32-bit ARM, no ALSA library installed), so the native
        // library may be missing or unloadable. Treat Linux as unsupported in that case to keep
        // falling back to the managed implementations (for example, RegularPrecisionTickGenerator).
        private static bool CheckLinuxNativeLibraryAvailable()
        {
            try
            {
                return CommonApi.Api_GetOsType() == CommonApi.OsType.Linux;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }
            catch (BadImageFormatException)
            {
                return false;
            }
        }

        #endregion
    }
}
