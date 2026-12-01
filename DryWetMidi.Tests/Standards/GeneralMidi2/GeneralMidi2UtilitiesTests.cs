using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Standards;
using Melanchall.DryWetMidi.Tests.Utilities;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.ComponentModel;
using System.Linq;

namespace Melanchall.DryWetMidi.Tests.Standards
{
    [TestFixture]
    public sealed class GeneralMidi2UtilitiesTests
    {
        #region Test methods

        [Test]
        public void GetProgramEvents()
        {
            var channel = (FourBitNumber)3;
            var programEvents = GeneralMidi2Program.AcousticGrandPianoDark.GetProgramEvents(channel).ToArray();

            MidiAsserts.AreEqual(
                new MidiEvent[]
                {
                    new ControlChangeEvent(ControlName.BankSelect.AsSevenBitNumber(), (SevenBitNumber)0x79) { Channel = channel },
                    new ControlChangeEvent(ControlName.LsbForBankSelect.AsSevenBitNumber(), (SevenBitNumber)0x02) { Channel = channel },
                    new ProgramChangeEvent((SevenBitNumber)0x00) { Channel = channel }
                },
                programEvents,
                true,
                "Invalid events.");
        }

        [Test]
        public void GetProgramEvents_AllPrograms([Values] GeneralMidi2Program program)
        {
            var channel = (FourBitNumber)5;
            var programEvents = program.GetProgramEvents(channel).ToArray();

            ClassicAssert.AreEqual(3, programEvents.Length, "Invalid events count.");

            var bankMsbEvent = programEvents[0] as ControlChangeEvent;
            ClassicAssert.IsNotNull(bankMsbEvent, "First event is not Control Change.");
            ClassicAssert.AreEqual(ControlName.BankSelect.AsSevenBitNumber(), bankMsbEvent.ControlNumber, "First event is not Bank Select.");
            ClassicAssert.AreEqual((SevenBitNumber)0x79, bankMsbEvent.ControlValue, "Invalid bank MSB.");
            ClassicAssert.AreEqual(channel, bankMsbEvent.Channel, "Invalid channel of Bank Select event.");

            var bankLsbEvent = programEvents[1] as ControlChangeEvent;
            ClassicAssert.IsNotNull(bankLsbEvent, "Second event is not Control Change.");
            ClassicAssert.AreEqual(ControlName.LsbForBankSelect.AsSevenBitNumber(), bankLsbEvent.ControlNumber, "Second event is not LSB for Bank Select.");
            ClassicAssert.AreEqual(channel, bankLsbEvent.Channel, "Invalid channel of LSB for Bank Select event.");

            var programChangeEvent = programEvents[2] as ProgramChangeEvent;
            ClassicAssert.IsNotNull(programChangeEvent, "Third event is not Program Change.");
            ClassicAssert.AreEqual(channel, programChangeEvent.Channel, "Invalid channel of Program Change event.");

            ClassicAssert.IsTrue(
                Enum.IsDefined(typeof(GeneralMidiProgram), (GeneralMidiProgram)(byte)programChangeEvent.ProgramNumber),
                "Program number doesn't correspond to a General MIDI program.");
        }

        [Test]
        public void GetProgramEvents_Variation()
        {
            var channel = (FourBitNumber)3;
            var programEvents = GeneralMidi2Program.AcousticGuitarNylonKeyOff.GetProgramEvents(channel).ToArray();

            MidiAsserts.AreEqual(
                new MidiEvent[]
                {
                    new ControlChangeEvent(ControlName.BankSelect.AsSevenBitNumber(), (SevenBitNumber)0x79) { Channel = channel },
                    new ControlChangeEvent(ControlName.LsbForBankSelect.AsSevenBitNumber(), (SevenBitNumber)0x02) { Channel = channel },
                    new ProgramChangeEvent(GeneralMidiProgram.AcousticGuitar1.AsSevenBitNumber()) { Channel = channel }
                },
                programEvents,
                true,
                "Invalid events.");
        }

        [Test]
        public void GetProgramEvents_GeneralMidiProgramsHaveZeroBankLsb()
        {
            var channel = (FourBitNumber)0;
            var programs = Enum
                .GetValues(typeof(GeneralMidi2Program))
                .Cast<GeneralMidi2Program>()
                .ToArray();

            var programNumbersWithZeroBankLsb = programs
                .Select(program => program.GetProgramEvents(channel).ToArray())
                .Where(events => ((ControlChangeEvent)events[1]).ControlValue == 0)
                .Select(events => (byte)((ProgramChangeEvent)events[2]).ProgramNumber)
                .OrderBy(programNumber => programNumber)
                .ToArray();

            CollectionAssert.AreEqual(
                Enumerable.Range(0, SevenBitNumber.MaxValue + 1).Select(programNumber => (byte)programNumber).ToArray(),
                programNumbersWithZeroBankLsb,
                "Each General MIDI program must have exactly one General MIDI Level 2 program with zero bank LSB.");
        }

