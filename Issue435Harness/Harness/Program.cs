using System.Diagnostics;
using System.Globalization;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Multimedia;

if (args[0] == "gen")
{
    Samples.Generate(args[1]);
    return 0;
}

if (args[0] == "selftest")
{
    return Comparer.SelfTest() ? 0 : 1;
}

var speed = args.Length > 1 ? double.Parse(args[1], CultureInfo.InvariantCulture) : 1.0;
var verbose = args.Length > 2 && args[2] == "-v";
var mismatchCount = Runner.Run(args[0], speed, verbose);
return mismatchCount == 0 ? 0 : 2;

static class Runner
{
    public static int Run(string path, double speed, bool verbose)
    {
        var midiFile = MidiFile.Read(path);
        Console.WriteLine($"== {Path.GetFileName(path)}: format {midiFile.OriginalFormat}, {midiFile.TimeDivision}, tracks {midiFile.GetTrackChunks().Count()}, duration {midiFile.GetDuration<MetricTimeSpan>()}");

        var fileEvents = midiFile.GetTimedEvents().ToList();
        Console.WriteLine($"File timed events: {fileEvents.Count} ({string.Join(", ", fileEvents.GroupBy(e => e.Event.EventType).Select(g => $"{g.Key}={g.Count()}"))})");

        var simultaneous = fileEvents.GroupBy(e => e.Time).Where(g => g.Count() > 1).ToList();
        Console.WriteLine($"Times with >1 event: {simultaneous.Count}, max per time: {(simultaneous.Count > 0 ? simultaneous.Max(g => g.Count()) : 1)}");

        var played = new List<(MidiEvent Event, TimeSpan At)>();
        var lockObj = new object();
        var stopwatch = new Stopwatch();

        using var playback = midiFile.GetPlayback(new PlaybackSettings
        {
            ClockSettings = new MidiClockSettings { CreateTickGeneratorCallback = () => new RegularPrecisionTickGenerator() }
        });
        playback.Speed = speed;
        playback.InterruptNotesOnStop = true;
        playback.EventPlayed += (_, e) =>
        {
            lock (lockObj)
            {
                played.Add((e.Event.Clone(), stopwatch.Elapsed));
            }
        };

        var finished = new ManualResetEventSlim();
        playback.Finished += (_, _) => finished.Set();
        playback.ErrorOccurred += (_, e) => Console.WriteLine($"ERROR: {e.Site} {e.Exception}");

        stopwatch.Start();
        playback.Start();
        finished.Wait();
        stopwatch.Stop();
        Thread.Sleep(200);

        Console.WriteLine($"Playback finished in {stopwatch.Elapsed} (speed {speed}); played events: {played.Count}");

        var result = Comparer.Compare(fileEvents, played.Select(p => p.Event).ToList(), maxPrinted: 20);

        if (verbose)
        {
            for (var i = 0; i < Math.Max(fileEvents.Count, played.Count); i++)
            {
                var f = i < fileEvents.Count ? $"[{fileEvents[i].Time,6}] {fileEvents[i].Event}" : "-";
                var p = i < played.Count ? $"{played[i].Event} @ {played[i].At.TotalMilliseconds:F1}ms" : "-";
                Console.WriteLine($"  {i,4} {f,-50} | {p}");
            }
        }

        return result;
    }
}

static class Comparer
{
    static readonly MidiEventEqualityCheckSettings Settings = new() { CompareDeltaTimes = false };

    // Returns number of positional mismatches + count difference.
    public static int Compare(IReadOnlyList<TimedEvent> fileEvents, IReadOnlyList<MidiEvent> played, int maxPrinted)
    {
        var n = Math.Min(fileEvents.Count, played.Count);
        var mismatches = 0;

        for (var i = 0; i < n; i++)
        {
            if (!MidiEvent.Equals(fileEvents[i].Event, played[i], Settings))
            {
                if (mismatches++ < maxPrinted)
                    Console.WriteLine($"  MISMATCH #{i}: file [{fileEvents[i].Time}] {fileEvents[i].Event} vs played {played[i]}");
            }
        }

        // Multiset check: are any events missing / extra regardless of order?
        var remaining = played.Select(e => e.ToString()).GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count());
        var missing = 0;
        foreach (var e in fileEvents)
        {
            var key = e.Event.ToString();
            if (remaining.TryGetValue(key, out var c) && c > 0)
                remaining[key] = c - 1;
            else
                missing++;
        }
        var extra = remaining.Values.Sum();

        // Order check per event type (e.g. are program changes alone in order?)
        var perType = fileEvents.GroupBy(e => e.Event.EventType).Select(g =>
        {
            var fileSeq = g.Select(e => e.Event.ToString()).ToList();
            var playedSeq = played.Where(e => e.EventType == g.Key).Select(e => e.ToString()).ToList();
            var ordered = fileSeq.SequenceEqual(playedSeq);
            return $"{g.Key}:{(ordered ? "in-order" : "REORDERED")}";
        });

