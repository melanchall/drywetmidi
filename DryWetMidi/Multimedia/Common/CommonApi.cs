using Melanchall.DryWetMidi.Common;
using System;
using System.Runtime.InteropServices;

#if NET7_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

namespace Melanchall.DryWetMidi.Multimedia
{
    internal static partial class CommonApi
    {
        #region Nested enums

        public enum OsType
        {
            Windows = 0,
            MacOS = 1,
            Linux = 2
        }

        #endregion

        #region Extern functions

#if NET7_0_OR_GREATER
        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial OsType GetOsType();

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial void FreeBuffer(IntPtr buffer);

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial int InitializeWindowsApartment();

        [LibraryImport(NativeApi.LibraryName)]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static partial void UninitializeWindowsApartment();
#else
        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern OsType GetOsType();

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern void FreeBuffer(IntPtr buffer);

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern int InitializeWindowsApartment();

        [DllImport(NativeApi.LibraryName, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        private static extern void UninitializeWindowsApartment();
#endif

        #endregion

        #region Methods

        public static OsType Api_GetOsType()
        {
            return GetOsType();
        }

        public static void Api_FreeBuffer(IntPtr buffer)
        {
            FreeBuffer(buffer);
        }

        public static int Api_InitializeWindowsApartment()
        {
            return InitializeWindowsApartment();
        }

        public static void Api_UninitializeWindowsApartment()
        {
            UninitializeWindowsApartment();
        }

        #endregion
    }
}