        [Test]
        public void GetProgramEvents_UniqueBankAndProgram()
        {
            var channel = (FourBitNumber)0;
            var programs = Enum
                .GetValues(typeof(GeneralMidi2Program))
                .Cast<GeneralMidi2Program>()
                .ToArray();

            var bankAndProgramNumbers = programs
                .Select(program => program.GetProgramEvents(channel).ToArray())
                .Select(events => (
                    BankLsb: ((ControlChangeEvent)events[1]).ControlValue,
                    ProgramNumber: ((ProgramChangeEvent)events[2]).ProgramNumber))
                .ToArray();

            ClassicAssert.AreEqual(
                programs.Length,
                bankAndProgramNumbers.Distinct().Count(),
                "Some programs share the same bank and program number.");
        }

        [Test]
        public void GetProgramEvents_InvalidProgram()
        {
            ClassicAssert.Throws<InvalidEnumArgumentException>(
                () => ((GeneralMidi2Program)int.MaxValue).GetProgramEvents((FourBitNumber)0),
                "No exception on invalid program.");
        }

        [Test]
        public void GetPercussionSetEvents([Values] GeneralMidi2PercussionSet percussionSet)
        {
            var channel = (FourBitNumber)3;
            var programEvents = percussionSet.GetPercussionSetEvents(channel).ToArray();

            MidiAsserts.AreEqual(
                new MidiEvent[]
                {
                    new ControlChangeEvent(ControlName.BankSelect.AsSevenBitNumber(), (SevenBitNumber)0x78) { Channel = channel },
                    new ControlChangeEvent(ControlName.LsbForBankSelect.AsSevenBitNumber(), (SevenBitNumber)0x00) { Channel = channel },
                    new ProgramChangeEvent((SevenBitNumber)(byte)percussionSet) { Channel = channel }
                },
                programEvents,
                true,
                "Invalid events.");
        }

        [Test]
        public void GetPercussionSetEvents_InvalidPercussionSet()
        {
            ClassicAssert.Throws<InvalidEnumArgumentException>(
                () => ((GeneralMidi2PercussionSet)byte.MaxValue).GetPercussionSetEvents((FourBitNumber)0),
                "No exception on invalid percussion set.");
        }

        [Test]
        public void GetProgramEvent_PercussionSet([Values] GeneralMidi2PercussionSet percussionSet)
        {
            foreach (var channel in FourBitNumber.Values)
            {
                var programEvent = percussionSet.GetProgramEvent(channel);

                MidiAsserts.AreEqual(
                    new ProgramChangeEvent((SevenBitNumber)(byte)percussionSet) { Channel = channel },
                    programEvent,
                    true,
                    $"Invalid event for channel {channel}.");
            }
        }

        [Test]
        public void GetProgramEvent_InvalidPercussionSet()
        {
            ClassicAssert.Throws<InvalidEnumArgumentException>(
                () => ((GeneralMidi2PercussionSet)byte.MaxValue).GetProgramEvent((FourBitNumber)0),
                "No exception on invalid percussion set.");
        }

        [Test]
        public void AsSevenBitNumber_PercussionSet([Values] GeneralMidi2PercussionSet percussionSet)
        {
            ClassicAssert.AreEqual(
                (byte)percussionSet,
                (byte)percussionSet.AsSevenBitNumber(),
                "Invalid seven-bit number.");
        }

        [Test]
        public void AsSevenBitNumber_InvalidPercussionSet()
        {
            ClassicAssert.Throws<InvalidEnumArgumentException>(
                () => ((GeneralMidi2PercussionSet)byte.MaxValue).AsSevenBitNumber(),
                "No exception on invalid percussion set.");
        }

        [Test]
        public void Percussion_AnalogPercussion() => CheckPercussion<GeneralMidi2AnalogPercussion>(
            GeneralMidi2Utilities.AsSevenBitNumber,
            GeneralMidi2Utilities.GetNoteOnEvent,
            GeneralMidi2Utilities.GetNoteOffEvent);

        [Test]
        public void Percussion_BrushPercussion() => CheckPercussion<GeneralMidi2BrushPercussion>(
            GeneralMidi2Utilities.AsSevenBitNumber,
            GeneralMidi2Utilities.GetNoteOnEvent,
            GeneralMidi2Utilities.GetNoteOffEvent);

