using Melanchall.DryWetMidi.Multimedia;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Melanchall.DryWetMidi.Common
{
    internal static class NativeApi
    {
        #region Nested classes

        [AttributeUsage(AttributeTargets.Field)]
        public sealed class NativeErrorTypeAttribute : Attribute
        {
            public NativeErrorTypeAttribute(NativeErrorType errorType)
            {
                ErrorType = errorType;
            }

            public NativeErrorType ErrorType { get; }
        }

        #endregion

        #region Delegates

        public delegate TException CreateException<TException>(
            string message,
            int mainErrorCode,
            int additionalErrorCode)
            where TException : Exception;

        #endregion

        #region Enums

        public enum NativeErrorType
        {
            NoMemory,
            InUse,
            NotPermitted,
            Busy,
            WmsError,
        }

        public enum MidiMessage
        {
            MIM_CLOSE = 962,
            MIM_DATA = 963,
            MIM_ERROR = 965,
            MIM_LONGDATA = 964,
            MIM_LONGERROR = 966,
            MIM_MOREDATA = 972,
            MIM_OPEN = 961,
            MOM_CLOSE = 968,
            MOM_DONE = 969,
            MOM_OPEN = 967,
            MOM_POSITIONCB = 970
        }

        #endregion

        #region Constants

        public const string LibraryName = "Melanchall_DryWetMidi_Native";

        private static readonly Dictionary<NativeErrorType, string> ErrorsDescriptions = new Dictionary<NativeErrorType, string>
        {
            [NativeErrorType.NoMemory] = "There is no memory in the system to complete the operation",
            [NativeErrorType.InUse] = "Endpoint is already in use",
            [NativeErrorType.NotPermitted] = "The process doesn’t have privileges for the requested operation",
            [NativeErrorType.Busy] = "The hardware is busy with other data",
            [NativeErrorType.WmsError] = "Windows MIDI Services error"
        };

        #endregion

        #region Methods

        public static string GetStringFromPointer(IntPtr stringPointer)
        {
            if (stringPointer == IntPtr.Zero)
                return string.Empty;

            var result = string.Empty;

            switch (CommonApi.Api_GetOsType())
            {
                case CommonApi.OsType.Windows:
                    return Marshal.PtrToStringUni(stringPointer) ?? string.Empty;
                case CommonApi.OsType.MacOS:
                case CommonApi.OsType.Linux:
                    return Marshal.PtrToStringAnsi(stringPointer) ?? string.Empty;
            }

            return result;
        }

        public static void FreeStringPointer(IntPtr stringPointer)
        {
            if (stringPointer == IntPtr.Zero || CommonApi.Api_GetOsType() != CommonApi.OsType.MacOS)
                return;

            CommonApi.Api_FreeBuffer(stringPointer);
        }

        public static void HandleResult<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | (DynamicallyAccessedMemberTypes)CodeAnalysisUtilities.DynamicallyAccessedMemberTypes_Interfaces)] TResult, TException>(
            TResult result,
            int errorCode,
            CreateException<TException> createException)
            where TException : Exception
        {
            var resultCode = Convert.ToInt32(result);
            if (resultCode == 0)
                return;

            var field = typeof(TResult)
                .GetFields(BindingFlags.Static | BindingFlags.Public)
                .FirstOrDefault(f => f.GetValue(null)?.Equals(result) == true);

            var attribute = field?
                .GetCustomAttributes(typeof(NativeErrorTypeAttribute))
                .FirstOrDefault() as NativeErrorTypeAttribute;

            var errorDescription = attribute != null
                ? ErrorsDescriptions[attribute.ErrorType]
                : "Internal error";
            throw createException($"{errorDescription} ({result}, {errorCode}).", resultCode, errorCode);
        }

        #endregion
    }
}