        Console.WriteLine($"RESULT: positional mismatches={mismatches}, file={fileEvents.Count}, played={played.Count}, missing={missing}, extra={extra}; {string.Join(", ", perType)}");
        return mismatches + Math.Abs(fileEvents.Count - played.Count);
    }

    // Negative controls: comparer must detect identical, dropped, swapped lists correctly.
    public static bool SelfTest()
    {
        var fileEvents = new List<TimedEvent>
        {
            new(new ProgramChangeEvent((SevenBitNumber)1) { Channel = (FourBitNumber)0 }, 0),
            new(new ProgramChangeEvent((SevenBitNumber)2) { Channel = (FourBitNumber)0 }, 0),
            new(new ProgramChangeEvent((SevenBitNumber)3) { Channel = (FourBitNumber)1 }, 0),
            new(new NoteOnEvent((SevenBitNumber)60, (SevenBitNumber)64), 10),
        };
        var events = fileEvents.Select(e => e.Event.Clone()).ToList();

        Console.WriteLine("selftest identical:");
        var ok = Compare(fileEvents, events, 10) == 0;

        Console.WriteLine("selftest dropped PC#2:");
        var dropped = events.Where((_, i) => i != 1).ToList();
        ok &= Compare(fileEvents, dropped, 10) > 0;

        Console.WriteLine("selftest swapped PC#1/PC#2:");
        var swapped = new List<MidiEvent> { events[1], events[0], events[2], events[3] };
        ok &= Compare(fileEvents, swapped, 10) > 0;

        Console.WriteLine($"SELFTEST {(ok ? "PASSED" : "FAILED")}");
        return ok;
    }
}

static class Samples
{
    static MidiEvent PC(int ch, int program) => new ProgramChangeEvent((SevenBitNumber)program) { Channel = (FourBitNumber)ch };
    static MidiEvent On(int ch, int note) => new NoteOnEvent((SevenBitNumber)note, (SevenBitNumber)64) { Channel = (FourBitNumber)ch };
    static MidiEvent Off(int ch, int note) => new NoteOffEvent((SevenBitNumber)note, SevenBitNumber.MinValue) { Channel = (FourBitNumber)ch };

    static void Write(string dir, string name, params (long Time, MidiEvent Event)[] events)
    {
        var timed = events.Select(e => new TimedEvent(e.Event, e.Time));
        var trackChunk = timed.ToTrackChunk();
        var file = new MidiFile(trackChunk) { TimeDivision = new TicksPerQuarterNoteTimeDivision(96) };
        file.Write(Path.Combine(dir, name), overwriteFile: true, format: MidiFileFormat.SingleTrack);
    }

    public static void Generate(string dir)
    {
        Directory.CreateDirectory(dir);

        // 1. Sequential events, no simultaneity -> must match exactly.
        Write(dir, "01_sequential.mid",
            (0, PC(0, 5)), (10, On(0, 60)), (20, Off(0, 60)), (30, PC(0, 6)), (40, On(0, 62)), (50, Off(0, 62)));

        // 2. Many simultaneous program changes (like the issue's stop setup), same and different channels.
        var pcs = new List<(long, MidiEvent)>();
        var chans = new[] { 8, 9, 9, 6, 6, 6, 6, 6, 15, 15, 8, 9, 8, 8, 8, 15, 15, 11, 11, 11, 15, 15, 9 };
        for (var i = 0; i < chans.Length; i++) pcs.Add((0, PC(chans[i], i + 1)));
        pcs.Add((25, new ControlChangeEvent((SevenBitNumber)11, (SevenBitNumber)127) { Channel = (FourBitNumber)9 }));
        pcs.Add((96, PC(6, 100))); pcs.Add((96, PC(6, 101))); pcs.Add((96, PC(8, 102)));
        pcs.Add((100, On(7, 60))); pcs.Add((150, Off(7, 60)));
        Write(dir, "02_simultaneous_program_changes.mid", pcs.ToArray());

        // 3. Two note-offs at the same time, written in reverse order of their note-ons.
        Write(dir, "03_simultaneous_note_offs.mid",
            (0, On(0, 60)), (10, On(0, 64)), (50, Off(0, 64)), (50, Off(0, 60)));

        // 4. Note-on written before a note-off at the same time.
        Write(dir, "04_note_on_before_note_off_same_time.mid",
            (0, On(0, 60)), (50, On(0, 64)), (50, Off(0, 60)), (100, Off(0, 64)));

        // 5. Program changes interleaved with notes at the same time.
        Write(dir, "05_pc_and_notes_same_time.mid",
            (0, PC(0, 1)), (0, On(0, 60)), (0, PC(1, 2)), (0, On(1, 62)), (50, PC(0, 3)), (50, Off(0, 60)), (50, Off(1, 62)), (50, PC(1, 4)));
    }
}