        [Test]
        public void Percussion_ElectronicPercussion() => CheckPercussion<GeneralMidi2ElectronicPercussion>(
            GeneralMidi2Utilities.AsSevenBitNumber,
            GeneralMidi2Utilities.GetNoteOnEvent,
            GeneralMidi2Utilities.GetNoteOffEvent);

        [Test]
        public void Percussion_JazzPercussion() => CheckPercussion<GeneralMidi2JazzPercussion>(
            GeneralMidi2Utilities.AsSevenBitNumber,
            GeneralMidi2Utilities.GetNoteOnEvent,
            GeneralMidi2Utilities.GetNoteOffEvent);

        [Test]
        public void Percussion_OrchestraPercussion() => CheckPercussion<GeneralMidi2OrchestraPercussion>(
            GeneralMidi2Utilities.AsSevenBitNumber,
            GeneralMidi2Utilities.GetNoteOnEvent,
            GeneralMidi2Utilities.GetNoteOffEvent);

        [Test]
        public void Percussion_PowerPercussion() => CheckPercussion<GeneralMidi2PowerPercussion>(
            GeneralMidi2Utilities.AsSevenBitNumber,
            GeneralMidi2Utilities.GetNoteOnEvent,
            GeneralMidi2Utilities.GetNoteOffEvent);

        [Test]
        public void Percussion_RoomPercussion() => CheckPercussion<GeneralMidi2RoomPercussion>(
            GeneralMidi2Utilities.AsSevenBitNumber,
            GeneralMidi2Utilities.GetNoteOnEvent,
            GeneralMidi2Utilities.GetNoteOffEvent);

        [Test]
        public void Percussion_SfxPercussion() => CheckPercussion<GeneralMidi2SfxPercussion>(
            GeneralMidi2Utilities.AsSevenBitNumber,
            GeneralMidi2Utilities.GetNoteOnEvent,
            GeneralMidi2Utilities.GetNoteOffEvent);

        [Test]
        public void Percussion_StandardPercussion() => CheckPercussion<GeneralMidi2StandardPercussion>(
            GeneralMidi2Utilities.AsSevenBitNumber,
            GeneralMidi2Utilities.GetNoteOnEvent,
            GeneralMidi2Utilities.GetNoteOffEvent);

        #endregion

        #region Private methods

        private static void CheckPercussion<TPercussion>(
            Func<TPercussion, SevenBitNumber> asSevenBitNumber,
            Func<TPercussion, SevenBitNumber, FourBitNumber, NoteOnEvent> getNoteOnEvent,
            Func<TPercussion, SevenBitNumber, FourBitNumber, NoteOffEvent> getNoteOffEvent)
            where TPercussion : struct, Enum
        {
            var percussions = Enum
                .GetValues(typeof(TPercussion))
                .Cast<TPercussion>()
                .ToArray();
            var velocity = (SevenBitNumber)100;

            foreach (var percussion in percussions)
            {
                var noteNumber = (byte)Convert.ToInt32(percussion);
                ClassicAssert.AreEqual(
                    noteNumber,
                    (byte)asSevenBitNumber(percussion),
                    $"Invalid seven-bit number for {percussion}.");

                foreach (var channel in FourBitNumber.Values)
                {
                    MidiAsserts.AreEqual(
                        new NoteOnEvent((SevenBitNumber)noteNumber, velocity) { Channel = channel },
                        getNoteOnEvent(percussion, velocity, channel),
                        true,
                        $"Invalid Note On event for {percussion} on channel {channel}.");

                    MidiAsserts.AreEqual(
                        new NoteOffEvent((SevenBitNumber)noteNumber, velocity) { Channel = channel },
                        getNoteOffEvent(percussion, velocity, channel),
                        true,
                        $"Invalid Note Off event for {percussion} on channel {channel}.");
                }
            }

            var invalidPercussion = (TPercussion)Enum.ToObject(typeof(TPercussion), byte.MaxValue);

            ClassicAssert.Throws<InvalidEnumArgumentException>(
                () => asSevenBitNumber(invalidPercussion),
                "No exception on converting invalid percussion to seven-bit number.");

            ClassicAssert.Throws<InvalidEnumArgumentException>(
                () => getNoteOnEvent(invalidPercussion, velocity, (FourBitNumber)0),
                "No exception on getting Note On event for invalid percussion.");

            ClassicAssert.Throws<InvalidEnumArgumentException>(
                () => getNoteOffEvent(invalidPercussion, velocity, (FourBitNumber)0),
                "No exception on getting Note Off event for invalid percussion.");
        }

        #endregion
    }
}
