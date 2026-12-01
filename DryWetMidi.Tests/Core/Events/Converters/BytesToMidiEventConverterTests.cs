using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Tests.Utilities;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace Melanchall.DryWetMidi.Tests.Core
{
    [TestFixture]
    public sealed class BytesToMidiEventConverterTests
    {
        #region Test methods

        [Test]
        public void Convert_StatusByte_DataBytes()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                Convert_StatusByte_DataBytes(
                    bytesToMidiEventConverter,
                    0x92,
                    new byte[] { 0x12, 0x56 },
                    new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                    {
                        Channel = (FourBitNumber)0x2
                    });
                Convert_StatusByte_DataBytes(
                    bytesToMidiEventConverter,
                    0xB3,
                    new byte[] { 0x23, 0x7F },
                    new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                    {
                        Channel = (FourBitNumber)0x3
                    });
            }
        }

        [Test]
        public void Convert_Bytes()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56 },
                    new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                    {
                        Channel = (FourBitNumber)0x2
                    });
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x90, 0x12, 0x00 },
                    new NoteOffEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                    {
                        Channel = (FourBitNumber)0x0
                    });
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xB3, 0x23, 0x7F },
                    new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                    {
                        Channel = (FourBitNumber)0x3
                    });
            }
        }

        [Test]
        public void Convert_Bytes_SilentNoteOnAsNoteOn()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.SilentNoteOnPolicy = SilentNoteOnPolicy.NoteOn;

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x00 },
                    new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                    {
                        Channel = (FourBitNumber)0x2
                    });
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xB3, 0x23, 0x7F },
                    new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                    {
                        Channel = (FourBitNumber)0x3
                    });
            }
        }

        [Test]
        public void Convert_Bytes_Offset_Length_1()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                var bytes = new byte[] { 0x92, 0x12, 0x56, 0xB3, 0x23, 0x7F };

                Convert_Bytes_Offset_Length(
                    bytesToMidiEventConverter,
                    bytes,
                    0,
                    3,
                    new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                    {
                        Channel = (FourBitNumber)0x2
                    });
                Convert_Bytes_Offset_Length(
                    bytesToMidiEventConverter,
                    bytes,
                    3,
                    3,
                    new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                    {
                        Channel = (FourBitNumber)0x3
                    });
            }
        }

        [Test]
        public void Convert_Bytes_Offset_Length_2([Values(0, 1, 2, 4, 8, 16)] int headSize, [Values(0, 1, 2, 4, 8, 16)] int tailSize)
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                var eventBytes = new byte[] { 0x92, 0x12, 0x56 };
                var bytes = new byte[headSize + eventBytes.Length + tailSize];
                Array.Copy(eventBytes, 0, bytes, headSize, eventBytes.Length);

                Convert_Bytes_Offset_Length(
                    bytesToMidiEventConverter,
                    bytes,
                    headSize,
                    eventBytes.Length,
                    new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                    {
                        Channel = (FourBitNumber)0x2
                    });
            }
        }

        [Test]
        public void Convert_ReadDeltaTimes()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.ReadDeltaTimes = true;

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x7A, 0x92, 0x12, 0x00 },
                    new NoteOffEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                    {
                        Channel = (FourBitNumber)0x2,
                        DeltaTime = 0x7A
                    });
            }
        }

        [Test]
        public void Convert_ReadDeltaTimes_Settings()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.ReadDeltaTimes = true;
                bytesToMidiEventConverter.SilentNoteOnPolicy = SilentNoteOnPolicy.NoteOn;

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x7A, 0x92, 0x12, 0x00 },
                    new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                    {
                        Channel = (FourBitNumber)0x2,
                        DeltaTime = 0x7A
                    });
            }
        }

        [Test]
        public void Convert_Bytes_BytesFormat_Device()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.BytesFormat = BytesFormat.Device;

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56 },
                    new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                    {
                        Channel = (FourBitNumber)0x2
                    });
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xF0, 0x29 }.Concat(Enumerable.Range(0, 40).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray(),
                    new NormalSysExEvent(new byte[] { 0x29 }.Concat(Enumerable.Range(0, 40).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray()));
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xF0, 0x79 }.Concat(Enumerable.Range(0, 120).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray(),
                    new NormalSysExEvent(new byte[] { 0x79 }.Concat(Enumerable.Range(0, 120).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray()));
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xF0, 0x63 }.Concat(Enumerable.Range(0, 98).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray(),
                    new NormalSysExEvent(new byte[] { 0x63 }.Concat(Enumerable.Range(0, 98).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray()));
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xF0, 0x63 }.Concat(Enumerable.Range(0, 98).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7, 0x92, 0x12, 0x56 }).ToArray(),
                    new NormalSysExEvent(new byte[] { 0x63 }.Concat(Enumerable.Range(0, 98).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray()));
            }
        }

        [Test]
        public void Convert_Bytes_BytesFormat_File()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.BytesFormat = BytesFormat.File;

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56 },
                    new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                    {
                        Channel = (FourBitNumber)0x2
                    });
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xF0, 0x29 }.Concat(Enumerable.Range(0, 40).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray(),
                    new NormalSysExEvent(Enumerable.Range(0, 40).Select(_ => (byte)0xA7).Concat(new byte[] { 0xF7 }).ToArray()));
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xF0, 0x79 }.Concat(Enumerable.Range(0, 120).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray(),
                    new NormalSysExEvent(Enumerable.Range(0, 120).Select(_ => (byte)0xA7).Concat(new byte[] { 0xF7 }).ToArray()));
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xF0, 0x63 }.Concat(Enumerable.Range(0, 98).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray(),
                    new NormalSysExEvent(Enumerable.Range(0, 98).Select(_ => (byte)0xA7).Concat(new byte[] { 0xF7 }).ToArray()));
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xF0, 0x63 }.Concat(Enumerable.Range(0, 98).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7, 0x92, 0x12, 0x56 }).ToArray(),
                    new NormalSysExEvent(Enumerable.Range(0, 98).Select(_ => (byte)0xA7).Concat(new byte[] { 0xF7 }).ToArray()));
            }
        }

        [Test]
        public void ConvertMultiple_Bytes()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56, 0x90, 0x12, 0x00, 0xB3, 0x23, 0x7F },
                    new MidiEvent[]
                    {
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                        {
                            Channel = (FourBitNumber)0x2
                        },
                        new NoteOffEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                        {
                            Channel = (FourBitNumber)0x0
                        },
                        new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                        {
                            Channel = (FourBitNumber)0x3
                        }
                    });
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_Offset_Length([Values(0, 1, 2, 4, 8, 16)] int headSize, [Values(0, 1, 2, 4, 8, 16)] int middleSize, [Values(0, 1, 2, 4, 8, 16)] int tailSize)
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                var firstEventBytes = new byte[] { 0x92, 0x12, 0x56 };
                var secondEventBytes = new byte[] { 0xB3, 0x23, 0x7F };
                
                var bytes = new byte[headSize + firstEventBytes.Length + middleSize + secondEventBytes.Length + tailSize];
                Array.Copy(firstEventBytes, 0, bytes, headSize, firstEventBytes.Length);
                Array.Copy(secondEventBytes, 0, bytes, headSize + firstEventBytes.Length + middleSize, secondEventBytes.Length);

                Convert_Bytes_Offset_Length(
                    bytesToMidiEventConverter,
                    bytes,
                    headSize,
                    firstEventBytes.Length,
                    new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                    {
                        Channel = (FourBitNumber)0x2
                    });
                Convert_Bytes_Offset_Length(
                    bytesToMidiEventConverter,
                    bytes,
                    headSize + firstEventBytes.Length + middleSize,
                    secondEventBytes.Length,
                    new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                    {
                        Channel = (FourBitNumber)0x3
                    });
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_BytesFormat_Device()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.BytesFormat = BytesFormat.Device;

                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56 }
                        .Concat(new byte[] { 0xF0, 0x29 })
                        .Concat(Enumerable.Range(0, 40).Select(_ => (byte)0xA7))
                        .Concat(new byte[] { 0xF7 })
                        .Concat(new byte[] { 0xF0, 0x79 })
                        .Concat(Enumerable.Range(0, 120).Select(_ => (byte)0xA7))
                        .Concat(new byte[] { 0xF7 })
                        .ToArray(),
                    new MidiEvent[]
                    {
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                        {
                            Channel = (FourBitNumber)0x2
                        },
                        new NormalSysExEvent(new byte[] { 0x29 }.Concat(Enumerable.Range(0, 40).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray()),
                        new NormalSysExEvent(new byte[] { 0x79 }.Concat(Enumerable.Range(0, 120).Select(_ => (byte)0xA7)).Concat(new byte[] { 0xF7 }).ToArray())
                    });
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_Offset_Length_BytesFormat_Device([Values(0, 1, 2, 4, 8, 16)] int headSize, [Values(0, 1, 2, 4, 8, 16)] int middleSize, [Values(0, 1, 2, 4, 8, 16)] int tailSize)
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.BytesFormat = BytesFormat.Device;

                var firstEventBytes = new byte[] { 0xF0, 0x12, 0x45, 0xF7 };
                var secondEventBytes = new byte[] { 0xF0, 0x23, 0xF7 };

                var bytes = new byte[headSize + firstEventBytes.Length + middleSize + secondEventBytes.Length + tailSize];
                Array.Copy(firstEventBytes, 0, bytes, headSize, firstEventBytes.Length);
                Array.Copy(secondEventBytes, 0, bytes, headSize + firstEventBytes.Length + middleSize, secondEventBytes.Length);

                Convert_Bytes_Offset_Length(
                    bytesToMidiEventConverter,
                    bytes,
                    headSize,
                    firstEventBytes.Length,
                    new NormalSysExEvent([0x12, 0x45, 0xF7]));
                Convert_Bytes_Offset_Length(
                    bytesToMidiEventConverter,
                    bytes,
                    headSize + firstEventBytes.Length + middleSize,
                    secondEventBytes.Length,
                    new NormalSysExEvent([0x23, 0xF7]));
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_BytesFormat_File()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.BytesFormat = BytesFormat.File;

                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56 }
                        .Concat(new byte[] { 0xF0, 0x29 })
                        .Concat(Enumerable.Range(0, 40).Select(_ => (byte)0xA7))
                        .Concat(new byte[] { 0xF7 })
                        .Concat(new byte[] { 0xF0, 0x79 })
                        .Concat(Enumerable.Range(0, 120).Select(_ => (byte)0xA7))
                        .Concat(new byte[] { 0xF7 })
                        .ToArray(),
                    new MidiEvent[]
                    {
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                        {
                            Channel = (FourBitNumber)0x2
                        },
                        new NormalSysExEvent(Enumerable.Range(0, 40).Select(_ => (byte)0xA7).Concat(new byte[] { 0xF7 }).ToArray()),
                        new NormalSysExEvent(Enumerable.Range(0, 120).Select(_ => (byte)0xA7).Concat(new byte[] { 0xF7 }).ToArray())
                    });
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_Offset_Length_BytesFormat_File([Values(0, 1, 2, 4, 8, 16)] int headSize, [Values(0, 1, 2, 4, 8, 16)] int middleSize, [Values(0, 1, 2, 4, 8, 16)] int tailSize)
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.BytesFormat = BytesFormat.File;

                var firstEventBytes = new byte[] { 0xF0, 0x03, 0x12, 0x45, 0xF7 };
                var secondEventBytes = new byte[] { 0xF0, 0x02, 0x23, 0xF7 };

                var bytes = new byte[headSize + firstEventBytes.Length + middleSize + secondEventBytes.Length + tailSize];
                Array.Copy(firstEventBytes, 0, bytes, headSize, firstEventBytes.Length);
                Array.Copy(secondEventBytes, 0, bytes, headSize + firstEventBytes.Length + middleSize, secondEventBytes.Length);

                Convert_Bytes_Offset_Length(
                    bytesToMidiEventConverter,
                    bytes,
                    headSize,
                    firstEventBytes.Length,
                    new NormalSysExEvent([0x12, 0x45, 0xF7]));
                Convert_Bytes_Offset_Length(
                    bytesToMidiEventConverter,
                    bytes,
                    headSize + firstEventBytes.Length + middleSize,
                    secondEventBytes.Length,
                    new NormalSysExEvent([0x23, 0xF7]));
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_DeltaTimes()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.ReadDeltaTimes = true;

                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x30, 0x92, 0x12, 0x56, 0x81, 0x00, 0x90, 0x12, 0x00, 0x00, 0xB3, 0x23, 0x7F },
                    new MidiEvent[]
                    {
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                        {
                            Channel = (FourBitNumber)0x2,
                            DeltaTime = 0x30
                        },
                        new NoteOffEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                        {
                            Channel = (FourBitNumber)0x0,
                            DeltaTime = 128
                        },
                        new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                        {
                            Channel = (FourBitNumber)0x3
                        }
                    });
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_RunningStatus()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56, 0x12, 0x65, 0x90, 0x12, 0x00, 0xB3, 0x23, 0x7F },
                    new MidiEvent[]
                    {
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                        {
                            Channel = (FourBitNumber)0x2
                        },
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x65)
                        {
                            Channel = (FourBitNumber)0x2
                        },
                        new NoteOffEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                        {
                            Channel = (FourBitNumber)0x0
                        },
                        new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                        {
                            Channel = (FourBitNumber)0x3
                        }
                    });
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_IncompleteEvent_Abort()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<NotEnoughBytesException>(
                    () => bytesToMidiEventConverter.ConvertMultiple(new byte[] { 0x92, 0x12, 0x56, 0x90 }),
                    "Exception is not thrown.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_IncompleteEvent_Ignore()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.NotEnoughBytesPolicy = NotEnoughBytesPolicy.Ignore;

                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56, 0x90, 0x12, 0x00, 0xB3 },
                    new MidiEvent[]
                    {
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                        {
                            Channel = (FourBitNumber)0x2
                        },
                        new NoteOffEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                        {
                            Channel = (FourBitNumber)0x0
                        }
                    });
            }
        }

        [Test]
        public void ConvertMultipleThenOne_Bytes()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56, 0x90, 0x12, 0x00, 0xB3, 0x23, 0x7F },
                    new MidiEvent[]
                    {
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                        {
                            Channel = (FourBitNumber)0x2
                        },
                        new NoteOffEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                        {
                            Channel = (FourBitNumber)0x0
                        },
                        new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                        {
                            Channel = (FourBitNumber)0x3
                        }
                    });

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56 },
                    new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                    {
                        Channel = (FourBitNumber)0x2
                    });

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x90, 0x12, 0x00 },
                    new NoteOffEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                    {
                        Channel = (FourBitNumber)0x0
                    });

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xB3, 0x23, 0x7F },
                    new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                    {
                        Channel = (FourBitNumber)0x3
                    });
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_ShortAfterLong()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56, 0x90, 0x12, 0x00, 0xB3, 0x23, 0x7F },
                    new MidiEvent[]
                    {
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                        {
                            Channel = (FourBitNumber)0x2
                        },
                        new NoteOffEvent((SevenBitNumber)0x12, (SevenBitNumber)0x00)
                        {
                            Channel = (FourBitNumber)0x0
                        },
                        new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7F)
                        {
                            Channel = (FourBitNumber)0x3
                        }
                    });

                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xB4, 0x23, 0x7A },
                    new MidiEvent[]
                    {
                        new ControlChangeEvent((SevenBitNumber)0x23, (SevenBitNumber)0x7A)
                        {
                            Channel = (FourBitNumber)0x4
                        }
                    });
            }
        }

        [Test]
        public void Convert_Bytes_ResetEvent()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.BytesFormat = BytesFormat.Device;

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xFF },
                    new ResetEvent());
            }
        }

        [Test]
        public void Convert_Bytes_MetaEvent()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.BytesFormat = BytesFormat.File;

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xFF, 0x2F, 0x00 },
                    new EndOfTrackEvent());
            }
        }

        [Test]
        public void Convert_Bytes_NullTextEncoding()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.BytesFormat = BytesFormat.File;
                bytesToMidiEventConverter.TextEncoding = null;

                var textBytes = Encoding.UTF8.GetBytes("Test▶▶▶");
                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xFF, 0x01, (byte)textBytes.Length }.Concat(textBytes).ToArray(),
                    new TextEvent(Encoding.ASCII.GetString(textBytes)));
            }
        }

        [TestCase(128)]
        [TestCase(byte.MaxValue)]
        public void Convert_InvalidSystemCommonEventParameterValue_Abort(byte parameterValue)
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                var exception = Assert.Throws<InvalidSystemCommonEventParameterValueException>(
                    () => bytesToMidiEventConverter.Convert(new byte[] { EventStatusBytes.SystemCommon.SongSelect, parameterValue }),
                    "No exception thrown");
                ClassicAssert.AreEqual(MidiEventType.SongSelect, exception.EventType, "Invalid event type.");
                ClassicAssert.AreEqual(parameterValue, exception.ComponentValue, "Invalid parameter value.");
            }
        }

        [TestCase(128)]
        [TestCase(byte.MaxValue)]
        public void Convert_InvalidSystemCommonEventParameterValue_SnapToLimits(byte parameterValue)
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.InvalidSystemCommonEventParameterValuePolicy = InvalidSystemCommonEventParameterValuePolicy.SnapToLimits;

                Convert_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { EventStatusBytes.SystemCommon.SongSelect, parameterValue },
                    new SongSelectEvent(SevenBitNumber.MaxValue));
            }
        }

        [Test]
        public void Convert_IncompleteEvent([Values] NotEnoughBytesPolicy notEnoughBytesPolicy)
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.NotEnoughBytesPolicy = notEnoughBytesPolicy;

                ClassicAssert.Throws<NotEnoughBytesException>(
                    () => bytesToMidiEventConverter.Convert(new byte[] { 0x90, 0x40 }),
                    "No exception on bytes.");

                ClassicAssert.Throws<NotEnoughBytesException>(
                    () => bytesToMidiEventConverter.Convert(new byte[] { 0x00, 0x90, 0x40, 0x00 }, 1, 2),
                    "No exception on sub-array of bytes.");

                ClassicAssert.Throws<NotEnoughBytesException>(
                    () => bytesToMidiEventConverter.Convert(0x90, new byte[] { 0x40 }),
                    "No exception on status byte and data bytes.");
            }
        }

        [Test]
        public void Convert_ReadDeltaTimes_IncompleteEvent()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.ReadDeltaTimes = true;

                ClassicAssert.Throws<NotEnoughBytesException>(
                    () => bytesToMidiEventConverter.Convert(new byte[] { 0x00 }),
                    "No exception on missing status byte.");
            }
        }

        [Test]
        public void Convert_StatusByte_EmptyDataBytes()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                Convert_StatusByte_DataBytes(
                    bytesToMidiEventConverter,
                    EventStatusBytes.SystemRealTime.TimingClock,
                    Array.Empty<byte>(),
                    new TimingClockEvent());

                Convert_StatusByte_DataBytes(
                    bytesToMidiEventConverter,
                    EventStatusBytes.SystemCommon.TuneRequest,
                    Array.Empty<byte>(),
                    new TuneRequestEvent());

                ClassicAssert.Throws<NotEnoughBytesException>(
                    () => bytesToMidiEventConverter.Convert(0x90, Array.Empty<byte>()),
                    "No exception on missing data bytes.");
            }
        }

        [Test]
        public void Convert_UnknownChannelEvent_Skip(
            [Values(
                UnknownChannelEventPolicy.SkipStatusByte,
                UnknownChannelEventPolicy.SkipStatusByteAndOneDataByte,
                UnknownChannelEventPolicy.SkipStatusByteAndTwoDataBytes)] UnknownChannelEventPolicy unknownChannelEventPolicy)
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.UnknownChannelEventPolicy = unknownChannelEventPolicy;

                ClassicAssert.Throws<InvalidOperationException>(
                    () => bytesToMidiEventConverter.Convert(new byte[] { 0xF4, 0x01, 0x02 }),
                    "No exception on bytes.");

                ClassicAssert.Throws<InvalidOperationException>(
                    () => bytesToMidiEventConverter.Convert(0xF4, new byte[] { 0x01, 0x02 }),
                    "No exception on status byte and data bytes.");
            }
        }

        [Test]
        public void ConvertMultiple_UnknownChannelEvent_SkipStatusByteAndTwoDataBytes()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.UnknownChannelEventPolicy = UnknownChannelEventPolicy.SkipStatusByteAndTwoDataBytes;

                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56, 0xF4, 0x01, 0x02, 0xC3, 0x05 },
                    new MidiEvent[]
                    {
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                        {
                            Channel = (FourBitNumber)0x2
                        },
                        new ProgramChangeEvent((SevenBitNumber)0x05)
                        {
                            Channel = (FourBitNumber)0x3
                        }
                    });
            }
        }

        [Test]
        public void ConvertMultiple_UnknownChannelEvent_UseCallback()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.UnknownChannelEventPolicy = UnknownChannelEventPolicy.UseCallback;
                bytesToMidiEventConverter.UnknownChannelEventCallback = (statusByte, channel) => UnknownChannelEventAction.SkipData(1);

                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xF4, 0x01, 0xC3, 0x05 },
                    new MidiEvent[]
                    {
                        new ProgramChangeEvent((SevenBitNumber)0x05)
                        {
                            Channel = (FourBitNumber)0x3
                        }
                    });
            }
        }

        [Test]
        public void ConvertMultiple_ReadDeltaTimes_UnknownChannelEvent_Skip()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.ReadDeltaTimes = true;
                bytesToMidiEventConverter.UnknownChannelEventPolicy = UnknownChannelEventPolicy.SkipStatusByte;

                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x0A, 0xF4, 0x03, 0xF5, 0x05, 0xC0, 0x01, 0x02, 0xC1, 0x03 },
                    new MidiEvent[]
                    {
                        new ProgramChangeEvent((SevenBitNumber)0x01)
                        {
                            DeltaTime = 18
                        },
                        new ProgramChangeEvent((SevenBitNumber)0x03)
                        {
                            Channel = (FourBitNumber)0x1,
                            DeltaTime = 2
                        }
                    });
            }
        }

        [Test]
        public void ConvertMultiple_UnknownChannelEvent_SkipBeyondEnd_Abort(
            [Values(
                UnknownChannelEventPolicy.SkipStatusByteAndOneDataByte,
                UnknownChannelEventPolicy.SkipStatusByteAndTwoDataBytes,
                UnknownChannelEventPolicy.UseCallback)] UnknownChannelEventPolicy unknownChannelEventPolicy)
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.UnknownChannelEventPolicy = unknownChannelEventPolicy;
                bytesToMidiEventConverter.UnknownChannelEventCallback = (statusByte, channel) => UnknownChannelEventAction.SkipData(3);

                ClassicAssert.Throws<NotEnoughBytesException>(
                    () => bytesToMidiEventConverter.ConvertMultiple(new byte[] { 0xC0, 0x01, 0xF4 }),
                    "No exception on skipping data beyond the end of bytes.");

                ClassicAssert.Throws<NotEnoughBytesException>(
                    () => bytesToMidiEventConverter.ConvertMultiple(new byte[] { 0xC0, 0x01, 0xF4, 0x02, 0x03, 0x04 }, 0, 3),
                    "No exception on skipping data beyond the end of sub-array of bytes.");
            }
        }

        [Test]
        public void ConvertMultiple_UnknownChannelEvent_SkipBeyondEnd_Ignore()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.NotEnoughBytesPolicy = NotEnoughBytesPolicy.Ignore;
                bytesToMidiEventConverter.UnknownChannelEventPolicy = UnknownChannelEventPolicy.SkipStatusByteAndTwoDataBytes;

                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0xC0, 0x01, 0xF4 },
                    new MidiEvent[]
                    {
                        new ProgramChangeEvent((SevenBitNumber)0x01)
                    });
            }
        }

        [Test]
        public void Convert_UnknownChannelEvent_UseCallback_NullCallback()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.UnknownChannelEventPolicy = UnknownChannelEventPolicy.UseCallback;

                ClassicAssert.Throws<InvalidOperationException>(
                    () => bytesToMidiEventConverter.Convert(new byte[] { 0xF4, 0x01 }),
                    "No exception on single event.");

                ClassicAssert.Throws<InvalidOperationException>(
                    () => bytesToMidiEventConverter.ConvertMultiple(new byte[] { 0xF4, 0x01 }),
                    "No exception on multiple events.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_IncompleteMetaEventSize_Abort()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<NotEnoughBytesException>(
                    () => bytesToMidiEventConverter.ConvertMultiple(new byte[] { 0x92, 0x12, 0x56, 0xFF, 0x01 }),
                    "Exception is not thrown.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_IncompleteMetaEventSize_Ignore()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.NotEnoughBytesPolicy = NotEnoughBytesPolicy.Ignore;

                ConvertMultiple_Bytes(
                    bytesToMidiEventConverter,
                    new byte[] { 0x92, 0x12, 0x56, 0xFF, 0x01 },
                    new MidiEvent[]
                    {
                        new NoteOnEvent((SevenBitNumber)0x12, (SevenBitNumber)0x56)
                        {
                            Channel = (FourBitNumber)0x2
                        }
                    });
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_DeltaTimes_1()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.ReadDeltaTimes = true;

                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xC0, 0x00 },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_DeltaTimes_2()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.ReadDeltaTimes = true;

                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F + 1, 0xC0, 0x00 },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_DeltaTimes_3()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                bytesToMidiEventConverter.ReadDeltaTimes = true;

                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[]
                        {
                            0x00, 0xC0, 0x00,
                            0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F + 1, 0xC0, 0x00
                        },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_MetaEventSize_1()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[]
                        {
                            0xC0, 0x00,
                            0xFF,                         // Meta event
                            0x01,                         // Text event
                            0x88, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41,                         // "A"
                        },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_MetaEventSize_2()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[]
                        {
                            0xFF,                             // Meta event
                            0x01,                             // Text event
                            0x87, 0xFF, 0xFF, 0xFF, 0x7F + 1, // Size
                            0x41,                             // "A"
                        },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_MetaEventSize_3()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[]
                        {
                            0xC0, 0x00,
                            0xFF,                               // Meta event
                            0x01,                               // Text event
                            0x87, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41,                               // "A"
                        },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_NormalSysExSize_1()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[]
                        {
                            0xC0, 0x00,
                            0xF0,                         // Normal SysEx status byte
                            0x88, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41, 0x00,                   // Data
                            0xF7                          // EOX (End of Exclusive)
                        },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_NormalSysExSize_2()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[]
                        {
                            0xF0,                             // Normal SysEx status byte
                            0x87, 0xFF, 0xFF, 0xFF, 0x7F + 1, // Size
                            0x41, 0x00,                       // Data
                            0xF7                              // EOX (End of Exclusive)
                        },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_NormalSysExSize_3()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[]
                        {
                            0xC0, 0x00,
                            0xF0,                               // Normal SysEx status byte
                            0x87, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41, 0x00,                         // Data
                            0xF7,                               // EOX (End of Exclusive)
                            0xC0, 0x00,
                        },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_EscapeSysExSize_1()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[]
                        {
                            0xC0, 0x00,
                            0xF7,                         // Escape SysEx status byte
                            0x88, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41, 0x00,                   // Data
                            0xF7                          // EOX (End of Exclusive)
                        },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_EscapeSysExSize_2()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[]
                        {
                            0xF7,                             // Escape SysEx status byte
                            0x87, 0xFF, 0xFF, 0xFF, 0x7F + 1, // Size
                            0x41, 0x00,                       // Data
                            0xF7                              // EOX (End of Exclusive)
                        },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void ConvertMultiple_Bytes_VlqNumberOverflow_EscapeSysExSize_3()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => ConvertMultiple_Bytes(
                        bytesToMidiEventConverter,
                        new byte[]
                        {
                            0xC0, 0x00,
                            0xF7,                               // Escape SysEx status byte
                            0x87, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41, 0x00,                         // Data
                            0xF7,                               // EOX (End of Exclusive)
                            0xC0, 0x00,
                        },
                        Array.Empty<MidiEvent>()),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void Convert_StatusByte_DataBytes_VlqNumberOverflow_MetaEventSize_1()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => Convert_StatusByte_DataBytes(
                        bytesToMidiEventConverter,
                        0xFF,
                        new byte[]
                        {
                            0x01,                         // Text event
                            0x88, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41,                         // "A"
                        },
                        null),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void Convert_StatusByte_DataBytes_VlqNumberOverflow_MetaEventSize_2()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => Convert_StatusByte_DataBytes(
                        bytesToMidiEventConverter,
                        0xFF,
                        new byte[]
                        {
                            0x01,                             // Text event
                            0x87, 0xFF, 0xFF, 0xFF, 0x7F + 1, // Size
                            0x41,                             // "A"
                        },
                        null),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void Convert_StatusByte_DataBytes_VlqNumberOverflow_MetaEventSize_3()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => Convert_StatusByte_DataBytes(
                        bytesToMidiEventConverter,
                        0xFF,
                        new byte[]
                        {
                            0x01,                               // Text event
                            0x87, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41,                               // "A"
                        },
                        null),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void Convert_StatusByte_DataBytes_VlqNumberOverflow_NormalSysExSize_1()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => Convert_StatusByte_DataBytes(
                        bytesToMidiEventConverter,
                        0xF0,
                        new byte[]
                        {
                            0x88, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41, 0x00,                   // Data
                            0xF7                          // EOX (End of Exclusive)
                        },
                        null),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void Convert_StatusByte_DataBytes_VlqNumberOverflow_NormalSysExSize_2()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => Convert_StatusByte_DataBytes(
                        bytesToMidiEventConverter,
                        0xF0,
                        new byte[]
                        {
                            0x87, 0xFF, 0xFF, 0xFF, 0x7F + 1, // Size
                            0x41, 0x00,                       // Data
                            0xF7                              // EOX (End of Exclusive)
                        },
                        null),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void Convert_StatusByte_DataBytes_VlqNumberOverflow_NormalSysExSize_3()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => Convert_StatusByte_DataBytes(
                        bytesToMidiEventConverter,
                        0xF0,
                        new byte[]
                        {
                            0x87, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41, 0x00,                         // Data
                            0xF7,                               // EOX (End of Exclusive)
                            0xC0, 0x00,
                        },
                        null),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void Convert_StatusByte_DataBytes_VlqNumberOverflow_EscapeSysExSize_1()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => Convert_StatusByte_DataBytes(
                        bytesToMidiEventConverter,
                        0xF7,
                        new byte[]
                        {
                            0x88, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41, 0x00,                   // Data
                            0xF7                          // EOX (End of Exclusive)
                        },
                        null),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void Convert_StatusByte_DataBytes_VlqNumberOverflow_EscapeSysExSize_2()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => Convert_StatusByte_DataBytes(
                        bytesToMidiEventConverter,
                        0xF7,
                        new byte[]
                        {
                            0x87, 0xFF, 0xFF, 0xFF, 0x7F + 1, // Size
                            0x41, 0x00,                       // Data
                            0xF7                              // EOX (End of Exclusive)
                        },
                        null),
                    "No exception on VLQ number overflow.");
            }
        }

        [Test]
        public void Convert_StatusByte_DataBytes_VlqNumberOverflow_EscapeSysExSize_3()
        {
            using (var bytesToMidiEventConverter = new BytesToMidiEventConverter())
            {
                ClassicAssert.Throws<VlqNumberOverflowException>(
                    () => Convert_StatusByte_DataBytes(
                        bytesToMidiEventConverter,
                        0xF7,
                        new byte[]
                        {
                            0x87, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F, // Size
                            0x41, 0x00,                         // Data
                            0xF7,                               // EOX (End of Exclusive)
                        },
                        null),
                    "No exception on VLQ number overflow.");
            }
        }

        #endregion

        #region Private methods

        private void Convert_StatusByte_DataBytes(BytesToMidiEventConverter bytesToMidiEventConverter, byte statusByte, byte[] dataBytes, MidiEvent expectedMidiEvent)
        {
            var midiEvent = bytesToMidiEventConverter.Convert(statusByte, dataBytes);
            CompareEvents(expectedMidiEvent, midiEvent);
        }

        private void Convert_Bytes(BytesToMidiEventConverter bytesToMidiEventConverter, byte[] bytes, MidiEvent expectedMidiEvent)
        {
            var midiEvent = bytesToMidiEventConverter.Convert(bytes);
            CompareEvents(expectedMidiEvent, midiEvent);
        }

        private void ConvertMultiple_Bytes(BytesToMidiEventConverter bytesToMidiEventConverter, byte[] bytes, ICollection<MidiEvent> expectedMidiEvents)
        {
            var midiEvents = bytesToMidiEventConverter.ConvertMultiple(bytes);
            CompareEvents(expectedMidiEvents, midiEvents);
        }

        private void Convert_Bytes_Offset_Length(BytesToMidiEventConverter bytesToMidiEventConverter, byte[] bytes, int offset, int length, MidiEvent expectedMidiEvent)
        {
            var midiEvent = bytesToMidiEventConverter.Convert(bytes, offset, length);
            CompareEvents(expectedMidiEvent, midiEvent);
        }

        private static void CompareEvents(MidiEvent expectedMidiEvent, MidiEvent actualMidiEvent)
        {
            MidiAsserts.AreEqual(
                expectedMidiEvent,
                actualMidiEvent,
                true,
                "MIDI event read incorrectly.");
        }

        private static void CompareEvents(ICollection<MidiEvent> expectedMidiEvents, ICollection<MidiEvent> actualMidiEvents)
        {
            MidiAsserts.AreEqual(
                expectedMidiEvents,
                actualMidiEvents,
                true,
                "MIDI event read incorrectly.");
        }

        #endregion
    }
}