using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Melanchall.DryWetMidi.Common;

namespace Melanchall.DryWetMidi.Interaction
{
    public sealed partial class TimedObjectsWriter
    {
        #region Constants

        private const int NoAsyncOperation = 0;
        private const int AsyncOperationInProgress = 1;

        #endregion

        #region Fields

        private int _asyncOperation;

        #endregion

        #region Methods

        /// <inheritdoc cref="WriteObject" path="/exception" />
        /// <summary>
        /// Writes an object using asynchronous output. Objects must be supplied in
        /// non-descending time order. Cancellation can leave partially written output.
        /// </summary>
        /// <param name="timedObject">Object to write.</param>
        /// <param name="cancellationToken">Token used to cancel output.</param>
        /// <returns>A task representing writing.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="timedObject"/> is <c>null</c>.</exception>
        /// <exception cref="ObjectDisposedException">This writer or its underlying token writer is disposed.</exception>
        /// <exception cref="InvalidOperationException">Another asynchronous operation is in progress.</exception>
        /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
        public async ValueTask WriteObjectAsync(
            ITimedObject timedObject,
            CancellationToken cancellationToken = default)
        {
            ThrowIfArgument.IsNull(nameof(timedObject), timedObject);

            EnterAsyncOperation();

            try
            {
                await WriteObjectCoreAsync(timedObject, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _asyncOperation, NoAsyncOperation);
            }
        }

        /// <inheritdoc cref="WriteObjects" path="/exception" />
        /// <summary>
        /// Writes a sequence in non-descending time order using asynchronous output.
        /// The supplied token writer remains owned by the caller.
        /// </summary>
        /// <param name="timedObjects">Objects to write; null elements are ignored.</param>
        /// <param name="cancellationToken">Token used to cancel enumeration and output.</param>
        /// <returns>A task representing writing.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="timedObjects"/> is <c>null</c>.</exception>
        /// <exception cref="ObjectDisposedException">This writer or its underlying token writer is disposed.</exception>
        /// <exception cref="InvalidOperationException">Another asynchronous operation is in progress.</exception>
        /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
        public async Task WriteObjectsAsync(
            IEnumerable<ITimedObject?> timedObjects,
            CancellationToken cancellationToken = default)
        {
            ThrowIfArgument.IsNull(nameof(timedObjects), timedObjects);

            EnterAsyncOperation();

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                foreach (var timedObject in timedObjects)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (timedObject != null)
                        await WriteObjectCoreAsync(timedObject, cancellationToken).ConfigureAwait(false);
                }

                cancellationToken.ThrowIfCancellationRequested();
            }
            finally
            {
                Volatile.Write(ref _asyncOperation, NoAsyncOperation);
            }
        }

        /// <inheritdoc cref="WriteObjects" path="/exception" />
        /// <summary>
        /// Writes asynchronously produced objects in non-descending time order.
        /// Cancellation or producer failure can leave partially written output.
        /// </summary>
        /// <param name="timedObjects">Objects to write; null elements are ignored.</param>
        /// <param name="cancellationToken">Token used to cancel enumeration and output.</param>
        /// <returns>A task representing writing.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="timedObjects"/> is <c>null</c>.</exception>
        /// <exception cref="ObjectDisposedException">This writer or its underlying token writer is disposed.</exception>
        /// <exception cref="InvalidOperationException">Another asynchronous operation is in progress.</exception>
        /// <exception cref="OperationCanceledException">The operation was canceled.</exception>
        public async Task WriteObjectsAsync(
            IAsyncEnumerable<ITimedObject?> timedObjects,
            CancellationToken cancellationToken = default)
        {
            ThrowIfArgument.IsNull(nameof(timedObjects), timedObjects);

            EnterAsyncOperation();

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                await foreach (var timedObject in timedObjects.WithCancellation(cancellationToken).ConfigureAwait(false))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (timedObject != null)
                        await WriteObjectCoreAsync(timedObject, cancellationToken).ConfigureAwait(false);
                }

                cancellationToken.ThrowIfCancellationRequested();
            }
            finally
            {
                Volatile.Write(ref _asyncOperation, NoAsyncOperation);
            }
        }

        /// <summary>
        /// Emits deferred events asynchronously without disposing the supplied token writer.
        /// The token writer must subsequently be completed or disposed by its owner.
        /// </summary>
        /// <returns>A task representing disposal.</returns>
        /// <exception cref="ObjectDisposedException">The underlying token writer is disposed while deferred events remain.</exception>
        /// <exception cref="InvalidOperationException">
        /// Another asynchronous operation is in progress, or the underlying token writer has no open track.
        /// </exception>
        /// <exception cref="System.IO.IOException">An I/O error occurred while writing deferred events.</exception>
        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;

            EnterAsyncOperation();

            try
            {
                await FlushCoreAsync(CancellationToken.None).ConfigureAwait(false);
                _disposed = true;
            }
            finally
            {
                Volatile.Write(ref _asyncOperation, NoAsyncOperation);
            }
        }

        private async ValueTask WriteObjectCoreAsync(
            ITimedObject timedObject,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var time = timedObject.Time;
            if (time < _tokensWriter.CurrentTime)
                throw new InvalidOperationException("Object's time is less than the current time of the underlying writer.");

            while (_timedEvents.First != null && _timedEvents.First.Value.Time <= time)
            {
                await WriteTimedEventAsync(_timedEvents.First.Value, cancellationToken).ConfigureAwait(false);
                _timedEvents.RemoveFirst();
            }

            var events = GetObjectTimedEvents(timedObject);
            var index = 0;

            while (index < events.Length && events[index].Time <= time)
            {
                await WriteTimedEventAsync(events[index], cancellationToken).ConfigureAwait(false);
                index++;
            }

            if (index < events.Length)
                SaveTimedEvents(events, index);
        }

        private async ValueTask WriteTimedEventAsync(
            TimedEvent timedEvent,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var midiEvent = timedEvent.Event;
            midiEvent.DeltaTime = timedEvent.Time - _tokensWriter.CurrentTime;
            await _tokensWriter.WriteEventAsync(midiEvent, cancellationToken).ConfigureAwait(false);
        }

        private async ValueTask FlushPendingAsync(CancellationToken cancellationToken)
        {
            if (_disposed)
                return;

            EnterAsyncOperation();

            try
            {
                await FlushCoreAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _asyncOperation, NoAsyncOperation);
            }
        }

        private async ValueTask FlushCoreAsync(CancellationToken cancellationToken)
        {
            while (_timedEvents.First != null)
            {
                await WriteTimedEventAsync(_timedEvents.First.Value, cancellationToken).ConfigureAwait(false);
                _timedEvents.RemoveFirst();
            }
        }

        private void EnterAsyncOperation()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(TimedObjectsWriter));

            if (Interlocked.CompareExchange(ref _asyncOperation, AsyncOperationInProgress, NoAsyncOperation) != NoAsyncOperation)
                throw new InvalidOperationException("Another asynchronous operation is already in progress.");
        }

        private void EnsureNoAsyncOperation()
        {
            if (Volatile.Read(ref _asyncOperation) != NoAsyncOperation)
                throw new InvalidOperationException("An asynchronous operation is already in progress.");
        }

        #endregion
    }
}
