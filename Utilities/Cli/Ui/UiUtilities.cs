using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Melanchall.DryWetMidi.Cli.Ui
{
    public static class UiUtilities
    {
        #region Constants

        public static readonly string SectionsSmallSeparator = new string('-', 80);
        public static readonly string SectionsLargeSeparator = new string('=', 80);

        #endregion

        #region Methods

        public static void WriteHello()
        {
            var version = typeof(UiUtilities).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";

            WriteLines(
                $"DryWetMIDI CLI ({version})",
                "Powered by Melanchall's DryWetMIDI library",
                SectionsLargeSeparator,
                string.Empty,
                LibraryConfiguration.GetConfigurationSummary(),
                SectionsSmallSeparator,
                string.Empty);
        }

        public static bool CheckDevicesApiSupported()
        {
            if (NativeApiUtilities.IsOsSupported())
                return true;

            Console.Error.WriteLine("MIDI devices API is not supported on the current operating system.");
            return false;
        }

        public static void WriteUtilityDescription(string description) => WriteLines(
            description.Trim(),
            SectionsSmallSeparator,
            string.Empty);

        public static void WriteLine(string line) => WriteLines(
            line.Trim());

        public static void Write(string line) => Console.Write(
            line);

        public static void WriteLine() =>
            Console.WriteLine();

        public static void WriteNumberedList<TElement>(ICollection<TElement> elements, Func<TElement, string> toString) => WriteLines(
            elements.Select((e, i) => $"{i}: {toString(e)}").ToArray());

        public static string[] ReadArray() =>
            Console.ReadLine()?.Trim().Split(' ');

        public static TElement SelectElementByNumber<TElement>(string title, ICollection<TElement> elements)
        {
            while (true)
            {
                Console.Write($"{title}: ");

                var numberString = Console.ReadLine()?.Trim();
                if (!int.TryParse(numberString, out var number))
                {
                    WriteLine($"Invalid number '{numberString}'. Try again");
                    continue;
                }

                if (number >= elements.Count)
                {
                    WriteLine($"Number is out of valid range [0, {elements.Count - 1}]. Try again");
                    continue;
                }

                return elements.ElementAt(number);
            }
        }

        public static ConsoleKey WaitForOneOfKeys(params ConsoleKey[] keys)
        {
            while (true)
            {
                var key = Console.ReadKey(true);
                if (keys.Contains(key.Key))
                    return key.Key;
            }
        }

        private static void WriteLines(params string[] lines) =>
            lines.ToList().ForEach(Console.WriteLine);

        #endregion
    }
}
