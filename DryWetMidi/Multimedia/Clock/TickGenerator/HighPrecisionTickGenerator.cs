using System;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Configuration;

namespace Melanchall.DryWetMidi.Multimedia
{
    /// <summary>
    /// Tick generator providing the most accurate ticking, allowing firing intervals of 1 ms which
    /// is the smallest possible one.
    /// </summary>
    /// <remarks>
    /// <os-specific-api/>
    /// </remarks>
    public sealed class HighPrecisionTickGenerator : TickGenerator
    {
        #region Constants

        /// <summary>
        /// The smallest possible interval.
        /// </summary>
        public static readonly TimeSpan MinInterval = TimeSpan.FromMilliseconds(1);

        /// <summary>
        /// The largest possible interval.
        /// </summary>
        public static readonly TimeSpan MaxInterval = TimeSpan.FromMilliseconds(int.MaxValue);

        #endregion

        #region Fields

        private bool _disposed = false;

        private TickGeneratorApi.TimerCallback_Win? _tickCallback_Win;
        private TickGeneratorApi.TimerCallback_Mac? _tickCallback_Mac;
        private IntPtr _tickGeneratorInfo;

#if NET9_0_OR_GREATER
        private readonly System.Threading.Lock _lockObject = new();
#else
        private readonly object _lockObject = new();
#endif

        #endregion

        #region Finalizer

        /// <summary>
        /// Finalizes the current instance of the <see cref="HighPrecisionTickGenerator"/>.
        /// </summary>
        ~HighPrecisionTickGenerator()
        {
            Dispose(false);
        }

        #endregion

        #region Overrides

        /// <summary>
        /// Starts a tick generator.
        /// </summary>
        /// <param name="interval">Interval between ticks.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is out of
        /// [<see cref="MinInterval"/>; <see cref="MaxInterval"/>] range.</exception>
        protected override void Start(TimeSpan interval)
        {
            NativeApiUtilities.EnsureOsIsSupported();

            ThrowIfArgument.IsOutOfRange(
                nameof(interval),
                interval,
                MinInterval,
                MaxInterval,
                $"Interval is out of [{MinInterval}, {MaxInterval}] range.");
            EnsureSessionIsCreated();

            var intervalInMilliseconds = (int)interval.TotalMilliseconds;

            var osType = CommonApi.Api_GetOsType();
            var sessionHandle = TickGeneratorSession.GetSessionHandle();

            TickGeneratorApi.TG_STARTRESULT result;
            int errorCode;

            switch (osType)
            {
                case CommonApi.OsType.Windows:
                    result = StartHighPrecisionTickGenerator_Win(intervalInMilliseconds, out _tickGeneratorInfo, out errorCode);
                    TickGeneratorUtilities.HandleTickGeneratorNativeApiResult(result, errorCode);
                    break;
                case CommonApi.OsType.MacOS:
                    result = StartHighPrecisionTickGenerator_Mac(intervalInMilliseconds, out _tickGeneratorInfo, out errorCode);
                    TickGeneratorUtilities.HandleTickGeneratorNativeApiResult(result, errorCode);
                    break;
                case CommonApi.OsType.Linux:
                    result = StartHighPrecisionTickGenerator_Lin(intervalInMilliseconds, out _tickGeneratorInfo, out errorCode);
                    TickGeneratorUtilities.HandleTickGeneratorNativeApiResult(result, errorCode);
                    break;
            }
        }

        /// <summary>
        /// Stops a tick generator.
        /// </summary>
        protected override void Stop()
        {
            var result = StopInternal(out var errorCode);
            TickGeneratorUtilities.HandleTickGeneratorNativeApiResult(result, errorCode);
        }

        #endregion

        #region Methods

        private void OnTick_Win(uint uID, uint uMsg, uint dwUser, uint dw1, uint dw2)
        {
            OnTick();
        }

        private void OnTick_Mac()
        {
            OnTick();
        }

        private void OnTick_Lin()
        {
            // An exception must not be propagated to the native timer thread
            try
            {
                OnTick();
            }
            catch (Exception ex)
            {
                try
                {
                    MidiConfiguration.ReportActivityMessage($"Tick handler failed: {ex}");
                }
                catch
                {
                    // Exceptions thrown by activity message handlers are ignored for the same reason
                }
            }
        }

        private void OnTick()
        {
            if (!IsRunning || _disposed)
                return;

            GenerateTick();
        }

        private TickGeneratorApi.TG_STOPRESULT StopInternal(out int errorCode)
        {
            errorCode = 0;

            if (_tickGeneratorInfo == IntPtr.Zero)
                return TickGeneratorApi.TG_STOPRESULT.TG_STOPRESULT_OK;

            lock (_lockObject)
            {
                if (_tickGeneratorInfo == IntPtr.Zero)
                    return TickGeneratorApi.TG_STOPRESULT.TG_STOPRESULT_OK;

                var result = TickGeneratorApi.Api_StopHighPrecisionTickGenerator(TickGeneratorSession.GetSessionHandle().DangerousGetHandle(), _tickGeneratorInfo, out errorCode);
                _tickGeneratorInfo = IntPtr.Zero;
                return result;
            }
        }

        private TickGeneratorApi.TG_STARTRESULT StartHighPrecisionTickGenerator_Win(int intervalInMilliseconds, out IntPtr tickGeneratorInfo, out int errorCode)
        {
            _tickCallback_Win = OnTick_Win;
            return TickGeneratorApi.Api_StartHighPrecisionTickGenerator_Win(
                intervalInMilliseconds,
                TickGeneratorSession.GetSessionHandle().DangerousGetHandle(),
                _tickCallback_Win,
                out tickGeneratorInfo,
                out errorCode);
        }

        private TickGeneratorApi.TG_STARTRESULT StartHighPrecisionTickGenerator_Mac(int intervalInMilliseconds, out IntPtr tickGeneratorInfo, out int errorCode)
        {
            _tickCallback_Mac = OnTick_Mac;
            return TickGeneratorApi.Api_StartHighPrecisionTickGenerator_Mac(
                intervalInMilliseconds,
                TickGeneratorSession.GetSessionHandle().DangerousGetHandle(),
                _tickCallback_Mac,
                out tickGeneratorInfo,
                out errorCode);
        }

        private TickGeneratorApi.TG_STARTRESULT StartHighPrecisionTickGenerator_Lin(int intervalInMilliseconds, out IntPtr tickGeneratorInfo, out int errorCode)
        {
            // Linux native API uses the same callback contract as the macOS one
            _tickCallback_Mac = OnTick_Lin;
            return TickGeneratorApi.Api_StartHighPrecisionTickGenerator_Lin(
                intervalInMilliseconds,
                TickGeneratorSession.GetSessionHandle().DangerousGetHandle(),
                _tickCallback_Mac,
                out tickGeneratorInfo,
                out errorCode);
        }

        private void EnsureSessionIsCreated()
        {
            TickGeneratorSession.GetSessionHandle();
        }

        #endregion

        #region IDisposable

        /// <summary>
        /// Releases all resources used by the current tick generator.
        /// </summary>
        public override void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Releases all resources used by the current tick generator.
        /// </summary>
        /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources;
        /// <c>false</c> to release only unmanaged resources.</param>
        protected override void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
            }

            StopInternal(out _);

            _disposed = true;
        }

        #endregion
    }
}
