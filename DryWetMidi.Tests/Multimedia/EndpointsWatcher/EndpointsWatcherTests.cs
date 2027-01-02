using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Configuration;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Multimedia;
using Melanchall.DryWetMidi.Tests.Attributes;
using Melanchall.DryWetMidi.Tests.Utilities;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Melanchall.DryWetMidi.Tests.Multimedia
{
    [TestFixture]
    [EndpointsWatcherApiRequired]
    [VirtualDeviceApiRequired]
    public sealed partial class EndpointsWatcherTests
    {
        #region Test methods

        [Test]
        public void CheckEndpointAddedRemoved()
        {
            WaitPreviousNotifications();

            Action<TestCheckpoints> check = checkpoints =>
            {
                var addedEndpoints = new List<MidiEndpoint>();
                var removedEndpoints = new List<MidiEndpoint>();

                EventHandler<EndpointAddedRemovedEventArgs> addedHandler = (_, e) =>
                {
                    addedEndpoints.Add(e.Endpoint);

#if TEST
                    e.Endpoint.TestCheckpoints = checkpoints;
#endif
                };

                EndpointsWatcher.Instance.EndpointAdded += addedHandler;

                EventHandler<EndpointAddedRemovedEventArgs> removedHandler = (_, e) =>
                {
                    removedEndpoints.Add(e.Endpoint);

#if TEST
                    e.Endpoint.TestCheckpoints = checkpoints;
#endif
                };

                EndpointsWatcher.Instance.EndpointRemoved += removedHandler;

                var deviceName = "VD10";
                var timeout = DevicesUtilities.EndpointsSearchTimeout;

                using (var virtualDevice = VirtualDevice.Create(deviceName))
                {
                    var added = WaitOperations.Wait(() => addedEndpoints.Count >= 2, timeout);
                    ClassicAssert.IsTrue(added, $"Endpoints weren't added for [{timeout}].");

                    ClassicAssert.AreEqual(2, addedEndpoints.Count, $"Invalid count of added endpoints ({string.Join(", ", addedEndpoints.Select(d => $"{d.Context}"))}).");

                    var firstAddedEndpoint = addedEndpoints.First();
                    ClassicAssert.IsInstanceOf<InputEndpoint>(firstAddedEndpoint, "Invalid type of the first added endpoint.");
                    ClassicAssert.AreEqual(deviceName, firstAddedEndpoint.Name, "Invalid name of the first added endpoint.");
                    ClassicAssert.AreEqual("Input endpoint (from 'Endpoint added' notification)", firstAddedEndpoint.ToString(), "Added input endpoint string representation is invalid.");

                    var lastAddedEndpoint = addedEndpoints.Last();
                    ClassicAssert.IsInstanceOf<OutputEndpoint>(lastAddedEndpoint, "Invalid type of the last added endpoint.");
                    ClassicAssert.AreEqual(deviceName, lastAddedEndpoint.Name, "Invalid name of the last added endpoint.");
                    ClassicAssert.AreEqual("Output endpoint (from 'Endpoint added' notification)", lastAddedEndpoint.ToString(), "Added output endpoint string representation is invalid.");
                }

                var removed = WaitOperations.Wait(() => removedEndpoints.Count >= 2, timeout);
                ClassicAssert.IsTrue(removed, $"Endpoints weren't removed for [{timeout}].");

                ClassicAssert.AreEqual(2, removedEndpoints.Count, "Invalid count of removed endpoints.");

                var firstRemovedEndpoint = removedEndpoints.First();
                ClassicAssert.IsInstanceOf<InputEndpoint>(firstRemovedEndpoint, "Invalid type of the first removed endpoint.");
                ClassicAssert.AreEqual("Input endpoint (from 'Endpoint removed' notification)", firstRemovedEndpoint.ToString(), "Removed input endpoint string representation is invalid.");
                ClassicAssert.Throws<InvalidOperationException>(
                    () => { var name = firstRemovedEndpoint.Name; },
                    "Can get name of removed input endpoint.");
                ClassicAssert.Throws<InvalidOperationException>(
                    () => ((InputEndpoint)firstRemovedEndpoint).StartEventsListening(),
                    "Can start events listening on removed input endpoint.");

                var lastRemovedEndpoint = removedEndpoints.Last();
                ClassicAssert.IsInstanceOf<OutputEndpoint>(lastRemovedEndpoint, "Invalid type of the last removed endpoint.");
                ClassicAssert.AreEqual("Output endpoint (from 'Endpoint removed' notification)", lastRemovedEndpoint.ToString(), "Removed output endpoint string representation is invalid.");
                ClassicAssert.Throws<InvalidOperationException>(
                    () => { var name = lastRemovedEndpoint.Name; },
                    "Can get name of removed output endpoint.");
                ClassicAssert.Throws<InvalidOperationException>(
                    () => ((OutputEndpoint)lastRemovedEndpoint).SendEvent(new NoteOnEvent()),
                    "Can send event via removed output endpoint.");

                CollectionAssert.AreEquivalent(
                    addedEndpoints,
                    removedEndpoints,
                    "Removed endpoints are not equivalent to added endpoints.");

                EndpointsWatcher.Instance.EndpointAdded -= addedHandler;
                EndpointsWatcher.Instance.EndpointRemoved -= removedHandler;
            };

#if TEST
            var testCheckpoints = new TestCheckpoints();
            check(testCheckpoints);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var inA = testCheckpoints.GetCheckpointDataList(InputEndpointCheckpointsNames.ReleaseInfoHandleEntered);
            ClassicAssert.AreEqual(2, inA.Count, $"Invalid count of reached checkpoint [{InputEndpointCheckpointsNames.ReleaseInfoHandleEntered}].");

            var inB = testCheckpoints.GetCheckpointDataList(InputEndpointCheckpointsNames.InfoDeletedInReleaseInfoHandle);
            ClassicAssert.AreEqual(2, inB.Count, $"Invalid count of reached checkpoint [{InputEndpointCheckpointsNames.InfoDeletedInReleaseInfoHandle}].");

            var outA = testCheckpoints.GetCheckpointDataList(OutputEndpointCheckpointsNames.ReleaseInfoHandleEntered);
            ClassicAssert.AreEqual(2, outA.Count, $"Invalid count of reached checkpoint [{OutputEndpointCheckpointsNames.ReleaseInfoHandleEntered}].");
            
            var outB = testCheckpoints.GetCheckpointDataList(OutputEndpointCheckpointsNames.InfoDeletedInReleaseInfoHandle);
            ClassicAssert.AreEqual(2, outB.Count, $"Invalid count of reached checkpoint [{OutputEndpointCheckpointsNames.InfoDeletedInReleaseInfoHandle}].");
#else
            check(null);
#endif
        }

        [Test]
        public void PublicWatcherCallbacksCanEnumerateOpenSendAndDisposeEndpoints()
        {
            WaitPreviousNotifications();

            var survivingDevice = VirtualDevice.Create("WatcherSurvivor-" + Guid.NewGuid());
            var watchedName = "WatcherDevice-" + Guid.NewGuid();
            var addedEndpointsKeys = new ConcurrentDictionary<string, byte>();
            var removedEndpointsKeys = new ConcurrentDictionary<string, byte>();
            var callbackExceptions = new ConcurrentQueue<Exception>();
            var watcher = EndpointsWatcher.Instance;
            VirtualDevice watchedDevice = null;
            Task creationTask = null;
            Task removalTask = null;

            EventHandler<EndpointAddedRemovedEventArgs> addedHandler = (_, eventArgs) =>
            {
                try
                {
                    if (eventArgs.Endpoint.Name != watchedName)
                        return;

                    EnumeratePublicEndpoints();

                    var inputEndpoint = eventArgs.Endpoint as InputEndpoint;
                    if (inputEndpoint != null)
                    {
                        inputEndpoint.StartEventsListening();
                    }
                    else
                    {
                        var outputEndpoint = (OutputEndpoint)eventArgs.Endpoint;
                        outputEndpoint.PrepareForEventsSending();
                        outputEndpoint.SendEvent(new NoteOnEvent());
                    }

                    var endpointKey = GetEndpointKey(eventArgs.Endpoint);
                    eventArgs.Endpoint.Dispose();
                    addedEndpointsKeys.TryAdd(endpointKey, 0);
                }
                catch (Exception exception)
                {
                    callbackExceptions.Enqueue(exception);
                }
                finally
                {
                    DisposeCallbackEndpoint(eventArgs.Endpoint, callbackExceptions);
                }
            };

            EventHandler<EndpointAddedRemovedEventArgs> removedHandler = (_, eventArgs) =>
            {
                try
                {
                    var endpointKey = GetEndpointKey(eventArgs.Endpoint);
                    if (!addedEndpointsKeys.ContainsKey(endpointKey))
                        return;

                    EnumeratePublicEndpoints();

                    using (var inputEndpoint = InputEndpoint.GetByName(survivingDevice.Name))
                    using (var outputEndpoint = OutputEndpoint.GetByName(survivingDevice.Name))
                    {
                        inputEndpoint.StartEventsListening();
                        outputEndpoint.PrepareForEventsSending();
                        outputEndpoint.SendEvent(new NoteOnEvent());
                    }

                    eventArgs.Endpoint.Dispose();
                    removedEndpointsKeys.TryAdd(endpointKey, 0);
                }
                catch (Exception exception)
                {
                    callbackExceptions.Enqueue(exception);
                }
                finally
                {
                    DisposeCallbackEndpoint(eventArgs.Endpoint, callbackExceptions);
                }
            };

            watcher.EndpointAdded += addedHandler;
            watcher.EndpointRemoved += removedHandler;

            try
            {
                creationTask = Task.Run(() => watchedDevice = VirtualDevice.Create(watchedName));

                ClassicAssert.IsTrue(
                    creationTask.Wait(TimeSpan.FromSeconds(10)),
                    "Virtual creation blocked while a public Added handler reentered the native API.");
                ClassicAssert.IsTrue(
                    WaitOperations.Wait(() => addedEndpointsKeys.Count == 2 || !callbackExceptions.IsEmpty, TimeSpan.FromSeconds(10)),
                    "Added handlers did not finish enumeration, open, send and disposal within the bounded wait.");
                ClassicAssert.IsTrue(callbackExceptions.IsEmpty, $"Added callback failed: {string.Join("; ", callbackExceptions)}.");
                ClassicAssert.AreEqual(2, addedEndpointsKeys.Count, "Added callback did not exercise both input and output endpoints.");

                removalTask = Task.Run(() => watchedDevice.Dispose());

                ClassicAssert.IsTrue(
                    removalTask.Wait(TimeSpan.FromSeconds(10)),
                    "Virtual removal blocked while a public Removed handler reentered the native API.");
                ClassicAssert.IsTrue(
                    WaitOperations.Wait(() => removedEndpointsKeys.Count == 2 || !callbackExceptions.IsEmpty, TimeSpan.FromSeconds(10)),
                    "Removed handlers did not finish enumeration and surviving-endpoint operations within the bounded wait.");
                ClassicAssert.IsTrue(callbackExceptions.IsEmpty, $"Removed callback failed: {string.Join("; ", callbackExceptions)}.");
                ClassicAssert.AreEqual(2, removedEndpointsKeys.Count, "Removed callback did not exercise both endpoint directions.");
            }
            finally
            {
                watcher.EndpointAdded -= addedHandler;
                watcher.EndpointRemoved -= removedHandler;

                // Native reentrancy failures must not turn teardown into an unbounded wait.
                if ((creationTask == null || creationTask.IsCompleted) &&
                    (removalTask == null || removalTask.IsCompleted))
                {
                    var cleanupTask = Task.Run(() =>
                    {
                        watchedDevice?.Dispose();
                        survivingDevice.Dispose();
                    });

                    ClassicAssert.IsTrue(
                        cleanupTask.Wait(TimeSpan.FromSeconds(10)),
                        "Watcher cleanup blocked after handlers were detached.");
                }
                else
                {
                    var outstandingTask = removalTask ?? creationTask;
                    outstandingTask.ContinueWith(_ =>
                    {
                        watchedDevice?.Dispose();
                        survivingDevice.Dispose();
                    });
                }
            }
        }

        [Test]
        public void CheckEndpointAdded()
        {
            WaitPreviousNotifications();

            var addedEndpoints1 = new List<MidiEndpoint>();
            var addedEndpoints2 = new List<MidiEndpoint>();

            EventHandler<EndpointAddedRemovedEventArgs> addedHandler1 = (_, e) => addedEndpoints1.Add(e.Endpoint);
            EventHandler<EndpointAddedRemovedEventArgs> addedHandler2 = (_, e) => addedEndpoints2.Add(e.Endpoint);

            EndpointsWatcher.Instance.EndpointAdded += addedHandler1;
            EndpointsWatcher.Instance.EndpointAdded += addedHandler2;

            var deviceName = DevicesUtilities.GetVirtualDeviceName();
            var timeout = DevicesUtilities.EndpointsSearchTimeout;

            using (var virtualDevice = VirtualDevice.Create(deviceName))
            {
                var added1 = WaitOperations.Wait(() => addedEndpoints1.Count >= 2, timeout);
                var added2 = WaitOperations.Wait(() => addedEndpoints2.Count >= 2, timeout);
                ClassicAssert.IsTrue(added1, $"[A] Endpoints weren't added for [{timeout}] on first collection.");
                ClassicAssert.AreEqual(2, addedEndpoints1.Count, $"[A] Invalid first count of added endpoints.");
                ClassicAssert.IsTrue(added2, $"[A] Endpoints weren't added for [{timeout}] on second collection.");
                ClassicAssert.AreEqual(2, addedEndpoints2.Count, $"[A] Invalid second count of added endpoints.");

                ClassicAssert.IsTrue(
                    addedEndpoints1.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                    "[A] Some added endpoints have invalid IDs on first collection.");
                ClassicAssert.IsTrue(
                    addedEndpoints2.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                    "[A] Some added endpoints have invalid IDs on second collection.");
            }

            EndpointsWatcher.Instance.EndpointAdded -= addedHandler1;
            addedEndpoints1.Clear();
            addedEndpoints2.Clear();

            using (var virtualDevice = VirtualDevice.Create(deviceName))
            {
                var added1 = WaitOperations.Wait(() => addedEndpoints1.Count > 0, timeout);
                var added2 = WaitOperations.Wait(() => addedEndpoints2.Count >= 2, timeout);
                ClassicAssert.IsFalse(added1, $"[B] Endpoints were added on first collection.");
                ClassicAssert.AreEqual(0, addedEndpoints1.Count, $"[B] Invalid first count of added endpoints.");
                ClassicAssert.IsTrue(added2, $"[B] Endpoints weren't added for [{timeout}] on second collection.");
                ClassicAssert.AreEqual(2, addedEndpoints2.Count, $"[B] Invalid second count of added endpoints.");

                ClassicAssert.IsTrue(
                    addedEndpoints1.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                    "[B] Some added endpoints have invalid IDs on first collection.");
                ClassicAssert.IsTrue(
                    addedEndpoints2.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                    "[B] Some added endpoints have invalid IDs on second collection.");
            }

            EndpointsWatcher.Instance.EndpointAdded -= addedHandler2;
            addedEndpoints1.Clear();
            addedEndpoints2.Clear();

            using (var virtualDevice = VirtualDevice.Create(deviceName))
            {
                var added1 = WaitOperations.Wait(() => addedEndpoints1.Count > 0, timeout);
                var added2 = WaitOperations.Wait(() => addedEndpoints2.Count > 0, timeout);
                ClassicAssert.IsFalse(added1, $"[C] Endpoints were added on first collection.");
                ClassicAssert.AreEqual(0, addedEndpoints1.Count, $"[C] Invalid first count of added endpoints.");
                ClassicAssert.IsFalse(added2, $"[C] Endpoints were added on second collection.");
                ClassicAssert.AreEqual(0, addedEndpoints2.Count, $"[C] Invalid second count of added endpoints.");

                ClassicAssert.IsTrue(
                    addedEndpoints1.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                    "[C] Some added endpoints have invalid IDs on first collection.");
                ClassicAssert.IsTrue(
                    addedEndpoints2.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                    "[C] Some added endpoints have invalid IDs on second collection.");
            }
        }

        [Test]
        public void CheckEndpointRemoved()
        {
            WaitPreviousNotifications();

            var removedEndpoints1 = new List<MidiEndpoint>();
            var removedEndpoints2 = new List<MidiEndpoint>();

            EventHandler<EndpointAddedRemovedEventArgs> removedHandler1 = (_, e) => removedEndpoints1.Add(e.Endpoint);
            EventHandler<EndpointAddedRemovedEventArgs> removedHandler2 = (_, e) => removedEndpoints2.Add(e.Endpoint);

            EndpointsWatcher.Instance.EndpointRemoved += removedHandler1;
            EndpointsWatcher.Instance.EndpointRemoved += removedHandler2;

            var deviceName = DevicesUtilities.GetVirtualDeviceName();
            var timeout = DevicesUtilities.EndpointsSearchTimeout;

            Thread.Sleep(5000);
            removedEndpoints1.Clear();
            removedEndpoints2.Clear();

            var addedCount = 0;
            EndpointsWatcher.Instance.EndpointAdded += (_, e) => addedCount++;

            using (var virtualDevice = VirtualDevice.Create(deviceName))
            {
                DevicesUtilities.WaitVirtualDeviceCreated(deviceName);
                WaitOperations.Wait(() => addedCount == 2, timeout);
            }

            var removed1 = WaitOperations.Wait(() => removedEndpoints1.Count >= 2, timeout);
            var removed2 = WaitOperations.Wait(() => removedEndpoints2.Count >= 2, timeout);
            ClassicAssert.IsTrue(removed1, $"[A] Endpoints weren't removed for [{timeout}] on first collection.");
            ClassicAssert.AreEqual(2, removedEndpoints1.Count, $"[A] Invalid first count of removed endpoints.");
            ClassicAssert.IsTrue(removed2, $"[A] Endpoints weren't removed for [{timeout}] on second collection.");
            ClassicAssert.AreEqual(2, removedEndpoints2.Count, $"[A] Invalid second count of removed endpoints.");

            ClassicAssert.IsTrue(
                removedEndpoints1.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                "[A] Some removed endpoints have invalid IDs on first collection.");
            ClassicAssert.IsTrue(
                removedEndpoints2.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                "[A] Some removed endpoints have invalid IDs on second collection.");

            EndpointsWatcher.Instance.EndpointRemoved -= removedHandler1;

            removedEndpoints1.Clear();
            removedEndpoints2.Clear();

            using (var virtualDevice = VirtualDevice.Create(deviceName))
            {
                DevicesUtilities.WaitVirtualDeviceCreated(deviceName);
                WaitOperations.Wait(() => addedCount == 4, timeout);
            }

            removed1 = WaitOperations.Wait(() => removedEndpoints1.Count > 0, timeout);
            removed2 = WaitOperations.Wait(() => removedEndpoints2.Count >= 2, timeout);
            ClassicAssert.IsFalse(removed1, $"[B] Endpoints were removed on first collection.");
            ClassicAssert.AreEqual(0, removedEndpoints1.Count, $"[B] Invalid first count of removed endpoints.");
            ClassicAssert.IsTrue(removed2, $"[B] Endpoints weren't removed for [{timeout}] on second collection.");
            ClassicAssert.AreEqual(2, removedEndpoints2.Count, $"[B] Invalid second count of removed endpoints.");

            ClassicAssert.IsTrue(
                removedEndpoints1.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                "[B] Some removed endpoints have invalid IDs on first collection.");
            ClassicAssert.IsTrue(
                removedEndpoints2.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                "[B] Some removed endpoints have invalid IDs on second collection.");

            EndpointsWatcher.Instance.EndpointRemoved -= removedHandler2;

            removedEndpoints1.Clear();
            removedEndpoints2.Clear();

            using (var virtualDevice = VirtualDevice.Create(deviceName))
            {
                DevicesUtilities.WaitVirtualDeviceCreated(deviceName);
                WaitOperations.Wait(() => addedCount == 6, timeout);
            }

            removed1 = WaitOperations.Wait(() => removedEndpoints1.Count > 0, timeout);
            removed2 = WaitOperations.Wait(() => removedEndpoints2.Count > 0, timeout);
            ClassicAssert.IsFalse(removed1, $"[C] Endpoints were removed on first collection.");
            ClassicAssert.AreEqual(0, removedEndpoints1.Count, $"[C] Invalid first count of removed endpoints.");
            ClassicAssert.IsFalse(removed2, $"[C] Endpoints were removed on second collection.");
            ClassicAssert.AreEqual(0, removedEndpoints2.Count, $"[C] Invalid second count of removed endpoints.");

            ClassicAssert.IsTrue(
                removedEndpoints1.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                "[C] Some removed endpoints have invalid IDs on first collection.");
            ClassicAssert.IsTrue(
                removedEndpoints2.All(e => !string.IsNullOrWhiteSpace(e.Id)),
                "[C] Some removed endpoints have invalid IDs on second collection.");
        }

        [Test]
        public void CheckEndpointsEqualityFromNotifications_StandaloneEndpoints()
        {
            WaitPreviousNotifications();

            var addedEndpoints = new List<MidiEndpoint>();
            var removedEndpoints = new List<MidiEndpoint>();

            EventHandler<EndpointAddedRemovedEventArgs> addedHandler = (_, e) => addedEndpoints.Add(e.Endpoint);
            EndpointsWatcher.Instance.EndpointAdded += addedHandler;

            EventHandler<EndpointAddedRemovedEventArgs> removedHandler = (_, e) => removedEndpoints.Add(e.Endpoint);
            EndpointsWatcher.Instance.EndpointRemoved += removedHandler;

            var deviceName = DevicesUtilities.GetVirtualDeviceName();
            var timeout = DevicesUtilities.EndpointsSearchTimeout;

            using (var virtualDevice = VirtualDevice.Create(deviceName))
            {
                var added = WaitOperations.Wait(() => addedEndpoints.Count >= 2, timeout);
                ClassicAssert.IsTrue(added, $"Endpoints weren't added for [{timeout}].");
                ClassicAssert.AreEqual(2, addedEndpoints.Count, $"Invalid count of added endpoints.");

                using (var inputEndpoint = InputEndpoint.GetByName(deviceName))
                using (var outputEndpoint = OutputEndpoint.GetByName(deviceName))
                {
                    ClassicAssert.IsTrue(addedEndpoints.Contains(inputEndpoint), "Added endpoints don't contain input endpoint.");
                    ClassicAssert.IsTrue(addedEndpoints.Contains(outputEndpoint), "Added endpoints don't contain output endpoint.");
                }
            }
        }

        [Test]
        public void CheckEndpointsEqualityFromNotifications_VirtualEndpoints()
        {
            WaitPreviousNotifications();

            var addedEndpoints = new List<MidiEndpoint>();
            var removedEndpoints = new List<MidiEndpoint>();

            EventHandler<EndpointAddedRemovedEventArgs> addedHandler = (_, e) => addedEndpoints.Add(e.Endpoint);
            EndpointsWatcher.Instance.EndpointAdded += addedHandler;

            EventHandler<EndpointAddedRemovedEventArgs> removedHandler = (_, e) => removedEndpoints.Add(e.Endpoint);
            EndpointsWatcher.Instance.EndpointRemoved += removedHandler;

            var deviceName = DevicesUtilities.GetVirtualDeviceName();
            var timeout = DevicesUtilities.EndpointsSearchTimeout;

            using (var virtualDevice = VirtualDevice.Create(deviceName))
            {
                var added = WaitOperations.Wait(() => addedEndpoints.Count >= 2, timeout);
                ClassicAssert.IsTrue(added, $"Endpoints weren't added for [{timeout}].");
                ClassicAssert.AreEqual(2, addedEndpoints.Count, $"Invalid count of added endpoints.");

                ClassicAssert.IsTrue(addedEndpoints.Contains(virtualDevice.InputEndpoint), "Added endpoints don't contain input endpoint.");
                ClassicAssert.IsTrue(addedEndpoints.Contains(virtualDevice.OutputEndpoint), "Added endpoints don't contain output endpoint.");
            }
        }

        #endregion

        #region Private methods

        private void WaitPreviousNotifications()
        {
            WaitOperations.Wait(TimeSpan.FromSeconds(5));
        }

        private static void EnumeratePublicEndpoints()
        {
            foreach (var inputEndpoint in InputEndpoint.GetAll())
            {
                inputEndpoint.Dispose();
            }

            foreach (var outputEndpoint in OutputEndpoint.GetAll())
            {
                outputEndpoint.Dispose();
            }
        }

        private static string GetEndpointKey(MidiEndpoint endpoint)
        {
            // Input and output endpoints of the same device can have the same ID
            // (for example, a duplex ALSA port on Linux), so the type is included
            return $"{endpoint.GetType().Name}:{endpoint.Id}";
        }

        private static void DisposeCallbackEndpoint(MidiEndpoint endpoint, ConcurrentQueue<Exception> callbackExceptions)
        {
            try
            {
                endpoint.Dispose();
            }
            catch (Exception exception)
            {
                callbackExceptions.Enqueue(exception);
            }
        }

        #endregion
    }
}
